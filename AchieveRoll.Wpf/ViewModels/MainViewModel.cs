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
        private readonly SteamAchievementService _steamAchievementService = new();
        private readonly GameFilterService _gameFilterService = new();
        private readonly RandomGameService _randomGameService = new();

        private string _status = "Steam не подключён";
        private bool _isLoading;
        private bool _isSteamConnected;

        public string Title { get; } = "AchieveRoll";

        public SteamInfo? SteamInfo { get; private set; }
        public SteamGame? SelectedGame { get; private set; }

        public List<SteamGame> Games { get; private set; } = new();
        public List<SteamGame> EligibleGames { get; private set; } = new();
        public Dictionary<uint, SteamAchievementProgress> AchievementProgress { get; private set; } = new();

        public bool IsSteamConnected
        {
            get { return _isSteamConnected; }
            private set
            {
                if (_isSteamConnected == value)
                {
                    return;
                }

                _isSteamConnected = value;

                PropertyChanged?.Invoke(this,
                    new PropertyChangedEventArgs(nameof(IsSteamConnected)));
            }
        }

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
        public ICommand SelectGameCommand { get; }

        public event PropertyChangedEventHandler? PropertyChanged;

        public MainViewModel()
        {
            FindSteamCommand = new RelayCommand(FindSteam);
            SelectGameCommand = new RelayCommand(SelectRandomGame);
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
                IsSteamConnected = false;
                SelectedGame = null;
                EligibleGames = new List<SteamGame>();
                Games = new List<SteamGame>();
                AchievementProgress = new Dictionary<uint, SteamAchievementProgress>();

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

                Status = "Загрузка прогресса достижений...";

                AchievementProgress = await Task.Run(() =>
                    _steamAchievementService.LoadProgress(steamInfo));

                int gamesWithProgress = Games.Count(game =>
                    AchievementProgress.ContainsKey(game.AppId));

                EligibleGames = _gameFilterService.FilterGames(
                    Games, AchievementProgress);

                Status = $"Найдено игр: {Games.Count}.\n" +
                         $"Получен прогресс: {gamesWithProgress}.\n" +
                         $"Подходящих игр: {EligibleGames.Count}.";

                IsSteamConnected = true;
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

        private void SelectRandomGame()
        {
            if (_isLoading)
            {
                return;
            }

            if (SteamInfo == null)
            {
                Status = "Сначала подключите Steam.";
                return;
            }

            SelectedGame = _randomGameService.SelectGame(EligibleGames);

            if (SelectedGame == null)
            {
                Status = "Нет подходящих игр.";
                return;
            }

            Status = $"Подходящих игр: {EligibleGames.Count}.\n" +
                     $"Выбрана игра: {SelectedGame.Name}";
        }
    }
}
