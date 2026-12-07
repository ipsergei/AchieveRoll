using Microsoft.VisualStudio.TestTools.UnitTesting;
using AchieveRoll.Core.Models;
using AchieveRoll.Core.Services;

namespace AchieveRoll.Tests
{
    [TestClass]
    public class RandomGameServiceTests
    {
        [TestMethod]
        public void EmptyListReturnsNull()
        {
            List<SteamGame> games = new();

            RandomGameService service = new();

            Assert.IsNull(service.SelectGame(games));
        }

        [TestMethod]
        public void SingleGameIsSelected()
        {
            SteamGame game = new(1, "Test Game");

            List<SteamGame> games = new()
            {
                game
            };

            RandomGameService service = new();

            Assert.AreSame(game, service.SelectGame(games));
        }

        [TestMethod]
        public void SelectedGameExistsInList()
        {
            List<SteamGame> games = new()
            {
                new SteamGame(1, "First Game"),
                new SteamGame(2, "Second Game"),
                new SteamGame(3, "Third Game")
            };

            RandomGameService service = new();

            for (int i = 0; i < 50; i++)
            {
                SteamGame? selectedGame = service.SelectGame(games);

                Assert.IsNotNull(selectedGame);
                Assert.IsTrue(games.Contains(selectedGame));
            }
        }
    }
}
