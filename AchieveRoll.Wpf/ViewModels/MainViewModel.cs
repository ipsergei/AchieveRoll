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
        private readonly SteamLibraryService _steamLibraryService = new();

        private string _status = "Steam не подключён";
        private bool _isLoading;

        public string Title { get; } = "AchieveRoll";

        public SteamInfo? SteamInfo { get; private set; }

        public List<SteamGame> Games { get; private set; } = new();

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

        private async void FindSteam()
        {
            if (_isLoading)
            {
                return;
            }

            _isLoading = true;

            try
            {
                Games = new List<SteamGame>();

                SteamInfo? steamInfo = _steamDiscoveryService.FindSteam();
                SteamInfo = steamInfo;

                if (steamInfo == null)
                {
                    Status = "Запустите Steam и войдите в аккаунт.";
                    return;
                }

                Status = "Загрузка библиотеки Steam...";

                Games = await Task.Run(() =>
                    _steamLibraryService.LoadGames(steamInfo.InstallPath));

                Status = $"Steam обнаружен! Найдено игр: {Games.Count}.";
            }
            catch (Exception exception)
            {
                Status = "Ошибка при подключении к Steam или загрузке библиотеки.";
                Debug.WriteLine(exception);
            }
            finally
            {
                _isLoading = false;
            }
        }
    }
}
