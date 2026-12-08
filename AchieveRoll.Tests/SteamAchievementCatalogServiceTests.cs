using Microsoft.VisualStudio.TestTools.UnitTesting;
using AchieveRoll.Core.Models;
using AchieveRoll.Core.Services;

namespace AchieveRoll.Tests
{
    [TestClass]
    public class SteamAchievementCatalogServiceTests
    {
        private List<SteamAchievement> CreateAchievements()
        {
            return new List<SteamAchievement>
            {
                new SteamAchievement("first", "First", "", null),
                new SteamAchievement("second", "Second", "", null),
                new SteamAchievement("third", "Third", "", null)
            };
        }

        [TestMethod]
        [DataRow(0, 3, 0, 3, 0)]
        [DataRow(3, 3, 3, 0, 0)]
        [DataRow(1, 3, 0, 0, 3)]
        [DataRow(0, 5, 0, 0, 3)]
        public void ApplyProgressCorrectly(
            int unlocked,
            int total,
            int expectedUnlocked,
            int expectedLocked,
            int expectedUnknown)
        {
            SteamAchievementCatalogService service = new();

            List<SteamAchievement> achievements = CreateAchievements();
            Dictionary<string, bool?> statuses = new();

            SteamAchievementProgress progress = new(1, unlocked, total);

            List<SteamAchievement> result =
                service.ApplyProgress(achievements, statuses, progress);

            Assert.AreEqual(expectedUnlocked,
                result.Count(item => item.IsUnlocked == true));

            Assert.AreEqual(expectedLocked,
                result.Count(item => item.IsUnlocked == false));

            Assert.AreEqual(expectedUnknown,
                result.Count(item => item.IsUnlocked == null));
        }

        [TestMethod]
        public void KnownStatusIsPreserved()
        {
            SteamAchievementCatalogService service = new();

            List<SteamAchievement> achievements = CreateAchievements();

            Dictionary<string, bool?> statuses = new()
            {
                { "first", true }
            };

            SteamAchievementProgress progress = new(1, 1, 3);

            List<SteamAchievement> result =
                service.ApplyProgress(achievements, statuses, progress);

            Assert.IsTrue(result[0].IsUnlocked == true);

            Assert.AreEqual(2,
                result.Count(item => item.IsUnlocked == false));
        }

        [TestMethod]
        public void ApplyIconsPreservesStatus()
        {
            SteamAchievementCatalogService service = new();

            List<SteamAchievement> achievements = new()
        {
            new SteamAchievement("first", "First", "Description", true),
            new SteamAchievement("second", "Second", "", false),
            new SteamAchievement("third", "Third", "", null)
        };

            List<SteamAchievement> catalog = new()
        {
            new SteamAchievement("first", "First", "", null,
                "color.jpg", "gray.jpg"),
            new SteamAchievement("second", "Second", "", null,
                "color.jpg", "gray.jpg"),
            new SteamAchievement("third", "Third", "", null,
                "color.jpg", "gray.jpg")
        };

            List<SteamAchievement> result =
                service.ApplyIcons(achievements, catalog);

            Assert.AreEqual(3, result.Count);

            Assert.IsTrue(result[0].IsUnlocked == true);
            Assert.IsTrue(result[1].IsUnlocked == false);
            Assert.IsNull(result[2].IsUnlocked);

            Assert.AreEqual("color.jpg", result[0].DisplayIconUrl);
            Assert.AreEqual("gray.jpg", result[1].DisplayIconUrl);
            Assert.AreEqual("gray.jpg", result[2].DisplayIconUrl);

            Assert.AreEqual("Description", result[0].Description);
        }

        [TestMethod]
        public void BinaryStatusesRestoreMissingAchievements()
        {
            SteamAchievementCatalogService service = new();

            List<SteamAchievement> achievements = CreateAchievements();

            achievements[0] = new SteamAchievement(
                "first", "First", "", true);

            Dictionary<string, bool> binaryStatuses = new()
            {
                { "second", true }
            };

            SteamAchievementProgress progress = new(1, 2, 3);

            List<SteamAchievement> result =
                service.ApplyBinaryStatuses(
                    achievements, binaryStatuses, progress);

            Assert.IsTrue(result[0].IsUnlocked == true);
            Assert.IsTrue(result[1].IsUnlocked == true);
            Assert.IsTrue(result[2].IsUnlocked == false);
        }

        [TestMethod]
        [DataRow(false, 2, 3)]
        [DataRow(true, 2, 4)]
        [DataRow(true, 3, 3)]
        public void InvalidBinaryStatusesAreIgnored(
            bool firstStatus, int unlocked, int total)
        {
            SteamAchievementCatalogService service = new();

            List<SteamAchievement> achievements = CreateAchievements();

            achievements[0] = new SteamAchievement(
                "first", "First", "", true);

            Dictionary<string, bool> binaryStatuses = new()
            {
                { "first", firstStatus },
                { "second", true }
            };

            SteamAchievementProgress progress = new(1, unlocked, total);

            List<SteamAchievement> result =
                service.ApplyBinaryStatuses(
                    achievements, binaryStatuses, progress);

            Assert.IsTrue(result[0].IsUnlocked == true);
            Assert.IsNull(result[1].IsUnlocked);
            Assert.IsNull(result[2].IsUnlocked);
        }
    }
}
