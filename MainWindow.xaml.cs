using System.Windows;
using System.Diagnostics;
using System.ComponentModel;
using System.Drawing;
using System.IO;
using System.Windows.Media;
using Forms = System.Windows.Forms;
using ProgramarApagado.ViewModels;

namespace ProgramarApagado
{
    public partial class MainWindow : Window
    {
        readonly Forms.NotifyIcon _notifyIcon;
        readonly Forms.ToolStripMenuItem _cancelMenuItem;
        bool _allowClose;
        bool _countdownWarningShown;
        MainViewModel? _viewModel;

        public MainWindow()
        {
            InitializeComponent();
            _cancelMenuItem = new Forms.ToolStripMenuItem("Cancelar apagado", null, (_, _) => CancelFromTray());
            _notifyIcon = CreateNotifyIcon();

            DataContextChanged += MainWindow_DataContextChanged;
            StateChanged += MainWindow_StateChanged;
            Closing += MainWindow_Closing;
            Closed += MainWindow_Closed;

            AttachViewModel(DataContext as MainViewModel);
            RestorePersistedSelection();
            SyncThemeIcon();
        }

        private void Preset15_Click(object sender, RoutedEventArgs e)
        {
            if (DataContext is ViewModels.MainViewModel vm) vm.SetTotalMinutes(15);
        }

        private void Preset30_Click(object sender, RoutedEventArgs e)
        {
            if (DataContext is ViewModels.MainViewModel vm) vm.SetTotalMinutes(30);
        }

        private void Preset60_Click(object sender, RoutedEventArgs e)
        {
            if (DataContext is ViewModels.MainViewModel vm) vm.SetTotalMinutes(60);
        }

        private void Preset120_Click(object sender, RoutedEventArgs e)
        {
            if (DataContext is ViewModels.MainViewModel vm) vm.SetTotalMinutes(120);
        }

        private void ThemeToggle_Click(object sender, RoutedEventArgs e)
        {
            if (System.Windows.Application.Current is App app)
            {
                app.ToggleTheme();
                SyncThemeIcon();
            }
        }

        void MainWindow_DataContextChanged(object sender, DependencyPropertyChangedEventArgs e)
        {
            if (e.OldValue is MainViewModel oldViewModel)
            {
                oldViewModel.PropertyChanged -= ViewModel_PropertyChanged;
            }

            AttachViewModel(e.NewValue as MainViewModel);
        }

        void AttachViewModel(MainViewModel? viewModel)
        {
            _viewModel = viewModel;
            if (_viewModel is null)
            {
                return;
            }

            _viewModel.PropertyChanged += ViewModel_PropertyChanged;
            UpdateTrayMenuState();
            UpdateNotifyIconText();
        }

        void ViewModel_PropertyChanged(object? sender, PropertyChangedEventArgs e)
        {
            if (_viewModel is null)
            {
                return;
            }

            switch (e.PropertyName)
            {
                case nameof(MainViewModel.SelectedHours):
                case nameof(MainViewModel.SelectedMinutes):
                case nameof(MainViewModel.SelectedSeconds):
                    PersistSelection();
                    break;
                case nameof(MainViewModel.RemainingSeconds):
                    HandleCountdownNotification();
                    UpdateNotifyIconText();
                    break;
                case nameof(MainViewModel.IsRunning):
                    if (!_viewModel.IsRunning)
                    {
                        _countdownWarningShown = false;
                    }

                    UpdateTrayMenuState();
                    UpdateNotifyIconText();
                    break;
                case nameof(MainViewModel.Status):
                    UpdateNotifyIconText();
                    break;
            }
        }

        void HandleCountdownNotification()
        {
            if (_viewModel is null)
            {
                return;
            }

            if (_viewModel.IsRunning && _viewModel.RemainingSeconds == 60 && !_countdownWarningShown)
            {
                _countdownWarningShown = true;
                _notifyIcon.Text = "Apagado en 1 minuto";
            }

            if (_viewModel.RemainingSeconds == 0)
            {
                _countdownWarningShown = false;
            }
        }

        void RestorePersistedSelection()
        {
            if (System.Windows.Application.Current is not App app || _viewModel is null)
            {
                return;
            }

            _viewModel.SelectedHours = app.Settings.SelectedHours;
            _viewModel.SelectedMinutes = app.Settings.SelectedMinutes;
            _viewModel.SelectedSeconds = app.Settings.SelectedSeconds;
        }

        void PersistSelection()
        {
            if (System.Windows.Application.Current is not App app || _viewModel is null)
            {
                return;
            }

            app.UpdateDurationSelection(_viewModel.SelectedHours, _viewModel.SelectedMinutes, _viewModel.SelectedSeconds);
        }

        Forms.NotifyIcon CreateNotifyIcon()
        {
            var contextMenu = new Forms.ContextMenuStrip();
            contextMenu.Items.Add("Abrir", null, (_, _) => RestoreFromTray());
            contextMenu.Items.Add(_cancelMenuItem);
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
                return File.Exists(iconPath) ? new Icon(iconPath) : SystemIcons.Application;
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"LoadNotifyIcon error: {ex}");
                return SystemIcons.Application;
            }
        }

        void UpdateTrayMenuState()
        {
            _cancelMenuItem.Enabled = _viewModel?.IsRunning == true;
        }

        void UpdateNotifyIconText()
        {
            if (_viewModel is null)
            {
                _notifyIcon.Text = "Programar Apagado";
                return;
            }

            var text = _viewModel.IsRunning
                ? $"Apagado en {_viewModel.RemainingTime}"
                : "Programar Apagado";
            _notifyIcon.Text = text.Length > 63 ? text[..63] : text;
        }

        void MainWindow_StateChanged(object? sender, EventArgs e)
        {
            if (WindowState != WindowState.Minimized)
            {
                return;
            }

            Hide();
            UpdateNotifyIconText();
        }

        void MainWindow_Closing(object? sender, CancelEventArgs e)
        {
            PersistSelection();

            if (!_allowClose && _viewModel?.IsRunning == true)
            {
                e.Cancel = true;
                Hide();
                UpdateNotifyIconText();
            }
        }

        void MainWindow_Closed(object? sender, EventArgs e)
        {
            _notifyIcon.Visible = false;
            _notifyIcon.Dispose();
        }

        void RestoreFromTray()
        {
            Show();
            WindowState = WindowState.Normal;
            Activate();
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

        void SyncThemeIcon()
        {
            try
            {
                if (ThemeIcon is null || System.Windows.Application.Current is not App app)
                {
                    return;
                }

                var resourceKey = app.IsDarkTheme ? "SunIcon" : "MoonIcon";
                ThemeIcon.Source = TryFindResource(resourceKey) as ImageSource;
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"SyncThemeIcon error: {ex}");
            }
        }
    }
}
