using AchieveRoll.Core.Models;

namespace AchieveRoll.Wpf.ViewModels
{
    public class GameListItemViewModel
    {
        public SteamGame Game { get; }
        public string Name => Game.Name;

        public int Unlocked { get; }
        public int Total { get; }
        public int Remaining => Total - Unlocked;

        public string ProgressText => $"{Unlocked}/{Total}";

        public double ProgressPercentage =>
            Total > 0 ? (double)Unlocked / Total * 100 : 0;

        public GameListItemViewModel(
            SteamGame game,
            SteamAchievementProgress progress)
        {
            Game = game;
            Unlocked = progress.Unlocked;
            Total = progress.Total;
        }
    }
}
