using Xunit;

namespace updater.tests
{
    public class OfferedVersionTest
    {
        [Theory]
        [InlineData("2010", "5.21", false)]
        [InlineData("2015", "5.21", false)]
        [InlineData("2015", "5.25", false)]
        [InlineData("2015", "5.20", true)]
        [InlineData("2017", "5.21", true)]
        [InlineData("2026", "5.25", true)]
        [InlineData("gridnode", "5.21", true)]
        [InlineData("Console", "5.21", true)]
        [InlineData("2010", null, true)]
        public void IsOfferedInVersion(string vsName, string version, bool expected)
        {
            Assert.Equal(expected, Program.IsOfferedInVersion(vsName, version));
        }
    }
}
