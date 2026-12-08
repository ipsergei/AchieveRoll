using Microsoft.VisualStudio.TestTools.UnitTesting;
using AchieveRoll.Core.Models;
using AchieveRoll.Core.Services;

namespace AchieveRoll.Tests
{
    [TestClass]
    public class GameFilterServiceTests
    {
        [TestMethod]
        [DataRow(0, 50, true)]
        [DataRow(25, 50, true)]
        [DataRow(50, 50, false)]
        [DataRow(0, 0, false)]
        [DataRow(-1, 50, false)]
        [DataRow(51, 50, false)]
        public void FilterGameByProgress(
            int unlocked, int total, bool expected)
        {
            List<SteamGame> games = new()
            {
                new SteamGame(1, "Test Game")
            };

            Dictionary<uint, SteamAchievementProgress> progress = new()
            {
                { 1, new SteamAchievementProgress(1, unlocked, total) }
            };

            GameFilterService service = new();

            List<SteamGame> result = service.FilterGames(games, progress);

            Assert.AreEqual(expected ? 1 : 0, result.Count);
        }

        [TestMethod]
        public void GameWithoutProgressIsExcluded()
        {
            List<SteamGame> games = new()
            {
                new SteamGame(1, "Test Game")
            };

            Dictionary<uint, SteamAchievementProgress> progress = new();

            GameFilterService service = new();

            List<SteamGame> result = service.FilterGames(games, progress);

            Assert.AreEqual(0, result.Count);
        }

        [TestMethod]
        public void CompletedGameIsExcludedAfterUpdate()
        {
            List<SteamGame> games = new()
        {
            new SteamGame(1, "First Game"),
            new SteamGame(2, "Second Game")
        };

                Dictionary<uint, SteamAchievementProgress> progress = new()
        {
            { 1, new SteamAchievementProgress(1, 9, 10) },
            { 2, new SteamAchievementProgress(2, 0, 20) }
        };

            GameFilterService service = new();

            Assert.AreEqual(2, service.FilterGames(games, progress).Count);

            progress[1] = new SteamAchievementProgress(1, 10, 10);

            List<SteamGame> result = service.FilterGames(games, progress);

            Assert.AreEqual(1, result.Count);
            Assert.AreEqual(2u, result[0].AppId);
        }
    }
}
