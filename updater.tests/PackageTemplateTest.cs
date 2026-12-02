using System;
using Xunit;

namespace updater.tests
{
    public class PackageTemplateTest
    {
        private static readonly Uri Link = new Uri(
            "https://s3.amazonaws.com/downloads.ncrunch.net/NCrunch_VS2026_5.25.0.4.msi"
        );

        [Fact]
        public void NuspecContainsIdTitleAndVersion()
        {
            var ncp = NCrunchProgram.CreateVsProgram(2026);

            var nuspec = Program.GetNuspecContent(ncp, "5.25.0");

            Assert.Contains("<id>ncrunch-vs2026</id>", nuspec);
            Assert.Contains("<version>5.25.0</version>", nuspec);
            Assert.Contains("<title>NCrunch for Visual Studio 2026</title>", nuspec);
        }

        [Fact]
        public void InstallScriptContainsUrlAndChecksum()
        {
            var ncp = NCrunchProgram.CreateVsProgram(2026);

            var script = Program.GetChocolateyInstall(ncp, Link, "ABC123");

            Assert.Contains("$packageName='ncrunch-vs2026'", script);
            Assert.Contains("$url32='" + Link + "'", script);
            Assert.Contains("$checksum32='ABC123'", script);
            Assert.Contains("checksumType           = 'sha256'", script);
        }
    }
}
