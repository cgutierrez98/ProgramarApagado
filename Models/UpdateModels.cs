using System;
using VelopackUpdateInfo = Velopack.UpdateInfo;

namespace ProgramarApagado.Models
{
    public class UpdateInfo
    {
        public bool IsUpdateAvailable { get; init; }
        public bool IsInstalled { get; init; } = true;
        public string CurrentVersion { get; init; } = "1.0.0";
        public string LatestVersion { get; init; } = "1.0.0";
        public string ReleaseTag { get; init; } = string.Empty;
        public string ReleaseNotes { get; init; } = string.Empty;
        public VelopackUpdateInfo? VelopackUpdate { get; init; }
    }
}
