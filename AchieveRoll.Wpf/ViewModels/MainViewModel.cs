using System.ComponentModel;
using System.Diagnostics;
using System.Windows.Input;
using AchieveRoll.Core.Models;
using AchieveRoll.Core.Services;
using AchieveRoll.Wpf.Commands;
using System.Collections.ObjectModel;
using System.IO;

namespace AchieveRoll.Wpf.ViewModels
{
    public class MainViewModel : INotifyPropertyChanged
    {
        private readonly SteamDiscoveryService _steamDiscoveryService = new();
        private readonly SteamLibraryService _steamLibraryService = new();
        private readonly SteamAchievementService _steamAchievementService = new();
        private readonly GameFilterService _gameFilterService = new();
        private readonly RandomGameService _randomGameService = new();
        private readonly GameHistoryService _gameHistoryService = new(Path.Combine(AppContext.BaseDirectory, "data"));

        private string _status = "Steam не подключён";
        private string _historyStatus = "";
        private bool _isLoading;
        private bool _isSteamConnected;
        private SteamGame? _selectedGame;
        private int _selectedTabIndex;

        public string Title { get; } = "AchieveRoll";

        public SteamInfo? SteamInfo { get; private set; }
        public SteamGame? SelectedGame
        {
            get { return _selectedGame; }
            private set
            {
                if (_selectedGame == value)
                {
                    return;
                }

                _selectedGame = value;

                PropertyChanged?.Invoke(this,
                    new PropertyChangedEventArgs(nameof(SelectedGame)));

                PropertyChanged?.Invoke(this,
                    new PropertyChangedEventArgs(nameof(SelectedGameItem)));
            }
        }

        public List<SteamGame> Games { get; private set; } = new();
        public List<SteamGame> EligibleGames { get; private set; } = new();
        public Dictionary<uint, SteamAchievementProgress> AchievementProgress { get; private set; } = new();

        public ObservableCollection<GameListItemViewModel> GameListItems { get; } = new();
        public ObservableCollection<GameHistoryEntry> HistoryItems { get; } = new();

        public string HistoryStatus
        {
            get { return _historyStatus; }
            private set
            {
                if (_historyStatus == value)
                {
                    return;
                }

                _historyStatus = value;

                PropertyChanged?.Invoke(this,
                    new PropertyChangedEventArgs(nameof(HistoryStatus)));
            }
        }

        public GameListItemViewModel? SelectedGameItem =>
            GameListItems.FirstOrDefault(item => item.Game == SelectedGame);

        public int SelectedTabIndex
        {
            get { return _selectedTabIndex; }
            set
            {
                if (_selectedTabIndex == value)
                {
                    return;
                }

                _selectedTabIndex = value;
                SelectedGame = null;

                PropertyChanged?.Invoke(this,
                    new PropertyChangedEventArgs(nameof(SelectedTabIndex)));
            }
        }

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
                HistoryItems.Clear();
                HistoryStatus = "";
                GameListItems.Clear();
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

                foreach (SteamGame game in EligibleGames)
                {
                    if (AchievementProgress.TryGetValue(
                        game.AppId, out SteamAchievementProgress? progress) &&
                        progress != null)
                    {
                        GameListItems.Add(new GameListItemViewModel(game, progress));
                    }
                }

                Status = $"Найдено игр: {Games.Count}.\n" +
                         $"Получен прогресс: {gamesWithProgress}.\n" +
                         $"Подходящих игр: {EligibleGames.Count}.";

                try
                {
                    List<GameHistoryEntry> history = await Task.Run(() =>
                        _gameHistoryService.LoadHistory(steamInfo.SteamId));

                    UpdateHistory(history);
                }
                catch (Exception exception)
                {
                    HistoryStatus = "Не удалось загрузить историю.";
                    Debug.WriteLine(exception);
                }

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

            try
            {
                List<GameHistoryEntry> history =
                    _gameHistoryService.AddGame(SteamInfo.SteamId, SelectedGame);

                UpdateHistory(history);

                HistoryStatus = "";
            }
            catch (Exception exception)
            {
                HistoryStatus = "Не удалось сохранить историю.";
                Debug.WriteLine(exception);
            }
        }

        private void UpdateHistory(IEnumerable<GameHistoryEntry> history)
        {
            HistoryItems.Clear();

            foreach (GameHistoryEntry entry in history)
            {
                HistoryItems.Add(entry);
            }
        }
    }
}
