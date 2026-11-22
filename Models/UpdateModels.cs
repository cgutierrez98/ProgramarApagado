using System;
using System.Text.Json.Serialization;

namespace ProgramarApagado.Models
{
    public class GitHubReleaseAsset
    {
        [JsonPropertyName("name")]
        public string Name { get; set; } = string.Empty;

        [JsonPropertyName("browser_download_url")]
        public string BrowserDownloadUrl { get; set; } = string.Empty;

        [JsonPropertyName("size")]
        public long Size { get; set; }
    }

    public class GitHubRelease
    {
        [JsonPropertyName("tag_name")]
        public string TagName { get; set; } = string.Empty;

        [JsonPropertyName("name")]
        public string Name { get; set; } = string.Empty;

        [JsonPropertyName("body")]
        public string Body { get; set; } = string.Empty;

        [JsonPropertyName("html_url")]
        public string HtmlUrl { get; set; } = string.Empty;

        [JsonPropertyName("assets")]
        public GitHubReleaseAsset[] Assets { get; set; } = Array.Empty<GitHubReleaseAsset>();
    }

    public class UpdateInfo
    {
        public bool IsUpdateAvailable { get; init; }
        public Version CurrentVersion { get; init; } = new(1, 0, 0);
        public Version LatestVersion { get; init; } = new(1, 0, 0);
        public string ReleaseTag { get; init; } = string.Empty;
        public string ReleaseNotes { get; init; } = string.Empty;
        public string DownloadUrl { get; init; } = string.Empty;
        public string ReleasePageUrl { get; init; } = string.Empty;
    }
}
