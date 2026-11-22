using System;
using System.ComponentModel;
using System.Runtime.CompilerServices;
using System.Windows.Threading;
using ProgramarApagado.Helpers;

namespace ProgramarApagado.ViewModels
{
    public class MainViewModel : INotifyPropertyChanged
    {
        DispatcherTimer? _timer;
        int _totalSeconds;
        int _initialTotalSeconds;
        int _remainingSeconds;
        bool _warningRaised;

        int _totalMinutes = 5;
        public int TotalMinutes { get => _totalMinutes; set { _totalMinutes = value; OnPropertyChanged(); } }

        int _selectedHours = 0;
        public int SelectedHours
        {
            get => _selectedHours;
            set { _selectedHours = value; UpdateRemainingFromSelection(); OnPropertyChanged(); }
        }

        int _selectedMinutes = 5;
        public int SelectedMinutes
        {
            get => _selectedMinutes;
            set { _selectedMinutes = value; UpdateRemainingFromSelection(); OnPropertyChanged(); }
        }

        int _selectedSeconds = 0;
        public int SelectedSeconds
        {
            get => _selectedSeconds;
            set { _selectedSeconds = value; UpdateRemainingFromSelection(); OnPropertyChanged(); }
        }

        void UpdateRemainingFromSelection()
        {
            var secs = SelectedHours * 3600 + SelectedMinutes * 60 + SelectedSeconds;
            UpdateRemaining(secs);
        }

        string _status = "Inactivo";
        public string Status { get => _status; set { _status = value; OnPropertyChanged(); } }

        string _remaining = "00:00:00";
        public string RemainingTime { get => _remaining; set { _remaining = value; OnPropertyChanged(); } }

        public int RemainingSeconds
        {
            get => _remainingSeconds;
            private set
            {
                _remainingSeconds = value;
                OnPropertyChanged();
            }
        }

        double _progress = 0;
        public double Progress { get => _progress; set { _progress = value; OnPropertyChanged(); } }

        bool _isRunning = false;
        public bool IsRunning
        {
            get => _isRunning;
            set
            {
                _isRunning = value;
                OnPropertyChanged();
                StartCommand?.RaiseCanExecuteChanged();
                CancelCommand?.RaiseCanExecuteChanged();
            }
        }

        public RelayCommand StartCommand { get; }
        public RelayCommand CancelCommand { get; }

        public MainViewModel()
        {
            StartCommand = new RelayCommand(StartSchedule, () => !IsRunning);
            CancelCommand = new RelayCommand(CancelSchedule, () => IsRunning);
            _timer = new DispatcherTimer();
            _timer.Interval = TimeSpan.FromSeconds(1);
            _timer.Tick += Timer_Tick;
        }

        // Helpers for ComboBox items
        public int[] HoursList { get; } = CreateRange(0, 23);
        public int[] MinutesList { get; } = CreateRange(0, 59);
        public int[] SecondsList { get; } = CreateRange(0, 59);

        static int[] CreateRange(int from, int to)
        {
            var len = to - from + 1;
            var arr = new int[len];
            for (int i = 0; i < len; i++) arr[i] = from + i;
            return arr;
        }

        private void Timer_Tick(object? sender, EventArgs e)
        {
            if (_totalSeconds > 0)
            {
                _totalSeconds--;
                UpdateRemaining(_totalSeconds);

                if (!_warningRaised && _totalSeconds == 60)
                {
                    _warningRaised = true;
                    Status = "Falta 1 minuto para el apagado.";
                }

                if (_initialTotalSeconds > 0)
                {
                    Progress = 100.0 * (_initialTotalSeconds - _totalSeconds) / _initialTotalSeconds;
                }
            }
            else
            {
                _timer?.Stop();
                Progress = 100;
                UpdateRemaining(0);
                Status = "Apagado en curso...";
                IsRunning = false;
                _warningRaised = false;

                // Al llegar a cero, ejecutamos el apagado internamente (sin UI de Windows).
                Helpers.ShutdownHelper.Shutdown();
            }
        }

        void StartSchedule()
        {
            var selSeconds = SelectedHours * 3600 + SelectedMinutes * 60 + SelectedSeconds;
            if (selSeconds > 0)
            {
                _totalSeconds = selSeconds;
            }
            else if (TotalMinutes > 0)
            {
                _totalSeconds = TotalMinutes * 60;
            }

            if (_totalSeconds <= 0)
            {
                Status = "Introduce un tiempo mayor que 0.";
                return;
            }

            _initialTotalSeconds = _totalSeconds;
            _warningRaised = false;
            Progress = 0;
            IsRunning = true;
            UpdateRemaining(_totalSeconds);
            Status = $"Cuenta atrás iniciada: {RemainingTime}.";

            _timer?.Start();
        }

        public void SetTotalMinutes(int minutes)
        {
            TotalMinutes = minutes;
            SelectedHours = minutes / 60;
            SelectedMinutes = minutes % 60;
            SelectedSeconds = 0;
            UpdateRemaining(TotalMinutes * 60);
            Status = $"Seleccionado {TotalMinutes} minutos.";
        }

        void CancelSchedule()
        {
            try
            {
                _timer?.Stop();

                Status = "Apagado cancelado.";
                UpdateRemaining(0);
                _totalSeconds = 0;
                _initialTotalSeconds = 0;
                Progress = 0;
                IsRunning = false;
                _warningRaised = false;
            }
            catch (Exception ex)
            {
                Status = "Error al cancelar: " + ex.Message;
            }
        }

        void UpdateRemaining(int seconds)
        {
            RemainingSeconds = seconds;
            RemainingTime = TimeSpan.FromSeconds(Math.Max(0, seconds)).ToString(@"hh\:mm\:ss");
        }

        public event PropertyChangedEventHandler? PropertyChanged;
        void OnPropertyChanged([CallerMemberName] string? name = null) => PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));
    }
}
