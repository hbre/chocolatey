using System;
using System.IO;
using System.Net.Http;
using System.Web;
using Serilog;

namespace updater
{
    public class CachedClient : IDisposable
    {
        private readonly HttpClient http;

        public CachedClient()
        {
            http = new HttpClient();
            http.DefaultRequestHeaders.UserAgent.ParseAdd("chocolatey-ncrunch-updater");
            http.DefaultRequestHeaders.Referrer = new Uri("https://www.ncrunch.net");
        }

        public void Dispose()
        {
            http.Dispose();
        }

        internal string CachedDownloadString(string ncrunchSite)
        {
            Log.Verbose("Referer: " + http.DefaultRequestHeaders.Referrer);

            var tmpDir = Path.GetTempPath();
            var tmpFile = Path.Combine(tmpDir, HttpUtility.UrlEncode(ncrunchSite));

            Log.Verbose("TempFile for {0} is {1}", ncrunchSite, tmpFile);

            // 11:12 < 11:15-1
            if (
                !File.Exists(tmpFile)
                || File.GetLastWriteTimeUtc(tmpFile) < DateTime.UtcNow.AddHours(-1)
            )
            {
                Log.Information("Re-Download {0}", ncrunchSite);
                var content = http.GetStringAsync(ncrunchSite).GetAwaiter().GetResult();
                File.WriteAllText(tmpFile, content);
            }

            return File.ReadAllText(tmpFile);
        }

        internal void CachedDownloadFile(Uri downloadLink, string targetPath)
        {
            var dir = Path.GetDirectoryName(targetPath);
            if (!Directory.Exists(dir))
                Directory.CreateDirectory(dir);

            if (!File.Exists(targetPath))
            {
                Log.Verbose("Downloading from {0} --> {1}", downloadLink, targetPath);

                using var response = http
                    .GetAsync(downloadLink, HttpCompletionOption.ResponseHeadersRead)
                    .GetAwaiter()
                    .GetResult();
                response.EnsureSuccessStatusCode();

                using var source = response.Content.ReadAsStream();
                using var target = File.Create(targetPath);
                source.CopyTo(target);
            }
            else
            {
                Log.Verbose("Using cached Download from {0}", targetPath);
            }
        }
    }
}
