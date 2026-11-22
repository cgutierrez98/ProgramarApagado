using System;
using System.Diagnostics;
using System.IO;
using System.IO.Compression;
using System.Net.Http;
using System.Reflection;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using ProgramarApagado.Models;

namespace ProgramarApagado.Helpers
{
    public static class UpdateHelper
    {
        private const string RepoOwner = "cgutierrez98";
        private const string RepoName = "ProgramarApagado";
        private static readonly HttpClient HttpClient = CreateHttpClient();

        private static HttpClient CreateHttpClient()
        {
            var client = new HttpClient();
            client.DefaultRequestHeaders.UserAgent.ParseAdd("ProgramarApagado-Updater");
            client.Timeout = TimeSpan.FromSeconds(15);
            return client;
        }

        public static Version GetCurrentVersion()
        {
            var assembly = Assembly.GetEntryAssembly() ?? Assembly.GetExecutingAssembly();
            var ver = assembly.GetName().Version;
            return ver ?? new Version(1, 0, 0);
        }

        public static async Task<UpdateInfo?> CheckForUpdateAsync(CancellationToken cancellationToken = default)
        {
            try
            {
                var url = $"https://api.github.com/repos/{RepoOwner}/{RepoName}/releases/latest";
                using var response = await HttpClient.GetAsync(url, cancellationToken).ConfigureAwait(false);
                if (!response.IsSuccessStatusCode)
                {
                    return null;
                }

                var json = await response.Content.ReadAsStringAsync(cancellationToken).ConfigureAwait(false);
                var release = JsonSerializer.Deserialize<GitHubRelease>(json);
                if (release == null || string.IsNullOrWhiteSpace(release.TagName))
                {
                    return null;
                }

                var tagClean = release.TagName.TrimStart('v', 'V');
                if (!Version.TryParse(tagClean, out var latestVer))
                {
                    var dashIdx = tagClean.IndexOf('-');
                    if (dashIdx > 0)
                    {
                        Version.TryParse(tagClean[..dashIdx], out latestVer);
                    }
                }

                latestVer ??= new Version(1, 0, 0);
                var currentVer = GetCurrentVersion();

                bool isAvailable = latestVer > currentVer;

                string downloadUrl = string.Empty;
                foreach (var asset in release.Assets)
                {
                    if (asset.Name.EndsWith(".zip", StringComparison.OrdinalIgnoreCase))
                    {
                        downloadUrl = asset.BrowserDownloadUrl;
                        break;
                    }
                }

                return new UpdateInfo
                {
                    IsUpdateAvailable = isAvailable,
                    CurrentVersion = currentVer,
                    LatestVersion = latestVer,
                    ReleaseTag = release.TagName,
                    ReleaseNotes = release.Body,
                    DownloadUrl = downloadUrl,
                    ReleasePageUrl = release.HtmlUrl
                };
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"CheckForUpdateAsync error: {ex.Message}");
                return null;
            }
        }

        public static async Task DownloadAndApplyUpdateAsync(
            string downloadUrl,
            IProgress<double>? progress = null,
            CancellationToken cancellationToken = default)
        {
            if (string.IsNullOrWhiteSpace(downloadUrl))
            {
                throw new ArgumentException("Download URL is empty", nameof(downloadUrl));
            }

            var tempDir = Path.Combine(Path.GetTempPath(), "ProgramarApagado_Update_" + Guid.NewGuid().ToString("N")[..8]);
            Directory.CreateDirectory(tempDir);

            var zipPath = Path.Combine(tempDir, "update.zip");
            var extractDir = Path.Combine(tempDir, "extracted");

            using (var response = await HttpClient.GetAsync(downloadUrl, HttpCompletionOption.ResponseHeadersRead, cancellationToken).ConfigureAwait(false))
            {
                response.EnsureSuccessStatusCode();
                var totalBytes = response.Content.Headers.ContentLength ?? -1L;

                using (var contentStream = await response.Content.ReadAsStreamAsync(cancellationToken).ConfigureAwait(false))
                using (var fileStream = new FileStream(zipPath, FileMode.Create, FileAccess.Write, FileShare.None, 8192, true))
                {
                    var buffer = new byte[8192];
                    long totalRead = 0;
                    int bytesRead;

                    while ((bytesRead = await contentStream.ReadAsync(buffer, 0, buffer.Length, cancellationToken).ConfigureAwait(false)) > 0)
                    {
                        await fileStream.WriteAsync(buffer, 0, bytesRead, cancellationToken).ConfigureAwait(false);
                        totalRead += bytesRead;

                        if (totalBytes > 0 && progress != null)
                        {
                            progress.Report((double)totalRead / totalBytes * 100.0);
                        }
                    }
                }
            }

            ZipFile.ExtractToDirectory(zipPath, extractDir, true);

            var currentExe = Environment.ProcessPath ?? Process.GetCurrentProcess().MainModule?.FileName;
            if (string.IsNullOrWhiteSpace(currentExe))
            {
                throw new InvalidOperationException("Could not determine current executable path.");
            }

            var currentAppDir = Path.GetDirectoryName(currentExe)!;
            var scriptPath = Path.Combine(tempDir, "apply_update.cmd");

            // Look inside extractDir. If the zip contained a nested single folder or direct files:
            string sourceFilesDir = extractDir;
            var innerDirs = Directory.GetDirectories(extractDir);
            var innerFiles = Directory.GetFiles(extractDir);
            if (innerFiles.Length == 0 && innerDirs.Length == 1)
            {
                sourceFilesDir = innerDirs[0];
            }

            int pid = Environment.ProcessId;

            // Script batch that waits for the current process to close, copies all files, and restarts the app
            var batchContent = $@"@echo off
setlocal
chcp 65001 >nul
title Actualizando Programar Apagado...

:wait_loop
tasklist /fi ""PID eq {pid}"" | find ""{pid}"" >nul
if not errorlevel 1 (
    timeout /t 1 /nobreak >nul
    goto wait_loop
)

timeout /t 1 /nobreak >nul

robocopy ""{sourceFilesDir}"" ""{currentAppDir}"" /E /IS /IT /NP /R:3 /W:1 >nul

start """" ""{currentExe}""

(goto) 2>nul & del ""%~f0""
";

            await File.WriteAllTextAsync(scriptPath, batchContent, cancellationToken).ConfigureAwait(false);

            var startInfo = new ProcessStartInfo
            {
                FileName = "cmd.exe",
                Arguments = $"/c \"{scriptPath}\"",
                UseShellExecute = true,
                CreateNoWindow = true,
                WindowStyle = ProcessWindowStyle.Hidden
            };

            Process.Start(startInfo);

            System.Windows.Application.Current.Dispatcher.Invoke(() =>
            {
                System.Windows.Application.Current.Shutdown();
            });
        }
    }
}
