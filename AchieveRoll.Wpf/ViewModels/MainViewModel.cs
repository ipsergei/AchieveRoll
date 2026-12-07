using System.ComponentModel;
using System.Diagnostics;
using System.Windows.Input;
using AchieveRoll.Core.Models;
using AchieveRoll.Core.Services;
using AchieveRoll.Wpf.Commands;

namespace AchieveRoll.Wpf.ViewModels
{
    public class MainViewModel : INotifyPropertyChanged
    {
        private readonly SteamDiscoveryService _steamDiscoveryService = new();
        private string _status = "Steam не подключён";

        public string Title { get; } = "AchieveRoll";

        public SteamInfo? SteamInfo { get; private set; }

        public string Status
        {
            get { return _status; }
            private set
            {
                if (_status == value)
                {
                    return;
                }

                _status = value;
                PropertyChanged?.Invoke(this,
                    new PropertyChangedEventArgs(nameof(Status)));
            }
        }

        public ICommand FindSteamCommand { get; }

        public event PropertyChangedEventHandler? PropertyChanged;

        public MainViewModel()
        {
            FindSteamCommand = new RelayCommand(FindSteam);
        }

        private void FindSteam()
        {
            try
            {
                SteamInfo = _steamDiscoveryService.FindSteam();

                if (SteamInfo == null)
                {
                    Status = "Запустите Steam и войдите в аккаунт.";
                }
                else
                {
                    Status = "Steam успешно обнаружен!";
                }
            }
            catch (Exception exception)
            {
                SteamInfo = null;
                Status = "Ошибка при обнаружении Steam.";
                Debug.WriteLine(exception.Message);
            }
        }
    }
}
