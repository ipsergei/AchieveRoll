using System.Windows.Input;

namespace AchieveRoll.Wpf.Commands
{
    public class ParameterizedRelayCommand<T> : ICommand
    {
        private readonly Action<T> _execute;

        public ParameterizedRelayCommand(Action<T> execute)
        {
            _execute = execute;
        }

        public event EventHandler? CanExecuteChanged
        {
            add { CommandManager.RequerySuggested += value; }
            remove { CommandManager.RequerySuggested -= value; }
        }

        public bool CanExecute(object? parameter)
        {
            return parameter is T;
        }

        public void Execute(object? parameter)
        {
            if (parameter is T value)
            {
                _execute(value);
            }
        }
    }
}
