using System;
using System.Diagnostics;
using System.Reflection;
using System.Threading;
using System.Threading.Tasks;
using Velopack;
using Velopack.Sources;
using AppUpdateInfo = ProgramarApagado.Models.UpdateInfo;

namespace ProgramarApagado.Helpers
{
    public static class UpdateHelper
    {
        private const string RepoUrl = "https://github.com/cgutierrez98/ProgramarApagado";

        private static UpdateManager CreateUpdateManager()
        {
            var source = new GithubSource(RepoUrl, accessToken: null, prerelease: false);
            return new UpdateManager(source);
        }

        public static string GetCurrentVersion()
        {
            try
            {
                var manager = CreateUpdateManager();
                if (manager.IsInstalled && manager.CurrentVersion != null)
                {
                    return manager.CurrentVersion.ToFullString();
                }
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"GetCurrentVersion Velopack error: {ex.Message}");
            }

            var assembly = Assembly.GetEntryAssembly() ?? Assembly.GetExecutingAssembly();
            var ver = assembly.GetName().Version;
            return ver != null ? ver.ToString(3) : "1.0.0";
        }

        public static async Task<AppUpdateInfo?> CheckForUpdateAsync(CancellationToken cancellationToken = default)
        {
            try
            {
                var manager = CreateUpdateManager();
                if (!manager.IsInstalled)
                {
                    return new AppUpdateInfo
                    {
                        IsInstalled = false,
                        IsUpdateAvailable = false,
                        CurrentVersion = GetCurrentVersion()
                    };
                }

                var newVersion = await manager.CheckForUpdatesAsync().ConfigureAwait(false);
                var currentVer = manager.CurrentVersion?.ToFullString() ?? GetCurrentVersion();

                if (newVersion == null)
                {
                    return new AppUpdateInfo
                    {
                        IsInstalled = true,
                        IsUpdateAvailable = false,
                        CurrentVersion = currentVer,
                        LatestVersion = currentVer
                    };
                }

                var targetVersion = newVersion.TargetFullRelease.Version.ToFullString();

                return new AppUpdateInfo
                {
                    IsInstalled = true,
                    IsUpdateAvailable = true,
                    CurrentVersion = currentVer,
                    LatestVersion = targetVersion,
                    ReleaseTag = $"v{targetVersion}",
                    ReleaseNotes = newVersion.TargetFullRelease.NotesMarkdown ?? string.Empty,
                    VelopackUpdate = newVersion
                };
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"CheckForUpdateAsync error: {ex.Message}");
                return null;
            }
        }

        public static async Task DownloadAndApplyUpdateAsync(
            AppUpdateInfo updateInfo,
            IProgress<double>? progress = null,
            CancellationToken cancellationToken = default)
        {
            if (updateInfo?.VelopackUpdate == null)
            {
                throw new ArgumentException("No hay información de actualización de Velopack disponible.", nameof(updateInfo));
            }

            var manager = CreateUpdateManager();
            await manager.DownloadUpdatesAsync(
                updateInfo.VelopackUpdate,
                p => progress?.Report(p),
                cancellationToken).ConfigureAwait(false);

            manager.ApplyUpdatesAndRestart(updateInfo.VelopackUpdate);
        }
    }
}
