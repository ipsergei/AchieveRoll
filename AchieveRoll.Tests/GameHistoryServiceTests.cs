using Microsoft.VisualStudio.TestTools.UnitTesting;
using AchieveRoll.Core.Models;
using AchieveRoll.Core.Services;

namespace AchieveRoll.Tests
{
    [TestClass]
    public class GameHistoryServiceTests
    {
        private string _tempPath = null!;

        [TestInitialize]
        public void Setup()
        {
            _tempPath = Path.Combine(
                Path.GetTempPath(), Guid.NewGuid().ToString());

            Directory.CreateDirectory(_tempPath);
        }

        [TestCleanup]
        public void Cleanup()
        {
            if (Directory.Exists(_tempPath))
            {
                Directory.Delete(_tempPath, true);
            }
        }

        [TestMethod]
        public void NewHistoryIsEmpty()
        {
            GameHistoryService service = new(_tempPath);

            List<GameHistoryEntry> history = service.LoadHistory(12345);

            Assert.AreEqual(0, history.Count);
        }

        [TestMethod]
        public void AddedGameIsSaved()
        {
            GameHistoryService service = new(_tempPath);

            service.AddGame(12345, new SteamGame(1, "First Game"));

            GameHistoryService newService = new(_tempPath);

            List<GameHistoryEntry> history =
                newService.LoadHistory(12345);

            Assert.AreEqual(1, history.Count);
            Assert.AreEqual(1u, history[0].AppId);
            Assert.AreEqual("First Game", history[0].GameName);
        }

        [TestMethod]
        public void RepeatedGameMovesToTop()
        {
            GameHistoryService service = new(_tempPath);

            service.AddGame(12345, new SteamGame(1, "First Game"));
            service.AddGame(12345, new SteamGame(2, "Second Game"));
            service.AddGame(12345, new SteamGame(1, "First Game"));

            List<GameHistoryEntry> history = service.LoadHistory(12345);

            Assert.AreEqual(2, history.Count);
            Assert.AreEqual(1u, history[0].AppId);
            Assert.AreEqual(2u, history[1].AppId);
        }

        [TestMethod]
        public void AccountsHaveSeparateHistory()
        {
            GameHistoryService service = new(_tempPath);

            service.AddGame(12345, new SteamGame(1, "First Game"));
            service.AddGame(67890, new SteamGame(2, "Second Game"));

            List<GameHistoryEntry> firstHistory =
                service.LoadHistory(12345);

            List<GameHistoryEntry> secondHistory =
                service.LoadHistory(67890);

            Assert.AreEqual(1, firstHistory.Count);
            Assert.AreEqual(1, secondHistory.Count);
            Assert.AreEqual(1u, firstHistory[0].AppId);
            Assert.AreEqual(2u, secondHistory[0].AppId);
        }

        [TestMethod]
        public void NullHistoryEntryIsRejected()
        {
            string filePath = Path.Combine(_tempPath, "history-12345.json");

            File.WriteAllText(filePath, "[null]");

            GameHistoryService service = new(_tempPath);

            Assert.ThrowsExactly<InvalidDataException>(
                () => service.LoadHistory(12345));
        }

        [TestMethod]
        public void GameCanBeRemoved()
        {
            GameHistoryService service = new(_tempPath);

            service.AddGame(12345, new SteamGame(1, "First Game"));
            service.AddGame(12345, new SteamGame(2, "Second Game"));

            service.RemoveGame(12345, 1);

            List<GameHistoryEntry> history =
                new GameHistoryService(_tempPath).LoadHistory(12345);

            Assert.AreEqual(1, history.Count);
            Assert.AreEqual(2u, history[0].AppId);
        }

        [TestMethod]
        public void RemovingUnknownGameDoesNotChangeHistory()
        {
            GameHistoryService service = new(_tempPath);

            service.AddGame(12345, new SteamGame(1, "First Game"));
            service.RemoveGame(12345, 99);

            Assert.AreEqual(1, service.LoadHistory(12345).Count);
        }

        [TestMethod]
        public void HistoryCanBeCleared()
        {
            GameHistoryService service = new(_tempPath);

            service.AddGame(12345, new SteamGame(1, "First Game"));
            service.AddGame(12345, new SteamGame(2, "Second Game"));

            service.ClearHistory(12345);

            GameHistoryService newService = new(_tempPath);

            Assert.AreEqual(0, newService.LoadHistory(12345).Count);
        }

        [TestMethod]
        public void ClearingHistoryDoesNotAffectOtherAccounts()
        {
            GameHistoryService service = new(_tempPath);

            service.AddGame(12345, new SteamGame(1, "First Game"));
            service.AddGame(67890, new SteamGame(2, "Second Game"));

            service.ClearHistory(12345);

            Assert.AreEqual(0, service.LoadHistory(12345).Count);
            Assert.AreEqual(1, service.LoadHistory(67890).Count);
        }
    }
}
