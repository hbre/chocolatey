using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text.Json;

namespace updater
{
    // Reads the NCrunch editions from editions.json (embedded resource).
    // New Visual Studio years are added there, not in code.
    public static class EditionCatalog
    {
        private const string ResourceName = "editions.json";

        private sealed class Entry
        {
            public string Package { get; set; }
            public string Vs { get; set; }
            public string Download { get; set; }
            public string Marketing { get; set; }
            public string RemovedIn { get; set; }
        }

        public static List<NCrunchProgram> Load()
        {
            using var stream =
                Assembly.GetExecutingAssembly().GetManifestResourceStream(ResourceName)
                ?? throw new InvalidOperationException("Embedded resource is missing: " + ResourceName);
            using var reader = new StreamReader(stream);

            var entries = JsonSerializer.Deserialize<List<Entry>>(
                reader.ReadToEnd(),
                new JsonSerializerOptions { PropertyNameCaseInsensitive = true }
            ) ?? throw new InvalidDataException(ResourceName + " is empty");

            return entries
                .Select(e => new NCrunchProgram
                {
                    ChocolateyPackageName = e.Package,
                    Name = e.Vs,
                    DownloadName = e.Download,
                    MarketingName = e.Marketing,
                    RemovedIn = e.RemovedIn
                })
                .ToList();
        }
    }
}
