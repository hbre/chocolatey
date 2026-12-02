using System.Linq;
using Xunit;

namespace updater.tests
{
    public class EditionCatalogTest
    {
        [Fact]
        public void ContainsGridNodeConsoleAndAllVisualStudioEditions()
        {
            var names = EditionCatalog.Load().Select(p => p.ChocolateyPackageName).ToList();

            Assert.Equal(10, names.Count);
            Assert.Contains("ncrunch-gridnodeserver", names);
            Assert.Contains("ncrunch-console", names);
            Assert.Contains("ncrunch-vs2026", names);
            Assert.Contains("ncrunch-vs2010", names);
        }

        [Fact]
        public void EditionsBefore2017AreMarkedRemovedIn521()
        {
            var editions = EditionCatalog.Load();

            var old = editions.Where(p => p.Name is "2010" or "2012" or "2013" or "2015");
            Assert.All(old, p => Assert.Equal("5.21", p.RemovedIn));
            Assert.Null(editions.Single(p => p.Name == "2017").RemovedIn);
        }
    }
}
