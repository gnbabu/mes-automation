namespace AutomationAPI.Repositories.Models
{
    public sealed class CredentialStorageOptions
    {
        public const string SectionName = "CredentialStorage";

        public string Provider { get; set; } = "AWS";

        public string LocalPath { get; set; } = string.Empty;

        public string Region { get; set; } = string.Empty;

        public string Dictionary { get; set; } = string.Empty;

        public string Prefix { get; set; } = string.Empty;

        public string Key { get; set; } = string.Empty;
    }
}