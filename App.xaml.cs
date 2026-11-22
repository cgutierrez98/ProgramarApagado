using System;
using System.Diagnostics;
using System.IO;
using System.Text.Json;
using System.Threading;
using System.Windows;
using Microsoft.Win32;
using ProgramarApagado.Helpers;
using ProgramarApagado.Models;

namespace ProgramarApagado
{
    public partial class App : System.Windows.Application
    {
        public const string AutoTheme = "Auto";
        public const string LightTheme = "Light";
        public const string DarkTheme = "Dark";

        const string SingleInstanceMutexName = "ProgramarApagado_SingleInstance_Mutex";
        const string ActivateEventName = "ProgramarApagado_Activate_Event";

        static readonly JsonSerializerOptions JsonOptions = new() { WriteIndented = true };

        Mutex? _instanceMutex;
        EventWaitHandle? _activateEvent;
        CancellationTokenSource? _listenerCts;

        public AppSettings Settings { get; private set; } = new();

        public string CurrentThemeMode => NormalizeThemeMode(Settings.Theme);

        public bool IsDarkTheme => CurrentThemeMode switch
        {
            DarkTheme => true,
            LightTheme => false,
            _ => WindowThemeHelper.IsSystemDarkTheme()
        };

        public event EventHandler? ThemeChanged;

        protected override void OnStartup(StartupEventArgs e)
        {
            _instanceMutex = new Mutex(true, SingleInstanceMutexName, out bool createdNew);
            if (!createdNew)
            {
                SignalExistingInstance();
                Shutdown();
                return;
            }

            base.OnStartup(e);

            Settings = LoadSettings();
            ApplyTheme(Settings.Theme);
            SystemEvents.UserPreferenceChanged += SystemEvents_UserPreferenceChanged;

            StartActivationListener();

            var mainWindow = new MainWindow();
            MainWindow = mainWindow;
            mainWindow.Show();
        }

        protected override void OnExit(ExitEventArgs e)
        {
            SystemEvents.UserPreferenceChanged -= SystemEvents_UserPreferenceChanged;

            try
            {
                _listenerCts?.Cancel();
                _activateEvent?.Set();
                _activateEvent?.Dispose();
                _listenerCts?.Dispose();
                _instanceMutex?.ReleaseMutex();
                _instanceMutex?.Dispose();
            }
            catch
            {
            }

            base.OnExit(e);
        }

        public void CycleThemeMode()
        {
            var next = CurrentThemeMode switch
            {
                AutoTheme => LightTheme,
                LightTheme => DarkTheme,
                _ => AutoTheme
            };

            ApplyTheme(next);
            SaveSettings();
        }

        public void UpdateSettings(Action<AppSettings> updater)
        {
            updater(Settings);
            SaveSettings();
        }

        public void ApplyTheme(string? themeMode)
        {
            var normalized = NormalizeThemeMode(themeMode);
            Settings.Theme = normalized;

            bool useDark = normalized switch
            {
                DarkTheme => true,
                LightTheme => false,
                _ => WindowThemeHelper.IsSystemDarkTheme()
            };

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

            var newTheme = useDark ? "Themes/Fluent.Dark.xaml" : "Themes/Fluent.Light.xaml";

            try
            {
                var newDict = new ResourceDictionary { Source = new Uri(newTheme, UriKind.Relative) };
                int idx = md.IndexOf(current);
                md[idx] = newDict;

                if (MainWindow is not null)
                {
                    WindowThemeHelper.ApplyTitleBarTheme(MainWindow, useDark);
                }

                ThemeChanged?.Invoke(this, EventArgs.Empty);
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"ApplyTheme error: {ex}");
            }
        }

        void SystemEvents_UserPreferenceChanged(object sender, UserPreferenceChangedEventArgs e)
        {
            if (e.Category == UserPreferenceCategory.General && CurrentThemeMode == AutoTheme)
            {
                Dispatcher.Invoke(() => ApplyTheme(AutoTheme));
            }
        }

        void StartActivationListener()
        {
            _activateEvent = new EventWaitHandle(false, EventResetMode.AutoReset, ActivateEventName);
            _listenerCts = new CancellationTokenSource();
            var token = _listenerCts.Token;

            ThreadPool.QueueUserWorkItem(_ =>
            {
                while (!token.IsCancellationRequested)
                {
                    try
                    {
                        _activateEvent.WaitOne();
                        if (token.IsCancellationRequested)
                        {
                            break;
                        }

                        Dispatcher.Invoke(() =>
                        {
                            if (MainWindow is MainWindow mw)
                            {
                                mw.RestoreFromExternalActivation();
                            }
                        });
                    }
                    catch
                    {
                        break;
                    }
                }
            });
        }

        static void SignalExistingInstance()
        {
            try
            {
                using var existingEvent = EventWaitHandle.OpenExisting(ActivateEventName);
                existingEvent.Set();
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"SignalExistingInstance error: {ex}");
            }
        }

        static string NormalizeThemeMode(string? themeMode)
        {
            if (string.Equals(themeMode, DarkTheme, StringComparison.OrdinalIgnoreCase))
            {
                return DarkTheme;
            }

            if (string.Equals(themeMode, LightTheme, StringComparison.OrdinalIgnoreCase))
            {
                return LightTheme;
            }

            return AutoTheme;
        }

        void SaveSettings()
        {
            try
            {
                var settingsPath = GetSettingsPath();
                var directory = Path.GetDirectoryName(settingsPath);
                if (!string.IsNullOrWhiteSpace(directory))
                {
                    Directory.CreateDirectory(directory);
                }

                var json = JsonSerializer.Serialize(Settings, JsonOptions);
                File.WriteAllText(settingsPath, json);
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
