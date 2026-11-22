using System.Windows;
using System;
using System.Diagnostics;
using System.IO;
using System.Text.Json;
using ProgramarApagado.Models;

namespace ProgramarApagado
{
    public partial class App : System.Windows.Application
    {
        const string LightTheme = "Light";
        const string DarkTheme = "Dark";

        static readonly JsonSerializerOptions JsonOptions = new() { WriteIndented = true };

        public AppSettings Settings { get; private set; } = new();

        public bool IsDarkTheme => string.Equals(Settings.Theme, DarkTheme, StringComparison.OrdinalIgnoreCase);

        protected override void OnStartup(StartupEventArgs e)
        {
            base.OnStartup(e);
            Settings = LoadSettings();
            ApplyTheme(Settings.Theme);

            var mainWindow = new MainWindow();
            MainWindow = mainWindow;
            mainWindow.Show();
        }

        public void ToggleTheme()
        {
            ApplyTheme(IsDarkTheme ? LightTheme : DarkTheme);
            SaveSettings();
        }

        public void UpdateDurationSelection(int hours, int minutes, int seconds)
        {
            Settings.SelectedHours = hours;
            Settings.SelectedMinutes = minutes;
            Settings.SelectedSeconds = seconds;
            SaveSettings();
        }

        public void ApplyTheme(string? themeName)
        {
            var normalizedTheme = string.Equals(themeName, DarkTheme, StringComparison.OrdinalIgnoreCase)
                ? DarkTheme
                : LightTheme;
            var md = Resources.MergedDictionaries;
            ResourceDictionary? current = null;

            foreach (var d in md)
            {
                if (d.Source != null && d.Source.OriginalString.Contains("Fluent."))
                {
                    current = d;
                    break;
                }
            }

            if (current is null)
            {
                return;
            }

            var newTheme = normalizedTheme == DarkTheme ? "Themes/Fluent.Dark.xaml" : "Themes/Fluent.Light.xaml";

            try
            {
                var newDict = new ResourceDictionary() { Source = new Uri(newTheme, UriKind.Relative) };
                int idx = md.IndexOf(current);
                md[idx] = newDict;
                Settings.Theme = normalizedTheme;
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"ToggleTheme error: {ex}");
            }
        }

        void SaveSettings()
        {
            try
            {
                var directory = Path.GetDirectoryName(GetSettingsPath());
                if (!string.IsNullOrWhiteSpace(directory))
                {
                    Directory.CreateDirectory(directory);
                }

                var json = JsonSerializer.Serialize(Settings, JsonOptions);
                File.WriteAllText(GetSettingsPath(), json);
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"SaveSettings error: {ex}");
            }
        }

        static AppSettings LoadSettings()
        {
            try
            {
                var settingsPath = GetSettingsPath();
                if (!File.Exists(settingsPath))
                {
                    return new AppSettings();
                }

                var json = File.ReadAllText(settingsPath);
                return JsonSerializer.Deserialize<AppSettings>(json, JsonOptions) ?? new AppSettings();
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"LoadSettings error: {ex}");
                return new AppSettings();
            }
        }

        static string GetSettingsPath()
        {
            return Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                "ProgramarApagado",
                "settings.json");
        }
    }
}

