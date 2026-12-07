using AchieveRoll.Core.Models;

namespace AchieveRoll.Core.Services
{
    public class RandomGameService
    {
        public SteamGame? SelectGame(IReadOnlyList<SteamGame> games)
        {
            if (games.Count == 0)
            {
                return null;
            }

            int index = Random.Shared.Next(games.Count);

            return games[index];
        }
    }
}
