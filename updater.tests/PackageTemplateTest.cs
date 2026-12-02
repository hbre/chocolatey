using System;
using System.Linq;
using Xunit;

namespace updater.tests
{
    public class PackageTemplateTest
    {
        private static readonly Uri Link = new Uri(
            "https://s3.amazonaws.com/downloads.ncrunch.net/NCrunch_VS2026_5.25.0.4.msi"
        );

        private static NCrunchProgram Vs2026 =>
            EditionCatalog.Load().Single(p => p.ChocolateyPackageName == "ncrunch-vs2026");

        [Fact]
        public void NuspecContainsIdTitleAndVersion()
        {
            var nuspec = Program.GetNuspecContent(Vs2026, "5.25.0");

            Assert.Contains("<id>ncrunch-vs2026</id>", nuspec);
            Assert.Contains("<version>5.25.0</version>", nuspec);
            Assert.Contains("<title>NCrunch for Visual Studio 2026</title>", nuspec);
        }

        [Fact]
        public void InstallScriptContainsUrlAndChecksum()
        {
            var script = Program.GetChocolateyInstall(Vs2026, Link, "ABC123");

            Assert.Contains("$packageName='ncrunch-vs2026'", script);
            Assert.Contains("$url32='" + Link + "'", script);
            Assert.Contains("$checksum32='ABC123'", script);
            Assert.Contains("checksumType           = 'sha256'", script);
        }
    }
}
