namespace Shared.Options
{
    public class ZipperOptions
    {
        public string BaseResponseErrorXMLPath { get; set; } = string.Empty;
        public int MaxFilesPerZip { get; set; } = 64000;
        public int PollIntervalSeconds { get; set; } = 30; 
        public string CutoffTime { get; set; } = "20:00";
        public string TimeZoneId { get; set; } = "Eastern Standard Time";
    }
}
