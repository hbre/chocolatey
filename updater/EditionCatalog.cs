using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text.Json;

namespace updater
{
    // Liest die NCrunch-Editionen aus editions.json (eingebettete Ressource).
    // Neue Visual-Studio-Jahre werden dort eingetragen, nicht im Code.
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
                ?? throw new InvalidOperationException("Eingebettete Ressource fehlt: " + ResourceName);
            using var reader = new StreamReader(stream);

            var entries = JsonSerializer.Deserialize<List<Entry>>(
                reader.ReadToEnd(),
                new JsonSerializerOptions { PropertyNameCaseInsensitive = true }
            ) ?? throw new InvalidDataException(ResourceName + " ist leer");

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
