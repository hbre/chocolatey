namespace updater
{
    public class NCrunchProgram
    {
        public string Name { get; set; }

        public string ChocolateyPackageName { get; set; }
        public string MarketingName { get; set; }
        public string DownloadName { get; set; }

        // First NCrunch version that no longer offers this edition (null = always available).
        public string RemovedIn { get; set; }
    }
}
