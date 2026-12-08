using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Diagnostics;
using System.IO;
using System.Windows;
using System.Windows.Data;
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
        private readonly GameHistoryService _gameHistoryService =
            new(Path.Combine(AppContext.BaseDirectory, "data"));
        private readonly SteamAchievementDetailsService _achievementDetailsService = new();
        private readonly SteamAchievementCatalogService _achievementCatalogService = new();
        private readonly SteamAchievementBinaryService _achievementBinaryService = new();
        private readonly GameExclusionService _gameExclusionService =
            new(Path.Combine(AppContext.BaseDirectory, "data"));

        private string _status = "Steam не подключён";
        private string _historyStatus = "";
        private bool _isLoading;
        private bool _isSteamConnected;
        private bool _isRolling;
        private string _rollPreviewName = "";
        private int _rollVersion;
        private SteamGame? _selectedGame;
        private int _selectedTabIndex;
        private GameHistoryEntry? _achievementPageGame;
        private string _achievementSummary = "";
        private string _achievementStatus = "";
        private int _achievementLoadVersion;
        private HashSet<uint> _excludedGameIds = new();
        private bool _showExcludedGames;
        private string _gameSearchText = "";
        private int _gameSortIndex;
        private string _exclusionStatus = "";
        private int _achievementFilterIndex;
        private string _historySearchText = "";

        public string Title { get; } = "AchieveRoll";

        public SteamInfo? SteamInfo { get; private set; }

        public bool IsRolling
        {
            get { return _isRolling; }
            private set
            {
                _isRolling = value;

                PropertyChanged?.Invoke(
                    this,
                    new PropertyChangedEventArgs(nameof(IsRolling)));
            }
        }

        public string RollPreviewName
        {
            get { return _rollPreviewName; }
            private set
            {
                _rollPreviewName = value;

                PropertyChanged?.Invoke(
                    this,
                    new PropertyChangedEventArgs(nameof(RollPreviewName)));
            }
        }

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

                PropertyChanged?.Invoke(
                    this,
                    new PropertyChangedEventArgs(nameof(SelectedGame)));

                PropertyChanged?.Invoke(
                    this,
                    new PropertyChangedEventArgs(nameof(SelectedGameItem)));
            }
        }

        public List<SteamGame> Games { get; private set; } = new();
        public List<SteamGame> EligibleGames { get; private set; } = new();
        public Dictionary<uint, SteamAchievementProgress> AchievementProgress { get; private set; } = new();

        public ObservableCollection<GameListItemViewModel> GameListItems { get; } = new();
        public ICollectionView GameListView { get; }

        public int EligibleGameCount => EligibleGames.Count;

        public int ExcludedGameCount => GameListItems.Count - EligibleGames.Count;

        public bool ShowExcludedGames
        {
            get { return _showExcludedGames; }
            set
            {
                _showExcludedGames = value;

                GameListView.Refresh();

                PropertyChanged?.Invoke(
                    this,
                    new PropertyChangedEventArgs(nameof(ShowExcludedGames)));
            }
        }

        public string GameSearchText
        {
            get { return _gameSearchText; }
            set
            {
                _gameSearchText = value;

                GameListView.Refresh();

                PropertyChanged?.Invoke(
                    this,
                    new PropertyChangedEventArgs(nameof(GameSearchText)));
            }
        }

        public int GameSortIndex
        {
            get { return _gameSortIndex; }
            set
            {
                if (_gameSortIndex == value)
                {
                    return;
                }

                _gameSortIndex = value;

                ApplyGameSorting();

                PropertyChanged?.Invoke(
                    this,
                    new PropertyChangedEventArgs(nameof(GameSortIndex)));
            }
        }

        public ObservableCollection<GameHistoryEntry> HistoryItems { get; } = new();
        public ICollectionView HistoryListView { get; }

        public string HistorySearchText
        {
            get { return _historySearchText; }
            set
            {
                if (_historySearchText == value)
                {
                    return;
                }

                _historySearchText = value;

                HistoryListView.Refresh();

                PropertyChanged?.Invoke(
                    this,
                    new PropertyChangedEventArgs(nameof(HistorySearchText)));
            }
        }

        public ObservableCollection<SteamAchievement> AchievementItems { get; } = new();
        public ICollectionView AchievementListView { get; }

        public int AchievementFilterIndex
        {
            get { return _achievementFilterIndex; }
            set
            {
                if (_achievementFilterIndex == value)
                {
                    return;
                }

                _achievementFilterIndex = value;

                AchievementListView.Refresh();

                PropertyChanged?.Invoke(
                    this,
                    new PropertyChangedEventArgs(nameof(AchievementFilterIndex)));
            }
        }

        public GameHistoryEntry? AchievementPageGame
        {
            get { return _achievementPageGame; }
            private set
            {
                _achievementPageGame = value;

                PropertyChanged?.Invoke(
                    this,
                    new PropertyChangedEventArgs(nameof(AchievementPageGame)));

                PropertyChanged?.Invoke(
                    this,
                    new PropertyChangedEventArgs(nameof(IsAchievementPageOpen)));
            }
        }

        public bool IsAchievementPageOpen => AchievementPageGame != null;

        public string AchievementSummary
        {
            get { return _achievementSummary; }
            private set
            {
                _achievementSummary = value;

                PropertyChanged?.Invoke(
                    this,
                    new PropertyChangedEventArgs(nameof(AchievementSummary)));
            }
        }

        public string AchievementStatus
        {
            get { return _achievementStatus; }
            private set
            {
                _achievementStatus = value;

                PropertyChanged?.Invoke(
                    this,
                    new PropertyChangedEventArgs(nameof(AchievementStatus)));
            }
        }

        public string ExclusionStatus
        {
            get { return _exclusionStatus; }
            private set
            {
                _exclusionStatus = value;

                PropertyChanged?.Invoke(
                    this,
                    new PropertyChangedEventArgs(nameof(ExclusionStatus)));
            }
        }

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

                PropertyChanged?.Invoke(
                    this,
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
                _rollVersion++;
                SelectedGame = null;
                CloseAchievementPage();

                PropertyChanged?.Invoke(
                    this,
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

                PropertyChanged?.Invoke(
                    this,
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

                PropertyChanged?.Invoke(
                    this,
                    new PropertyChangedEventArgs(nameof(Status)));
            }
        }

        public ICommand FindSteamCommand { get; }
        public ICommand SelectGameCommand { get; }
        public ICommand OpenAchievementsCommand { get; }
        public ICommand BackToHistoryCommand { get; }
        public ICommand RefreshAchievementsCommand { get; }
        public ICommand OpenGuidesCommand { get; }
        public ICommand OpenSteamGameCommand { get; }
        public ICommand ToggleGameExclusionCommand { get; }
        public ICommand RemoveHistoryGameCommand { get; }
        public ICommand ClearHistoryCommand { get; }
        public ICommand ResetSelectedGameCommand { get; }

        public event PropertyChangedEventHandler? PropertyChanged;

        public MainViewModel()
        {
            FindSteamCommand = new RelayCommand(FindSteam);
            SelectGameCommand = new RelayCommand(SelectRandomGame);
            OpenAchievementsCommand =
                new ParameterizedRelayCommand<GameHistoryEntry>(OpenAchievements);
            BackToHistoryCommand = new RelayCommand(CloseAchievementPage);
            RefreshAchievementsCommand = new RelayCommand(RefreshAchievements);
            OpenGuidesCommand = new RelayCommand(OpenGuides);
            OpenSteamGameCommand = new RelayCommand(OpenSteamGame);

            GameListView = CollectionViewSource.GetDefaultView(GameListItems);
            GameListView.Filter = FilterGameList;

            AchievementListView = CollectionViewSource.GetDefaultView(AchievementItems);
            AchievementListView.Filter = FilterAchievementList;
            ApplyGameSorting();

            ToggleGameExclusionCommand =
                new ParameterizedRelayCommand<GameListItemViewModel>(ToggleGameExclusion);
            RemoveHistoryGameCommand =
                new ParameterizedRelayCommand<GameHistoryEntry>(RemoveHistoryGame);
            ClearHistoryCommand = new RelayCommand(ClearHistory);

            HistoryListView = CollectionViewSource.GetDefaultView(HistoryItems);
            HistoryListView.Filter = FilterHistoryList;

            ResetSelectedGameCommand = new RelayCommand(ResetSelectedGame);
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
                ExclusionStatus = "";
                GameListItems.Clear();
                _excludedGameIds.Clear();
                UpdateRandomPool();
                IsSteamConnected = false;
                SelectedGame = null;
                EligibleGames = new List<SteamGame>();
                Games = new List<SteamGame>();
                AchievementProgress = new Dictionary<uint, SteamAchievementProgress>();

                SteamInfo? steamInfo = _steamDiscoveryService.FindSteam();
                SteamInfo = steamInfo;

                PropertyChanged?.Invoke(
                    this,
                    new PropertyChangedEventArgs(nameof(SteamInfo)));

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

                int gamesWithProgress = Games.Count(
                    game => AchievementProgress.ContainsKey(game.AppId));

                _excludedGameIds = await Task.Run(() =>
                    _gameExclusionService.LoadExcludedGames(steamInfo.SteamId));

                UpdateEligibleGames();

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

        private async void SelectRandomGame()
        {
            if (_isLoading || IsRolling)
            {
                return;
            }

            if (SteamInfo == null)
            {
                Status = "Сначала подключите Steam.";
                return;
            }

            if (EligibleGames.Count == 0)
            {
                Status = "Нет подходящих игр.";
                return;
            }

            IsRolling = true;

            int rollVersion = _rollVersion;

            try
            {
                for (int i = 0; i < 14; i++)
                {
                    SteamGame? previewGame =
                        _randomGameService.SelectGame(EligibleGames);

                    RollPreviewName = previewGame?.Name ?? "";

                    await Task.Delay(50 + i * 15);

                    if (rollVersion != _rollVersion)
                    {
                        return;
                    }
                }
            }
            finally
            {
                IsRolling = false;
                RollPreviewName = "";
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

        private async void OpenAchievements(GameHistoryEntry game)
        {
            SteamInfo? steamInfo = SteamInfo;

            if (steamInfo == null || !IsSteamConnected)
            {
                return;
            }

            int loadVersion = ++_achievementLoadVersion;

            AchievementPageGame = game;
            AchievementItems.Clear();

            AchievementStatus = "Загрузка достижений...";
            AchievementSummary = "Прогресс неизвестен";

            AchievementProgress.TryGetValue(
                game.AppId, out SteamAchievementProgress? progress);

            try
            {
                Dictionary<uint, SteamAchievementProgress> currentProgress =
                    await Task.Run(() =>
                        _steamAchievementService.LoadProgress(steamInfo));

                if (loadVersion != _achievementLoadVersion)
                {
                    return;
                }

                AchievementProgress = currentProgress;

                UpdateEligibleGames();

                AchievementProgress.TryGetValue(game.AppId, out progress);
            }
            catch (Exception exception)
            {
                Debug.WriteLine(exception);
            }

            if (loadVersion != _achievementLoadVersion)
            {
                return;
            }

            SteamAchievementProgress? libraryProgress = progress;

            try
            {
                SteamAchievementProgress? gameProgress = await Task.Run(() =>
                    _steamAchievementService.LoadGameProgress(steamInfo, game.AppId));

                if (gameProgress != null)
                {
                    progress = gameProgress;
                }
            }
            catch (Exception exception)
            {
                Debug.WriteLine(exception);
            }

            if (loadVersion != _achievementLoadVersion)
            {
                return;
            }

            if (progress != null)
            {
                AchievementSummary = $"Получено: {progress.Unlocked}/{progress.Total}";

                if (libraryProgress != null &&
                    (libraryProgress.Total != progress.Total ||
                     libraryProgress.Unlocked != progress.Unlocked))
                {
                    AchievementSummary +=
                        $"\nПрогресс в библиотеке Steam: " +
                        $"{libraryProgress.Unlocked}/{libraryProgress.Total}";
                }
            }

            try
            {
                List<SteamAchievement>? achievements =
                    await LoadAchievementListAsync(steamInfo, game.AppId, progress);

                if (loadVersion != _achievementLoadVersion)
                {
                    return;
                }

                if (achievements == null || achievements.Count == 0)
                {
                    AchievementStatus =
                        "Подробные данные отсутствуют в кеше. " +
                        "Откройте список достижений игры в Steam и повторите загрузку.";

                    return;
                }

                if (achievements.Any(achievement => achievement.IsUnlocked == null))
                {
                    try
                    {
                        Dictionary<string, bool> binaryStatuses =
                            await Task.Run(() =>
                                _achievementBinaryService.LoadStatuses(
                                    steamInfo, game.AppId));

                        achievements = _achievementCatalogService.ApplyBinaryStatuses(
                            achievements, binaryStatuses, progress);
                    }
                    catch (Exception exception)
                    {
                        Debug.WriteLine(exception);
                    }
                }

                if (loadVersion != _achievementLoadVersion)
                {
                    return;
                }

                foreach (SteamAchievement achievement in achievements)
                {
                    AchievementItems.Add(achievement);
                }

                int unknown = achievements.Count(
                    achievement => achievement.IsUnlocked == null);

                AchievementStatus =
                    $"Загружено достижений: {achievements.Count}. " +
                    $"Неизвестных статусов: {unknown}.";

                if (unknown > 0)
                {
                    AchievementStatus +=
                        "\nОткройте список достижений игры в Steam " +
                        "и нажмите «Обновить».";
                }

                if (progress != null && achievements.Count != progress.Total)
                {
                    AchievementStatus +=
                        " Количество достижений в каталоге и кэше Steam различается.";
                }
            }
            catch (Exception exception)
            {
                if (loadVersion == _achievementLoadVersion)
                {
                    AchievementStatus = "Не удалось загрузить достижения.";
                }

                Debug.WriteLine(exception);
            }
        }

        private void CloseAchievementPage()
        {
            _achievementLoadVersion++;

            AchievementPageGame = null;
            AchievementItems.Clear();
            AchievementFilterIndex = 0;
            AchievementSummary = "";
            AchievementStatus = "";
        }

        private void RefreshAchievements()
        {
            if (AchievementPageGame != null)
            {
                OpenAchievements(AchievementPageGame);
            }
        }

        private void OpenSteamGame()
        {
            if (AchievementPageGame == null)
            {
                return;
            }

            try
            {
                Process.Start(new ProcessStartInfo
                {
                    FileName = $"steam://nav/games/details/{AchievementPageGame.AppId}",
                    UseShellExecute = true
                });
            }
            catch (Exception exception)
            {
                AchievementStatus = "Не удалось открыть игру в Steam.";
                Debug.WriteLine(exception);
            }
        }

        private void OpenGuides()
        {
            if (AchievementPageGame == null)
            {
                return;
            }

            try
            {
                Process.Start(new ProcessStartInfo
                {
                    FileName = $"https://steamcommunity.com/app/{AchievementPageGame.AppId}/guides/",
                    UseShellExecute = true
                });
            }
            catch (Exception exception)
            {
                AchievementStatus = "Не удалось открыть руководства Steam.";
                Debug.WriteLine(exception);
            }
        }

        private async Task<List<SteamAchievement>?> LoadAchievementListAsync(
            SteamInfo steamInfo,
            uint appId,
            SteamAchievementProgress? progress)
        {
            List<SteamAchievement>? localAchievements = null;

            try
            {
                localAchievements = await Task.Run(() =>
                    _achievementDetailsService.LoadAchievements(steamInfo, appId));
            }
            catch (Exception exception)
            {
                Debug.WriteLine(exception);
            }

            try
            {
                List<SteamAchievement> catalog =
                    await _achievementCatalogService.LoadAchievementsAsync(appId);

                if (catalog.Count == 0)
                {
                    return localAchievements;
                }

                if (localAchievements != null &&
                    localAchievements.Count > 0 &&
                    (progress == null || localAchievements.Count == progress.Total))
                {
                    return _achievementCatalogService.ApplyIcons(
                        localAchievements, catalog);
                }

                Dictionary<string, bool?> statuses = new();

                try
                {
                    statuses = await Task.Run(() =>
                        _achievementDetailsService.LoadCachedStatuses(steamInfo, appId));
                }
                catch (Exception exception)
                {
                    Debug.WriteLine(exception);
                }

                return _achievementCatalogService.ApplyProgress(
                    catalog, statuses, progress);
            }
            catch (Exception exception)
            {
                Debug.WriteLine(exception);

                if (localAchievements != null && localAchievements.Count > 0)
                {
                    return localAchievements;
                }

                throw;
            }
        }

        private void UpdateEligibleGames()
        {
            SelectedGame = null;

            List<SteamGame> suitableGames =
                _gameFilterService.FilterGames(Games, AchievementProgress);

            GameListItems.Clear();

            foreach (SteamGame game in suitableGames)
            {
                if (AchievementProgress.TryGetValue(
                    game.AppId, out SteamAchievementProgress? progress) &&
                    progress != null)
                {
                    GameListItems.Add(new GameListItemViewModel(game, progress));
                }
            }

            UpdateRandomPool();
        }

        private bool FilterGameList(object item)
        {
            if (item is not GameListItemViewModel game)
            {
                return false;
            }

            bool isExcluded = _excludedGameIds.Contains(game.Game.AppId);

            if (isExcluded != ShowExcludedGames)
            {
                return false;
            }

            return game.Name.Contains(
                GameSearchText.Trim(),
                StringComparison.OrdinalIgnoreCase);
        }

        private void UpdateRandomPool()
        {
            EligibleGames = GameListItems
                .Where(item => !_excludedGameIds.Contains(item.Game.AppId))
                .Select(item => item.Game)
                .ToList();

            GameListView.Refresh();

            PropertyChanged?.Invoke(
                this,
                new PropertyChangedEventArgs(nameof(EligibleGameCount)));

            PropertyChanged?.Invoke(
                this,
                new PropertyChangedEventArgs(nameof(ExcludedGameCount)));
        }

        private void ToggleGameExclusion(GameListItemViewModel item)
        {
            if (SteamInfo == null || !IsSteamConnected ||
                _isLoading || IsRolling)
            {
                return;
            }

            ExclusionStatus = "";

            try
            {
                bool isExcluded =
                    !_excludedGameIds.Contains(item.Game.AppId);

                _excludedGameIds = _gameExclusionService.SetExcluded(
                    SteamInfo.SteamId, item.Game.AppId, isExcluded);

                if (isExcluded && SelectedGame?.AppId == item.Game.AppId)
                {
                    SelectedGame = null;
                }

                UpdateRandomPool();
            }
            catch (Exception exception)
            {
                ExclusionStatus = "Не удалось изменить список исключённых игр.";
                Debug.WriteLine(exception);
            }
        }

        private void ApplyGameSorting()
        {
            using (GameListView.DeferRefresh())
            {
                GameListView.SortDescriptions.Clear();

                switch (GameSortIndex)
                {
                    case 0:
                        GameListView.SortDescriptions.Add(
                            new SortDescription("Name", ListSortDirection.Ascending));
                        break;

                    case 1:
                        GameListView.SortDescriptions.Add(
                            new SortDescription("Name", ListSortDirection.Descending));
                        break;

                    case 2:
                        GameListView.SortDescriptions.Add(
                            new SortDescription("ProgressPercentage", ListSortDirection.Descending));
                        break;

                    case 3:
                        GameListView.SortDescriptions.Add(
                            new SortDescription("ProgressPercentage", ListSortDirection.Ascending));
                        break;

                    case 4:
                        GameListView.SortDescriptions.Add(
                            new SortDescription("Remaining", ListSortDirection.Ascending));
                        break;

                    case 5:
                        GameListView.SortDescriptions.Add(
                            new SortDescription("Remaining", ListSortDirection.Descending));
                        break;
                }
            }
        }

        private bool FilterAchievementList(object item)
        {
            if (item is not SteamAchievement achievement)
            {
                return false;
            }

            switch (AchievementFilterIndex)
            {
                case 1:
                    return achievement.IsUnlocked == true;

                case 2:
                    return achievement.IsUnlocked == false;

                case 3:
                    return achievement.IsUnlocked == null;

                default:
                    return true;
            }
        }

        private void RemoveHistoryGame(GameHistoryEntry game)
        {
            if (SteamInfo == null || !IsSteamConnected)
            {
                return;
            }

            try
            {
                List<GameHistoryEntry> history =
                    _gameHistoryService.RemoveGame(
                        SteamInfo.SteamId, game.AppId);

                UpdateHistory(history);

                HistoryStatus = "";
            }
            catch (Exception exception)
            {
                HistoryStatus = "Не удалось удалить игру из истории.";
                Debug.WriteLine(exception);
            }
        }

        private void ClearHistory()
        {
            if (SteamInfo == null || !IsSteamConnected ||
                HistoryItems.Count == 0)
            {
                return;
            }

            ClearHistoryWindow dialog = new()
            {
                Owner = Application.Current.MainWindow
            };

            if (dialog.ShowDialog() != true)
            {
                return;
            }

            try
            {
                List<GameHistoryEntry> history =
                    _gameHistoryService.ClearHistory(SteamInfo.SteamId);

                UpdateHistory(history);

                HistoryStatus = "";
            }
            catch (Exception exception)
            {
                HistoryStatus = "Не удалось очистить историю.";
                Debug.WriteLine(exception);
            }
        }

        private bool FilterHistoryList(object item)
        {
            if (item is not GameHistoryEntry game)
            {
                return false;
            }

            return game.GameName.Contains(
                HistorySearchText.Trim(),
                StringComparison.OrdinalIgnoreCase);
        }

        private void ResetSelectedGame()
        {
            if (!IsRolling)
            {
                SelectedGame = null;
            }
        }
    }
}
