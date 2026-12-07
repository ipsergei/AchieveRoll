using AchieveRoll.Core.Models;

namespace AchieveRoll.Core.Services
{
    public class GameFilterService
    {
        public List<SteamGame> FilterGames(
            IEnumerable<SteamGame> games,
            IReadOnlyDictionary<uint, SteamAchievementProgress> achievementProgress)
        {
            List<SteamGame> filteredGames = new();

            foreach (SteamGame game in games)
            {
                if (!achievementProgress.TryGetValue(
                    game.AppId, out SteamAchievementProgress? progress))
                {
                    continue;
                }

                if (progress.Total > 0 &&
                    progress.Unlocked >= 0 &&
                    progress.Unlocked < progress.Total)
                {
                    filteredGames.Add(game);
                }
            }

            return filteredGames;
        }
    }
}
