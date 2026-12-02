using System.Linq;
using Xunit;

namespace updater.tests
{
    public class OfferedVersionTest
    {
        private static NCrunchProgram Edition(string package) =>
            EditionCatalog.Load().Single(p => p.ChocolateyPackageName == package);

        [Theory]
        [InlineData("ncrunch-vs2010", "5.21", false)]
        [InlineData("ncrunch-vs2015", "5.21", false)]
        [InlineData("ncrunch-vs2015", "5.25", false)]
        [InlineData("ncrunch-vs2015", "5.20", true)]
        [InlineData("ncrunch-vs2017", "5.21", true)]
        [InlineData("ncrunch-vs2026", "5.25", true)]
        [InlineData("ncrunch-gridnodeserver", "5.21", true)]
        [InlineData("ncrunch-console", "5.21", true)]
        [InlineData("ncrunch-vs2010", null, true)]
        public void IsOfferedInVersion(string package, string version, bool expected)
        {
            Assert.Equal(expected, Program.IsOfferedInVersion(Edition(package), version));
        }
    }
}
