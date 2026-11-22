using System;
using System.Windows.Input;

namespace ProgramarApagado.Helpers
{
    public class RelayCommand : ICommand
    {
        readonly Action _execute;
        readonly Func<bool>? _canExecute;

        public RelayCommand(Action execute, Func<bool>? canExecute = null)
        {
            _execute = execute ?? throw new ArgumentNullException(nameof(execute));
            _canExecute = canExecute;
        }

        public bool CanExecute(object? parameter) => _canExecute?.Invoke() ?? true;
        public void Execute(object? parameter) => _execute();

        public event EventHandler? CanExecuteChanged
        {
            add { CommandManager.RequerySuggested += value; }
            remove { CommandManager.RequerySuggested -= value; }
        }

        public void RaiseCanExecuteChanged() => CommandManager.InvalidateRequerySuggested();
    }

    public class RelayCommand<T> : ICommand
    {
        readonly Action<T?> _execute;
        readonly Predicate<T?>? _canExecute;

        public RelayCommand(Action<T?> execute, Predicate<T?>? canExecute = null)
        {
            _execute = execute ?? throw new ArgumentNullException(nameof(execute));
            _canExecute = canExecute;
        }

        public bool CanExecute(object? parameter) => _canExecute?.Invoke(ConvertParameter(parameter)) ?? true;

        public void Execute(object? parameter) => _execute(ConvertParameter(parameter));

        public event EventHandler? CanExecuteChanged
        {
            add { CommandManager.RequerySuggested += value; }
            remove { CommandManager.RequerySuggested -= value; }
        }

        public void RaiseCanExecuteChanged() => CommandManager.InvalidateRequerySuggested();

        static T? ConvertParameter(object? parameter)
        {
            if (parameter is T typed)
            {
                return typed;
            }

            if (parameter is null)
            {
                return default;
            }

            try
            {
                return (T)Convert.ChangeType(parameter, typeof(T));
            }
            catch
            {
                return default;
            }
        }
    }
}
