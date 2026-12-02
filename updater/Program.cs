using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Net;
using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;
using Serilog;

namespace updater
{
    public class Program
    {
        private static void Main(string[] args)
        {
            Log.Logger = new LoggerConfiguration().WriteTo.Console().CreateLogger();

            var workingDir = GetGitBase(Environment.CurrentDirectory);

            Log.Debug("Working in {0}", workingDir);

            using (var client = new CachedClient())
            {
                var ncrunchSite = "https://www.ncrunch.net";

                var webSiteContent = client.CachedDownloadString(ncrunchSite);
                var majorVersion = GetVersionOverride(args) ?? GetLatestVersion(webSiteContent);
                Log.Information("Aktuelle Version: " + majorVersion);

                var vsVersions = new List<NCrunchProgram>
                {
                    new NCrunchProgram
                    {
                        ChocolateyPackageName = "ncrunch-gridnodeserver",
                        Name = "gridnode",
                        DownloadName = "GridNodeServer",
                        MarketingName = "NCrunch Grid Node Server"
                    },
                    new NCrunchProgram
                    {
                        ChocolateyPackageName = "ncrunch-console",
                        Name = "Console",
                        DownloadName = "Console",
                        MarketingName = "NCrunch Console"
                    },
                    NCrunchProgram.CreateVsProgram(2026),
                    NCrunchProgram.CreateVsProgram(2022),
                    NCrunchProgram.CreateVsProgram(2019),
                    NCrunchProgram.CreateVsProgram(2017),
                    NCrunchProgram.CreateVsProgram(2015),
                    NCrunchProgram.CreateVsProgram(2013),
                    NCrunchProgram.CreateVsProgram(2012),
                    NCrunchProgram.CreateVsProgram(2010)
                };
                foreach (var vsVersion in vsVersions)
                {
                    Log.Information(vsVersion.ChocolateyPackageName);

                    Log.Information(
                        "Processing "
                            + vsVersion.ChocolateyPackageName
                            + "/"
                            + vsVersion.Name
                            + "..."
                    );
                    Uri downloadLink = null;

                    if (!IsOfferedInVersion(vsVersion.Name, majorVersion))
                    {
                        Log.Information(
                            "Nicht verfügbar in Version " + majorVersion + ": " + vsVersion.ChocolateyPackageName
                        );
                        continue;
                    }

                    if (majorVersion != null)
                    {
                        var url =
                            ncrunchSite
                            + "/download/getMsi?version="
                            + majorVersion
                            + "&vs="
                            + vsVersion.Name;
                        webSiteContent = client.CachedDownloadString(url);
                        downloadLink = GetDownloadLink(webSiteContent, vsVersion.DownloadName);
                    }

                    if (downloadLink == null)
                    {
                        Log.Error("Fehler: Downloadlink null");
                        continue;
                    }

                    Log.Information("Checking / Downloading ... " + downloadLink);

                    var re = new Regex("(NCrunch.*msi)$");
                    var match = re.Match(downloadLink.LocalPath);
                    var filename = match.Groups[0].ToString();

                    var targetPath = Path.Combine(workingDir, "Local.Cache", filename);

                    try
                    {
                        client.CachedDownloadFile(downloadLink, targetPath);
                    }
                    catch (WebException ex)
                    {
                        // Teilweise geschriebene Datei entfernen, sonst gilt sie beim nächsten Lauf als Cache.
                        if (File.Exists(targetPath))
                            File.Delete(targetPath);
                        Log.Error("Download fehlgeschlagen: {0} ({1})", downloadLink, ex.Message);
                        continue;
                    }

                    string sha256 = FileHelper.GetChecksum(targetPath);

                    if (sha256 == null)
                    {
                        Log.Error("Error: Kann SHA256 nicht erkennen. ");
                        continue;
                    }
                    Log.Verbose("SHA256: " + sha256);

                    var nuspecPath = WritePackage(vsVersion, downloadLink, sha256, workingDir);
                    if (nuspecPath.nuspec == null)
                    {
                        Log.Information(
                            "WritePackage hat keine neue Datei gebracht, d.h. kein Update nötig."
                        );
                        continue;
                    }

                    var nupkgPath = PackPackage(nuspecPath.nuspec);
                    if (nupkgPath == null)
                    {
                        Log.Error("PackPackage hat kein Ergebnis gebracht.");
                        continue;
                    }

                    // Nur schreiben und packen. Veröffentlicht wird im publish-Workflow nach dem Merge.
                    Log.Information("Aktualisiert: " + nuspecPath.nuspec);
                }
            }
        }

        private static string PackPackage(string nuspecPath)
        {
            var proc = ProcessHelper.Run("choco", $"pack {nuspecPath}");

            // Chocolatey v0.10.11
            // Attempting to build package from 'ncrunch-console.nuspec'.
            // Successfully created package 'D:\Privat\hbre-chocolatey\ncrunch-console\ncrunch-console.3.23.10.nupkg'

            var regEx = new Regex("Successfully created package '(.*)'");
            foreach (var line in proc.Output)
            {
                var match = regEx.Match(line.Text);
                if (match.Success)
                {
                    Log.Verbose("Text: {0}, Result{1}", line.Text, match.Groups[1].Value);
                    return match.Groups[1].Value;
                }
            }
            return null;
        }

        private static bool GitChanged(string nuspecPath)
        {
            var result = ProcessHelper.Run("git", $"status {nuspecPath}");

            var filename = Path.GetFileName(nuspecPath);

            foreach (var line in result.Output)
            {
                if (line.Text.Contains(filename))
                {
                    Log.Information("nuspec changed: {0}", line.Text);
                    return true;
                }
            }

            return false;
        }

        private static string GetGitBase(string workingDir)
        {
            var gitDir = Path.Combine(workingDir, ".git");
            if (Directory.Exists(gitDir))
                return workingDir;

            var parent = new DirectoryInfo(workingDir).Parent;
            if (parent?.Exists != null)
            {
                return GetGitBase(parent.FullName);
            }

            throw new DirectoryNotFoundException(
                "No .git directory found above " + Environment.CurrentDirectory
            );
        }

        public static (string nuspec, string ps) WritePackage(
            NCrunchProgram ncp,
            Uri downloadLink,
            string sha256,
            string workingDir
        )
        {
            Log.Verbose("Write Package ... {0}", ncp.ChocolateyPackageName);

            var dir = Path.Combine(workingDir, ncp.ChocolateyPackageName);
            var toolsDir = Path.Combine(dir, "tools");

            Directory.CreateDirectory(dir);
            Directory.CreateDirectory(toolsDir);

            var regex = new Regex("_(\\d+).(\\d+).\\d+.(\\d+).msi");
            var match = regex.Match(downloadLink.LocalPath);
            var detailVersion = match.Groups[1] + "." + match.Groups[2] + "." + match.Groups[3];

            Log.Information(
                "WritePackage: Detected Version {0} for {1}",
                detailVersion,
                ncp.ChocolateyPackageName
            );

            var nuspecPath = Path.Combine(dir, ncp.ChocolateyPackageName + ".nuspec");

            File.WriteAllText(nuspecPath, GetNuspecContent(ncp, detailVersion), Encoding.UTF8);

            var psPath = Path.Combine(toolsDir, "chocolateyInstall.ps1");

            File.WriteAllText(
                psPath,
                GetChocolateyInstall(ncp, downloadLink, sha256),
                Encoding.UTF8
            );

            if (GitChanged(nuspecPath) || GitChanged(psPath))
                return (nuspecPath, psPath);

            return (null, null);
        }

        public static string GetChocolateyInstall(
            NCrunchProgram ncp,
            Uri downloadLink,
            string sha256
        )
        {
            return $@"$ErrorActionPreference = 'Stop'

$packageName='{ncp.ChocolateyPackageName}'
$url32='{downloadLink}'
$checksum32='{sha256}'
 
$ErrorActionPreference = 'Stop'
 
$packageArgs = @{{
  packageName            = $packageName
  fileType               = 'MSI'
  url                    = $url32
  checksum               = $checksum32
  checksumType           = 'sha256'
  validExitCodes         = @(0)  
  silentArgs             = '/quiet'
}}

Install-ChocolateyPackage @packageArgs
";
        }

        public static string GetNuspecContent(NCrunchProgram ncp, string version)
        {
            return $@"<?xml version=""1.0"" encoding=""utf-8""?>
<package xmlns=""http://schemas.microsoft.com/packaging/2015/06/nuspec.xsd"">
  <metadata>
    <version>{version}</version>
    <authors>Remco Software Ltd.</authors>
	<licenseUrl>http://www.ncrunch.net/legal/eula</licenseUrl>
    <projectUrl>http://www.ncrunch.net/</projectUrl>
    <iconUrl>https://cdn.rawgit.com/TomOne/various/28ace8fd94797c2707d2a16fa8cd87bd1c8f8ce2/ncrunch.png</iconUrl>
    <copyright>NCrunch</copyright>
    <requireLicenseAcceptance>false</requireLicenseAcceptance>
    <releaseNotes>http://www.ncrunch.net/documentation/overview</releaseNotes>
	  <id>{ncp.ChocolateyPackageName}</id>
    <packageSourceUrl>https://github.com/hbre/chocolatey</packageSourceUrl>
    <owners>Henning Bredenkötter</owners>
    <title>{ncp.MarketingName}</title>
    <summary>NCrunch is an automated concurrent testing tool for Visual Studio.  It intelligently runs automated tests so that you don't have to, and gives you a huge amount of useful information about your tested code, such as code coverage and performance metrics, inline in your IDE while you type.</summary>
    <description>What is this? https://www.ncrunch.net/documentation/guides_distributed-processing NCrunch is an automated concurrent testing tool for Visual Studio.  It intelligently runs automated tests so that you don't have to, and gives you a huge amount of useful information about your tested code, such as code coverage and performance metrics, inline in your IDE while you type.</description>
    <tags>ncrunch visualstudio {ncp.ChocolateyPackageName} admin testing automation</tags>
    <docsUrl>https://www.ncrunch.net/documentation/overview</docsUrl>
    <bugTrackerUrl>https://forum.ncrunch.net</bugTrackerUrl>
  </metadata>
  <files>
    <file src=""tools\**"" target=""tools"" />
  </files>
</package>
";
        }

        public static string GetSha256ForString(string value)
        {
            var retVal = new StringBuilder();

            using (var hash = SHA256.Create())
            {
                var result = hash.ComputeHash(Encoding.UTF8.GetBytes(value));

                foreach (var b in result)
                    retVal.Append(b.ToString("x2"));
            }

            return retVal.ToString();
        }

        // Ab Version 5.21 gibt es keine VS-Editionen vor 2017 mehr. Nicht-VS-Pakete (gridnode, console)
        // haben keinen Jahreswert im Namen und sind immer verfügbar.
        public static bool IsOfferedInVersion(string vsName, string version)
        {
            if (version == null || !int.TryParse(vsName, out var year))
                return true;

            return !(Version.Parse(version) >= new Version(5, 21) && year < 2017);
        }

        // Optional: "--version 5.21" (oder "--version=5.21") statt der Version von der Startseite.
        // Gibt null zurück, wenn keine Option angegeben ist.
        public static string GetVersionOverride(string[] args)
        {
            if (args == null)
                return null;

            for (var i = 0; i < args.Length; i++)
            {
                string value = null;
                if (args[i] == "--version" && i + 1 < args.Length)
                    value = args[i + 1];
                else if (args[i].StartsWith("--version=", StringComparison.Ordinal))
                    value = args[i].Substring("--version=".Length);

                if (value == null)
                    continue;

                if (!Regex.IsMatch(value, @"^\d+\.\d+$"))
                    throw new ArgumentException(
                        "--version erwartet Major.Minor, z.B. 5.21 (bekommen: " + value + ")"
                    );

                return value;
            }

            return null;
        }

        public static string GetLatestVersion(string homepageContent)
        {
            var match2 = new Regex(@"\<span id\=""DownloadVersionText""\>v(\d.\d+) Released").Match(
                homepageContent
            );
            if (match2.Success)
                return match2.Groups[1].Value;

            var match = new Regex(@"latest version (\d.\d+) \(").Match(homepageContent);
            if (match.Success)
                return match.Groups[1].Value;

            return null;
        }

        private const string S3BaseUrl = "https://s3.amazonaws.com/downloads.ncrunch.net/";

        // The vendor site links to /download/start?file=NCrunch_<name>_<version>.msi, which
        // redirects to the S3 bucket. Older pages linked to S3 directly. Both contain the file
        // name, so extract that and build the S3 URL from it.
        public static Uri GetDownloadLink(string homepageContent, string vsNameDownloadPage)
        {
            var pattern =
                "NCrunch_" + Regex.Escape(vsNameDownloadPage) + @"_\d+\.\d+\.\d+\.\d+\.msi";

            var match = new Regex(pattern).Match(homepageContent);

            if (match.Success)
                return new Uri(S3BaseUrl + match.Value);

            Log.Error("Cant find download-link for " + vsNameDownloadPage);

            return null;
        }
    }
}
