namespace updater
{
    public class NCrunchProgram
    {
        public string Name { get; set; }

        public string ChocolateyPackageName { get; set; }
        public string MarketingName { get; set; }
        public string DownloadName { get; set; }

        // Erste NCrunch-Version, die diese Edition nicht mehr anbietet (null = immer verfügbar).
        public string RemovedIn { get; set; }
    }
}
