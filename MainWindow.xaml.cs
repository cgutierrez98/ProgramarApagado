using System;
using System.ComponentModel;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Windows;
using System.Windows.Media;
using Forms = System.Windows.Forms;
using ProgramarApagado.Helpers;
using ProgramarApagado.ViewModels;

namespace ProgramarApagado
{
    public partial class MainWindow : Window
    {
        readonly Forms.NotifyIcon _notifyIcon;
        readonly Forms.ToolStripMenuItem _pauseMenuItem;
        readonly Forms.ToolStripMenuItem _add5MenuItem;
        readonly Forms.ToolStripMenuItem _add15MenuItem;
        readonly Forms.ToolStripMenuItem _cancelMenuItem;
        Icon? _customTrayIcon;
        bool _allowClose;
        MainViewModel? _viewModel;

        public MainWindow()
        {
            InitializeComponent();

            _pauseMenuItem = new Forms.ToolStripMenuItem("Pausar", null, (_, _) => TogglePauseFromTray());
            _add5MenuItem = new Forms.ToolStripMenuItem("Posponer +5 min", null, (_, _) => AddMinutesFromTray(5));
            _add15MenuItem = new Forms.ToolStripMenuItem("Posponer +15 min", null, (_, _) => AddMinutesFromTray(15));
            _cancelMenuItem = new Forms.ToolStripMenuItem("Cancelar", null, (_, _) => CancelFromTray());
            _notifyIcon = CreateNotifyIcon();

            SourceInitialized += MainWindow_SourceInitialized;
            DataContextChanged += MainWindow_DataContextChanged;
            StateChanged += MainWindow_StateChanged;
            Closing += MainWindow_Closing;
            Closed += MainWindow_Closed;

            if (System.Windows.Application.Current is App app)
            {
                app.ThemeChanged += App_ThemeChanged;
            }

            AttachViewModel(DataContext as MainViewModel);
            RestorePersistedSettings();
            SyncThemeButton();
        }

        public void RestoreFromExternalActivation()
        {
            RestoreFromTray();
        }

        void MainWindow_SourceInitialized(object? sender, EventArgs e)
        {
            if (System.Windows.Application.Current is App app)
            {
                WindowThemeHelper.ApplyTitleBarTheme(this, app.IsDarkTheme);
            }
        }

        void App_ThemeChanged(object? sender, EventArgs e)
        {
            SyncThemeButton();
        }

        void ThemeToggle_Click(object sender, RoutedEventArgs e)
        {
            if (System.Windows.Application.Current is App app)
            {
                app.CycleThemeMode();
                SyncThemeButton();
            }
        }

        void MainWindow_DataContextChanged(object sender, DependencyPropertyChangedEventArgs e)
        {
            if (e.OldValue is MainViewModel oldViewModel)
            {
                DetachViewModel(oldViewModel);
            }

            AttachViewModel(e.NewValue as MainViewModel);
        }

        void AttachViewModel(MainViewModel? viewModel)
        {
            _viewModel = viewModel;
            if (_viewModel is null) return;

            _viewModel.PropertyChanged += ViewModel_PropertyChanged;
            _viewModel.SettingsChanged += ViewModel_SettingsChanged;
            _viewModel.Warning60SecondsReached += ViewModel_Warning60SecondsReached;

            UpdateTrayMenuState();
            UpdateNotifyIconText();
        }

        void DetachViewModel(MainViewModel viewModel)
        {
            viewModel.PropertyChanged -= ViewModel_PropertyChanged;
            viewModel.SettingsChanged -= ViewModel_SettingsChanged;
            viewModel.Warning60SecondsReached -= ViewModel_Warning60SecondsReached;
        }

        void ViewModel_SettingsChanged(object? sender, EventArgs e)
        {
            PersistSettings();
        }

        void ViewModel_Warning60SecondsReached(object? sender, string message)
        {
            try
            {
                _notifyIcon.ShowBalloonTip(
                    5000,
                    "Programar Apagado",
                    message,
                    Forms.ToolTipIcon.Warning);
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"ShowBalloonTip error: {ex}");
            }
        }

        void ViewModel_PropertyChanged(object? sender, PropertyChangedEventArgs e)
        {
            if (_viewModel is null) return;

            switch (e.PropertyName)
            {
                case nameof(MainViewModel.RemainingTime):
                case nameof(MainViewModel.IsRunning):
                case nameof(MainViewModel.IsPaused):
                case nameof(MainViewModel.SelectedPowerAction):
                    UpdateTrayMenuState();
                    UpdateNotifyIconText();
                    break;
            }
        }

        void RestorePersistedSettings()
        {
            if (System.Windows.Application.Current is not App app || _viewModel is null) return;
            _viewModel.LoadFromSettings(app.Settings);
        }

        void PersistSettings()
        {
            if (System.Windows.Application.Current is not App app || _viewModel is null) return;
            app.UpdateSettings(_viewModel.WriteToSettings);
        }

        Forms.NotifyIcon CreateNotifyIcon()
        {
            var contextMenu = new Forms.ContextMenuStrip();
            contextMenu.Items.Add("Abrir", null, (_, _) => RestoreFromTray());
            contextMenu.Items.Add(new Forms.ToolStripSeparator());
            contextMenu.Items.Add(_pauseMenuItem);
            contextMenu.Items.Add(_add5MenuItem);
            contextMenu.Items.Add(_add15MenuItem);
            contextMenu.Items.Add(_cancelMenuItem);
            contextMenu.Items.Add(new Forms.ToolStripSeparator());
            contextMenu.Items.Add("Buscar actualizaciones", null, (_, _) => CheckUpdateFromTray());
            contextMenu.Items.Add("Salir", null, (_, _) => ExitApplication());
            contextMenu.Opening += (_, _) => UpdateTrayMenuState();

            var notifyIcon = new Forms.NotifyIcon
            {
                Visible = true,
                Text = "Programar Apagado",
                ContextMenuStrip = contextMenu,
                Icon = LoadNotifyIcon(),
            };
            notifyIcon.DoubleClick += (_, _) => RestoreFromTray();
            return notifyIcon;
        }

        Icon LoadNotifyIcon()
        {
            try
            {
                var iconPath = Path.Combine(AppContext.BaseDirectory, "assets", "appicon.ico");
                if (File.Exists(iconPath))
                {
                    _customTrayIcon = new Icon(iconPath);
                    return _customTrayIcon;
                }
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"LoadNotifyIcon error: {ex}");
            }

            return SystemIcons.Application;
        }

        void UpdateTrayMenuState()
        {
            bool running = _viewModel?.IsRunning == true;
            _pauseMenuItem.Enabled = running;
            _pauseMenuItem.Text = _viewModel?.IsPaused == true ? "Reanudar" : "Pausar";
            _add5MenuItem.Enabled = running;
            _add15MenuItem.Enabled = running;
            _cancelMenuItem.Enabled = running;
        }

        void UpdateNotifyIconText()
        {
            if (_viewModel is null || !_viewModel.IsRunning)
            {
                _notifyIcon.Text = "Programar Apagado";
                return;
            }

            var prefix = _viewModel.IsPaused
                ? "En pausa"
                : _viewModel.SelectedPowerActionOption.Label;
            var text = $"{prefix}: {_viewModel.RemainingTime}";
            _notifyIcon.Text = text.Length > 63 ? text[..63] : text;
        }

        void MainWindow_StateChanged(object? sender, EventArgs e)
        {
            if (WindowState != WindowState.Minimized) return;

            Hide();
            UpdateNotifyIconText();
        }

        void MainWindow_Closing(object? sender, CancelEventArgs e)
        {
            PersistSettings();

            if (!_allowClose && _viewModel?.IsRunning == true)
            {
                e.Cancel = true;
                Hide();
                UpdateNotifyIconText();
            }
        }

        void MainWindow_Closed(object? sender, EventArgs e)
        {
            if (System.Windows.Application.Current is App app)
            {
                app.ThemeChanged -= App_ThemeChanged;
            }

            if (_viewModel is not null)
            {
                DetachViewModel(_viewModel);
            }

            _notifyIcon.Visible = false;
            _notifyIcon.Dispose();
            _customTrayIcon?.Dispose();
        }

        void RestoreFromTray()
        {
            Show();
            WindowState = WindowState.Normal;
            Activate();
        }

        void TogglePauseFromTray()
        {
            if (_viewModel?.PauseResumeCommand.CanExecute(null) == true)
            {
                _viewModel.PauseResumeCommand.Execute(null);
            }
        }

        void AddMinutesFromTray(int minutes)
        {
            if (_viewModel?.AddMinutesCommand.CanExecute(minutes) == true)
            {
                _viewModel.AddMinutesCommand.Execute(minutes);
            }
        }

        void CancelFromTray()
        {
            if (_viewModel?.CancelCommand.CanExecute(null) == true)
            {
                _viewModel.CancelCommand.Execute(null);
            }
        }

        void ExitApplication()
        {
            _allowClose = true;
            Close();
        }

        void CheckUpdateFromTray()
        {
            RestoreFromTray();
            if (_viewModel?.CheckUpdateCommand.CanExecute(null) == true)
            {
                _viewModel.CheckUpdateCommand.Execute(null);
            }
        }

        void SyncThemeButton()
        {
            try
            {
                if (ThemeIcon is null || ThemeToggleButton is null || System.Windows.Application.Current is not App app)
                {
                    return;
                }

                string resourceKey;
                string tooltip;

                switch (app.CurrentThemeMode)
                {
                    case App.LightTheme:
                        resourceKey = "SunIcon";
                        tooltip = "Tema: Claro (clic para cambiar)";
                        break;
                    case App.DarkTheme:
                        resourceKey = "MoonIcon";
                        tooltip = "Tema: Oscuro (clic para cambiar)";
                        break;
                    default:
                        resourceKey = "AutoThemeIcon";
                        tooltip = "Tema: Automático según Windows (clic para cambiar)";
                        break;
                }

                ThemeIcon.Source = TryFindResource(resourceKey) as ImageSource;
                ThemeToggleButton.ToolTip = tooltip;
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"SyncThemeButton error: {ex}");
            }
        }
    }
}
