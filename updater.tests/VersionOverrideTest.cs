using System;
using Xunit;

namespace updater.tests
{
    public class VersionOverrideTest
    {
        [Fact]
        public void ReturnsNullWithoutOption()
        {
            Assert.Null(Program.GetVersionOverride(Array.Empty<string>()));
            Assert.Null(Program.GetVersionOverride(null));
        }

        [Fact]
        public void ReadsSeparateValue()
        {
            Assert.Equal("5.21", Program.GetVersionOverride(new[] { "--version", "5.21" }));
        }

        [Fact]
        public void ReadsEqualsForm()
        {
            Assert.Equal("5.21", Program.GetVersionOverride(new[] { "--version=5.21" }));
        }

        [Fact]
        public void RejectsFullVersion()
        {
            Assert.Throws<ArgumentException>(
                () => Program.GetVersionOverride(new[] { "--version", "5.21.0.10" })
            );
        }
    }
}
