using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Runtime.CompilerServices;
using System.Windows.Shell;
using System.Windows.Threading;
using ProgramarApagado.Helpers;
using ProgramarApagado.Models;

namespace ProgramarApagado.ViewModels
{
    public sealed class PowerActionOption
    {
        public PowerAction Action { get; init; }
        public string Label { get; init; } = string.Empty;
        public string VerbFuture { get; init; } = string.Empty;
        public string ActionButtonText { get; init; } = string.Empty;
        public string Noun { get; init; } = string.Empty;

        public override string ToString() => Label;
    }

    public class MainViewModel : INotifyPropertyChanged
    {
        readonly DispatcherTimer _timer;
        DateTimeOffset? _targetTime;
        TimeSpan _pausedRemaining;
        double _initialTotalSeconds;
        bool _warningRaised;
        bool _suppressSettingsChanged;

        public IReadOnlyList<PowerActionOption> PowerActions { get; } = new[]
        {
            new PowerActionOption
            {
                Action = PowerAction.Shutdown,
                Label = "Apagar equipo",
                VerbFuture = "Se apagará",
                ActionButtonText = "Programar apagado",
                Noun = "apagado"
            },
            new PowerActionOption
            {
                Action = PowerAction.Restart,
                Label = "Reiniciar equipo",
                VerbFuture = "Se reiniciará",
                ActionButtonText = "Programar reinicio",
                Noun = "reinicio"
            },
            new PowerActionOption
            {
                Action = PowerAction.Sleep,
                Label = "Suspender",
                VerbFuture = "Se suspenderá",
                ActionButtonText = "Programar suspensión",
                Noun = "suspensión"
            },
            new PowerActionOption
            {
                Action = PowerAction.Hibernate,
                Label = "Hibernar",
                VerbFuture = "Se hibernará",
                ActionButtonText = "Programar hibernación",
                Noun = "hibernación"
            },
            new PowerActionOption
            {
                Action = PowerAction.Lock,
                Label = "Bloquear sesión",
                VerbFuture = "Se bloqueará",
                ActionButtonText = "Programar bloqueo",
                Noun = "bloqueo"
            }
        };

        public int[] HoursList { get; } = CreateRange(0, 23);
        public int[] MinutesList { get; } = CreateRange(0, 59);
        public int[] SecondsList { get; } = CreateRange(0, 59);

        PowerActionOption _selectedPowerActionOption;
        public PowerActionOption SelectedPowerActionOption
        {
            get => _selectedPowerActionOption;
            set
            {
                if (value is null || ReferenceEquals(_selectedPowerActionOption, value)) return;
                _selectedPowerActionOption = value;
                OnPropertyChanged();
                OnPropertyChanged(nameof(SelectedPowerAction));
                OnPropertyChanged(nameof(StartButtonText));
                OnPropertyChanged(nameof(CanForceClose));
                OnPropertyChanged(nameof(CanEditForceClose));
                UpdatePreview();
                NotifySettingsChanged();
            }
        }

        public PowerAction SelectedPowerAction => _selectedPowerActionOption.Action;
        public string StartButtonText => _selectedPowerActionOption.ActionButtonText;
        public bool CanForceClose => SelectedPowerAction != PowerAction.Lock;

        ScheduleMode _scheduleMode = ScheduleMode.Countdown;
        public ScheduleMode ScheduleMode
        {
            get => _scheduleMode;
            set
            {
                if (_scheduleMode == value) return;
                _scheduleMode = value;
                OnPropertyChanged();
                OnPropertyChanged(nameof(IsCountdownMode));
                OnPropertyChanged(nameof(IsSpecificTimeMode));
                UpdatePreview();
                NotifySettingsChanged();
            }
        }

        public bool IsCountdownMode
        {
            get => _scheduleMode == ScheduleMode.Countdown;
            set
            {
                if (value) ScheduleMode = ScheduleMode.Countdown;
            }
        }

        public bool IsSpecificTimeMode
        {
            get => _scheduleMode == ScheduleMode.SpecificTime;
            set
            {
                if (value) ScheduleMode = ScheduleMode.SpecificTime;
            }
        }

        int _selectedHours;
        public int SelectedHours
        {
            get => _selectedHours;
            set
            {
                int clamped = Math.Clamp(value, 0, 23);
                if (_selectedHours == clamped) return;
                _selectedHours = clamped;
                OnPropertyChanged();
                OnPropertyChanged(nameof(ActivePresetMinutes));
                UpdatePreview();
                NotifySettingsChanged();
            }
        }

        int _selectedMinutes = 5;
        public int SelectedMinutes
        {
            get => _selectedMinutes;
            set
            {
                int clamped = Math.Clamp(value, 0, 59);
                if (_selectedMinutes == clamped) return;
                _selectedMinutes = clamped;
                OnPropertyChanged();
                OnPropertyChanged(nameof(ActivePresetMinutes));
                UpdatePreview();
                NotifySettingsChanged();
            }
        }

        int _selectedSeconds;
        public int SelectedSeconds
        {
            get => _selectedSeconds;
            set
            {
                int clamped = Math.Clamp(value, 0, 59);
                if (_selectedSeconds == clamped) return;
                _selectedSeconds = clamped;
                OnPropertyChanged();
                OnPropertyChanged(nameof(ActivePresetMinutes));
                UpdatePreview();
                NotifySettingsChanged();
            }
        }

        int _targetHour = 23;
        public int TargetHour
        {
            get => _targetHour;
            set
            {
                int clamped = Math.Clamp(value, 0, 23);
                if (_targetHour == clamped) return;
                _targetHour = clamped;
                OnPropertyChanged();
                UpdatePreview();
                NotifySettingsChanged();
            }
        }

        int _targetMinute = 30;
        public int TargetMinute
        {
            get => _targetMinute;
            set
            {
                int clamped = Math.Clamp(value, 0, 59);
                if (_targetMinute == clamped) return;
                _targetMinute = clamped;
                OnPropertyChanged();
                UpdatePreview();
                NotifySettingsChanged();
            }
        }

        bool _forceClose;
        public bool ForceClose
        {
            get => _forceClose;
            set
            {
                if (_forceClose == value) return;
                _forceClose = value;
                OnPropertyChanged();
                NotifySettingsChanged();
            }
        }

        public int? ActivePresetMinutes
        {
            get
            {
                if (!IsCountdownMode || SelectedSeconds != 0) return null;
                int total = SelectedHours * 60 + SelectedMinutes;
                return total is 15 or 30 or 60 or 120 ? total : null;
            }
        }

        string _status = "Listo para programar.";
        public string Status
        {
            get => _status;
            set
            {
                if (_status == value) return;
                _status = value;
                OnPropertyChanged();
            }
        }

        string _remaining = "00:05:00";
        public string RemainingTime
        {
            get => _remaining;
            private set
            {
                if (_remaining == value) return;
                _remaining = value;
                OnPropertyChanged();
            }
        }

        int _remainingSeconds = 300;
        public int RemainingSeconds
        {
            get => _remainingSeconds;
            private set
            {
                if (_remainingSeconds == value) return;
                _remainingSeconds = value;
                OnPropertyChanged();
            }
        }

        string _estimatedTimeText = string.Empty;
        public string EstimatedTimeText
        {
            get => _estimatedTimeText;
            private set
            {
                if (_estimatedTimeText == value) return;
                _estimatedTimeText = value;
                OnPropertyChanged();
            }
        }

        double _progress;
        public double Progress
        {
            get => _progress;
            private set
            {
                if (Math.Abs(_progress - value) < 0.001) return;
                _progress = value;
                OnPropertyChanged();
                OnPropertyChanged(nameof(TaskbarProgressValue));
            }
        }

        public double TaskbarProgressValue => Math.Clamp(Progress / 100.0, 0.0, 1.0);

        TaskbarItemProgressState _taskbarProgressState = TaskbarItemProgressState.None;
        public TaskbarItemProgressState TaskbarProgressState
        {
            get => _taskbarProgressState;
            private set
            {
                if (_taskbarProgressState == value) return;
                _taskbarProgressState = value;
                OnPropertyChanged();
            }
        }

        string _urgencyLevel = "Normal";
        /// <summary>
        /// "Normal", "Warning" (<= 5 min), or "Critical" (<= 1 min)
        /// </summary>
        public string UrgencyLevel
        {
            get => _urgencyLevel;
            private set
            {
                if (_urgencyLevel == value) return;
                _urgencyLevel = value;
                OnPropertyChanged();
            }
        }

        bool _isRunning;
        public bool IsRunning
        {
            get => _isRunning;
            private set
            {
                if (_isRunning == value) return;
                _isRunning = value;
                OnPropertyChanged();
                OnPropertyChanged(nameof(CanEditConfiguration));
                OnPropertyChanged(nameof(CanEditForceClose));
                RaiseAllCommandsCanExecute();
            }
        }

        bool _isPaused;
        public bool IsPaused
        {
            get => _isPaused;
            private set
            {
                if (_isPaused == value) return;
                _isPaused = value;
                OnPropertyChanged();
                OnPropertyChanged(nameof(PauseResumeText));
                RaiseAllCommandsCanExecute();
            }
        }

        public bool CanEditConfiguration => !IsRunning;
        public bool CanEditForceClose => !IsRunning && CanForceClose;
        public string PauseResumeText => IsPaused ? "Reanudar" : "Pausar";

        // Update properties
        bool _isUpdateAvailable;
        public bool IsUpdateAvailable
        {
            get => _isUpdateAvailable;
            private set
            {
                if (_isUpdateAvailable == value) return;
                _isUpdateAvailable = value;
                OnPropertyChanged();
            }
        }

        bool _isUpdating;
        public bool IsUpdating
        {
            get => _isUpdating;
            private set
            {
                if (_isUpdating == value) return;
                _isUpdating = value;
                OnPropertyChanged();
                UpdateNowCommand?.RaiseCanExecuteChanged();
            }
        }

        string _updateVersionText = string.Empty;
        public string UpdateVersionText
        {
            get => _updateVersionText;
            private set
            {
                if (_updateVersionText == value) return;
                _updateVersionText = value;
                OnPropertyChanged();
            }
        }

        double _updateDownloadProgress;
        public double UpdateDownloadProgress
        {
            get => _updateDownloadProgress;
            private set
            {
                if (Math.Abs(_updateDownloadProgress - value) < 0.1) return;
                _updateDownloadProgress = value;
                OnPropertyChanged();
            }
        }

        UpdateInfo? _currentUpdateInfo;
        public string CurrentAppVersion => UpdateHelper.GetCurrentVersion();

        public RelayCommand StartCommand { get; }
        public RelayCommand CancelCommand { get; }
        public RelayCommand PauseResumeCommand { get; }
        public RelayCommand<int> ApplyPresetCommand { get; }
        public RelayCommand<int> AddMinutesCommand { get; }
        public RelayCommand CheckUpdateCommand { get; }
        public RelayCommand UpdateNowCommand { get; }
        public RelayCommand DismissUpdateCommand { get; }

        public event EventHandler? SettingsChanged;
        public event EventHandler<string>? Warning60SecondsReached;

        public MainViewModel()
        {
            _selectedPowerActionOption = PowerActions[0];

            StartCommand = new RelayCommand(StartSchedule, () => !IsRunning);
            CancelCommand = new RelayCommand(CancelSchedule, () => IsRunning);
            PauseResumeCommand = new RelayCommand(TogglePause, () => IsRunning);
            ApplyPresetCommand = new RelayCommand<int>(ApplyPreset, _ => !IsRunning);
            AddMinutesCommand = new RelayCommand<int>(AddMinutes, _ => IsRunning);
            CheckUpdateCommand = new RelayCommand(async () => await CheckForUpdatesAsync(manual: true), () => !IsUpdating);
            UpdateNowCommand = new RelayCommand(async () => await ApplyUpdateAsync(), () => IsUpdateAvailable && !IsUpdating);
            DismissUpdateCommand = new RelayCommand(() => IsUpdateAvailable = false);

            _timer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(250) };
            _timer.Tick += Timer_Tick;

            UpdatePreview();

            // Check for updates in background shortly after start
            _ = CheckForUpdatesAsync(manual: false);
        }

        public void LoadFromSettings(AppSettings settings)
        {
            _suppressSettingsChanged = true;
            try
            {
                SelectedHours = settings.SelectedHours;
                SelectedMinutes = settings.SelectedMinutes;
                SelectedSeconds = settings.SelectedSeconds;
                TargetHour = settings.TargetHour;
                TargetMinute = settings.TargetMinute;
                ForceClose = settings.ForceClose;

                if (Enum.TryParse<ScheduleMode>(settings.ScheduleMode, true, out var mode))
                {
                    ScheduleMode = mode;
                }

                if (Enum.TryParse<PowerAction>(settings.PowerAction, true, out var action))
                {
                    foreach (var opt in PowerActions)
                    {
                        if (opt.Action == action)
                        {
                            SelectedPowerActionOption = opt;
                            break;
                        }
                    }
                }
            }
            finally
            {
                _suppressSettingsChanged = false;
            }

            UpdatePreview();
        }

        public void WriteToSettings(AppSettings settings)
        {
            settings.SelectedHours = SelectedHours;
            settings.SelectedMinutes = SelectedMinutes;
            settings.SelectedSeconds = SelectedSeconds;
            settings.TargetHour = TargetHour;
            settings.TargetMinute = TargetMinute;
            settings.ScheduleMode = ScheduleMode.ToString();
            settings.PowerAction = SelectedPowerAction.ToString();
            settings.ForceClose = ForceClose;
        }

        public void ApplyPreset(int minutes)
        {
            if (IsRunning || minutes <= 0) return;

            _suppressSettingsChanged = true;
            try
            {
                ScheduleMode = ScheduleMode.Countdown;
                SelectedHours = minutes / 60;
                SelectedMinutes = minutes % 60;
                SelectedSeconds = 0;
            }
            finally
            {
                _suppressSettingsChanged = false;
            }

            OnPropertyChanged(nameof(ActivePresetMinutes));
            UpdatePreview();
            Status = $"Seleccionado {minutes} minutos.";
            NotifySettingsChanged();
        }

        public void AddMinutes(int minutes)
        {
            if (!IsRunning || minutes <= 0) return;

            var delta = TimeSpan.FromMinutes(minutes);
            if (IsPaused)
            {
                _pausedRemaining += delta;
                _initialTotalSeconds = Math.Max(_initialTotalSeconds + delta.TotalSeconds, _pausedRemaining.TotalSeconds);
                UpdateRunningDisplay(_pausedRemaining);
            }
            else if (_targetTime.HasValue)
            {
                _targetTime = _targetTime.Value + delta;
                var rem = _targetTime.Value - DateTimeOffset.Now;
                _initialTotalSeconds = Math.Max(_initialTotalSeconds + delta.TotalSeconds, rem.TotalSeconds);
                if (rem.TotalSeconds > 60)
                {
                    _warningRaised = false;
                }
                UpdateRunningDisplay(rem);
            }

            Status = $"Se añadieron +{minutes} min. {EstimatedTimeText}";
        }

        void StartSchedule()
        {
            var now = DateTimeOffset.Now;
            DateTimeOffset target;

            if (ScheduleMode == ScheduleMode.Countdown)
            {
                var totalSeconds = SelectedHours * 3600 + SelectedMinutes * 60 + SelectedSeconds;
                if (totalSeconds <= 0)
                {
                    Status = "Introduce un tiempo mayor que 0.";
                    return;
                }

                target = now.AddSeconds(totalSeconds);
                _initialTotalSeconds = totalSeconds;
            }
            else
            {
                target = ComputeNextTargetTime(now, TargetHour, TargetMinute);
                _initialTotalSeconds = Math.Max(1, (target - now).TotalSeconds);
            }

            _targetTime = target;
            _pausedRemaining = TimeSpan.Zero;
            _warningRaised = false;
            IsPaused = false;
            Progress = 0;
            IsRunning = true;

            var remaining = target - now;
            UpdateRunningDisplay(remaining);
            Status = $"Programado ({_selectedPowerActionOption.Noun}): {EstimatedTimeText}";

            _timer.Start();
        }

        void TogglePause()
        {
            if (!IsRunning) return;

            if (!IsPaused)
            {
                _timer.Stop();
                _pausedRemaining = _targetTime.HasValue
                    ? MaxZero(_targetTime.Value - DateTimeOffset.Now)
                    : TimeSpan.Zero;
                IsPaused = true;
                TaskbarProgressState = TaskbarItemProgressState.Paused;
                EstimatedTimeText = "En pausa · pulsa Reanudar para continuar";
                Status = $"Cuenta atrás en pausa ({RemainingTime}).";
            }
            else
            {
                _targetTime = DateTimeOffset.Now + _pausedRemaining;
                IsPaused = false;
                UpdateRunningDisplay(_pausedRemaining);
                Status = $"Cuenta atrás reanudada. {EstimatedTimeText}";
                _timer.Start();
            }
        }

        void CancelSchedule()
        {
            _timer.Stop();
            _targetTime = null;
            _pausedRemaining = TimeSpan.Zero;
            _initialTotalSeconds = 0;
            _warningRaised = false;
            IsPaused = false;
            IsRunning = false;
            Progress = 0;
            UrgencyLevel = "Normal";
            TaskbarProgressState = TaskbarItemProgressState.None;

            UpdatePreview();
            Status = $"Acción cancelada ({_selectedPowerActionOption.Noun}).";
        }

        void Timer_Tick(object? sender, EventArgs e)
        {
            if (!IsRunning || IsPaused || !_targetTime.HasValue) return;

            var remaining = _targetTime.Value - DateTimeOffset.Now;
            if (remaining <= TimeSpan.Zero)
            {
                _timer.Stop();
                Progress = 100;
                RemainingSeconds = 0;
                RemainingTime = "00:00:00";
                UrgencyLevel = "Critical";
                TaskbarProgressState = TaskbarItemProgressState.Error;
                Status = $"Ejecutando {_selectedPowerActionOption.Noun}...";
                IsRunning = false;
                IsPaused = false;
                _warningRaised = false;

                var action = SelectedPowerAction;
                var force = ForceClose;
                ShutdownHelper.Execute(action, force);
                return;
            }

            UpdateRunningDisplay(remaining);

            int wholeSeconds = (int)Math.Ceiling(remaining.TotalSeconds);
            if (!_warningRaised && wholeSeconds <= 60)
            {
                _warningRaised = true;
                var msg = $"Falta menos de 1 minuto para: {_selectedPowerActionOption.Label.ToLowerInvariant()}.";
                Status = msg;
                Warning60SecondsReached?.Invoke(this, msg);
            }
        }

        void UpdateRunningDisplay(TimeSpan remaining)
        {
            var clamped = MaxZero(remaining);
            int wholeSeconds = (int)Math.Ceiling(clamped.TotalSeconds);
            RemainingSeconds = wholeSeconds;
            RemainingTime = FormatTimeSpan(TimeSpan.FromSeconds(wholeSeconds));

            if (_initialTotalSeconds > 0)
            {
                double elapsed = _initialTotalSeconds - clamped.TotalSeconds;
                Progress = Math.Clamp(100.0 * elapsed / _initialTotalSeconds, 0, 100);
            }

            if (wholeSeconds <= 60)
            {
                UrgencyLevel = "Critical";
                TaskbarProgressState = IsPaused ? TaskbarItemProgressState.Paused : TaskbarItemProgressState.Error;
            }
            else if (wholeSeconds <= 300)
            {
                UrgencyLevel = "Warning";
                TaskbarProgressState = IsPaused ? TaskbarItemProgressState.Paused : TaskbarItemProgressState.Normal;
            }
            else
            {
                UrgencyLevel = "Normal";
                TaskbarProgressState = IsPaused ? TaskbarItemProgressState.Paused : TaskbarItemProgressState.Normal;
            }

            if (!IsPaused && _targetTime.HasValue)
            {
                EstimatedTimeText = FormatEstimatedTime(_targetTime.Value);
            }
        }

        void UpdatePreview()
        {
            if (IsRunning) return;

            var now = DateTimeOffset.Now;
            if (ScheduleMode == ScheduleMode.Countdown)
            {
                int totalSeconds = SelectedHours * 3600 + SelectedMinutes * 60 + SelectedSeconds;
                RemainingSeconds = totalSeconds;
                RemainingTime = FormatTimeSpan(TimeSpan.FromSeconds(totalSeconds));

                EstimatedTimeText = totalSeconds > 0
                    ? FormatEstimatedTime(now.AddSeconds(totalSeconds))
                    : "Selecciona un tiempo mayor que 0";
            }
            else
            {
                var target = ComputeNextTargetTime(now, TargetHour, TargetMinute);
                int totalSeconds = (int)Math.Ceiling((target - now).TotalSeconds);
                RemainingSeconds = totalSeconds;
                RemainingTime = FormatTimeSpan(TimeSpan.FromSeconds(totalSeconds));
                EstimatedTimeText = FormatEstimatedTime(target);
            }
        }

        string FormatEstimatedTime(DateTimeOffset target)
        {
            var today = DateTimeOffset.Now.Date;
            string dayLabel = target.Date == today ? "hoy" : "mañana";
            return $"{_selectedPowerActionOption.VerbFuture} {dayLabel} a las {target:HH:mm}";
        }

        static DateTimeOffset ComputeNextTargetTime(DateTimeOffset now, int hour, int minute)
        {
            var candidate = new DateTimeOffset(
                now.Year, now.Month, now.Day, hour, minute, 0, now.Offset);
            if (candidate <= now.AddSeconds(1))
            {
                candidate = candidate.AddDays(1);
            }
            return candidate;
        }

        static string FormatTimeSpan(TimeSpan ts)
        {
            int totalHours = (int)ts.TotalHours;
            return $"{totalHours:00}:{ts.Minutes:00}:{ts.Seconds:00}";
        }

        static TimeSpan MaxZero(TimeSpan ts) => ts < TimeSpan.Zero ? TimeSpan.Zero : ts;

        static int[] CreateRange(int from, int to)
        {
            var len = to - from + 1;
            var arr = new int[len];
            for (int i = 0; i < len; i++) arr[i] = from + i;
            return arr;
        }

        void RaiseAllCommandsCanExecute()
        {
            StartCommand.RaiseCanExecuteChanged();
            CancelCommand.RaiseCanExecuteChanged();
            PauseResumeCommand.RaiseCanExecuteChanged();
            ApplyPresetCommand.RaiseCanExecuteChanged();
            AddMinutesCommand.RaiseCanExecuteChanged();
            CheckUpdateCommand.RaiseCanExecuteChanged();
            UpdateNowCommand.RaiseCanExecuteChanged();
        }

        public async System.Threading.Tasks.Task CheckForUpdatesAsync(bool manual = false)
        {
            if (IsUpdating) return;

            try
            {
                var update = await UpdateHelper.CheckForUpdateAsync();
                if (update != null && update.IsUpdateAvailable)
                {
                    _currentUpdateInfo = update;
                    UpdateVersionText = $"Nueva versión {update.ReleaseTag} disponible (actual: v{CurrentAppVersion})";
                    IsUpdateAvailable = true;
                    UpdateNowCommand.RaiseCanExecuteChanged();
                }
                else if (manual)
                {
                    if (update != null && !update.IsInstalled)
                    {
                        Status = $"Las actualizaciones automáticas requieren la versión instalada (actual: v{CurrentAppVersion}).";
                    }
                    else
                    {
                        Status = $"La aplicación está al día (v{CurrentAppVersion}).";
                    }
                }
            }
            catch (Exception ex)
            {
                if (manual)
                {
                    Status = $"Error al buscar actualizaciones: {ex.Message}";
                }
            }
        }

        public async System.Threading.Tasks.Task ApplyUpdateAsync()
        {
            if (_currentUpdateInfo?.VelopackUpdate == null)
            {
                Status = "No se encontró información de descarga para la actualización.";
                return;
            }

            IsUpdating = true;
            Status = "Descargando actualización...";
            UpdateDownloadProgress = 0;

            try
            {
                var progress = new Progress<double>(p => UpdateDownloadProgress = p);
                await UpdateHelper.DownloadAndApplyUpdateAsync(_currentUpdateInfo, progress);
            }
            catch (Exception ex)
            {
                IsUpdating = false;
                Status = $"Error al actualizar: {ex.Message}";
            }
        }

        void NotifySettingsChanged()
        {
            if (!_suppressSettingsChanged)
            {
                SettingsChanged?.Invoke(this, EventArgs.Empty);
            }
        }

        public event PropertyChangedEventHandler? PropertyChanged;
        void OnPropertyChanged([CallerMemberName] string? name = null) =>
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));
    }
}
