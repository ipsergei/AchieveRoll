using Microsoft.VisualStudio.TestTools.UnitTesting;
using AchieveRoll.Core.Services;

namespace AchieveRoll.Tests
{
    [TestClass]
    public class GameExclusionServiceTests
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
        public void NewExclusionListIsEmpty()
        {
            GameExclusionService service = new(_tempPath);

            Assert.AreEqual(0,
                service.LoadExcludedGames(12345).Count);
        }

        [TestMethod]
        public void ExcludedGameIsSaved()
        {
            GameExclusionService service = new(_tempPath);

            service.SetExcluded(12345, 1, true);

            GameExclusionService newService = new(_tempPath);

            Assert.IsTrue(
                newService.LoadExcludedGames(12345).Contains(1));
        }

        [TestMethod]
        public void GameCanBeReturned()
        {
            GameExclusionService service = new(_tempPath);

            service.SetExcluded(12345, 1, true);
            service.SetExcluded(12345, 2, true);
            service.SetExcluded(12345, 1, false);

            HashSet<uint> result = service.LoadExcludedGames(12345);

            Assert.IsFalse(result.Contains(1));
            Assert.IsTrue(result.Contains(2));
        }

        [TestMethod]
        public void DuplicateExclusionsAreNotSaved()
        {
            GameExclusionService service = new(_tempPath);

            service.SetExcluded(12345, 1, true);
            service.SetExcluded(12345, 1, true);

            Assert.AreEqual(1,
                service.LoadExcludedGames(12345).Count);
        }

        [TestMethod]
        public void AccountsHaveSeparateExclusions()
        {
            GameExclusionService service = new(_tempPath);

            service.SetExcluded(12345, 1, true);
            service.SetExcluded(67890, 2, true);

            Assert.IsFalse(
                service.LoadExcludedGames(12345).Contains(2));

            Assert.IsFalse(
                service.LoadExcludedGames(67890).Contains(1));
        }
    }
}
