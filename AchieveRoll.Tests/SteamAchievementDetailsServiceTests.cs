using Microsoft.VisualStudio.TestTools.UnitTesting;
using System.Text.Json;
using AchieveRoll.Core.Models;
using AchieveRoll.Core.Services;

namespace AchieveRoll.Tests
{
    [TestClass]
    public class SteamAchievementDetailsServiceTests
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
            Directory.Delete(_tempPath, true);
        }

        private SteamInfo CreateCache(int unlocked)
        {
            string cachePath = Path.Combine(
                _tempPath, "userdata", "12345", "config", "librarycache");

            Directory.CreateDirectory(cachePath);

            string mapJson = """
                [[123,[
                    ["first",{"strName":"First"}],
                    ["second",{"strName":"Second"}],
                    ["third",{"strName":"Third"}]
                ]]]
                """;

            string cacheJson = """
                [
                    ["achievements",{"data":{
                        "nTotal":3,
                        "nAchieved":UNLOCKED,
                        "vecHighlight":[
                            {"strID":"first","bAchieved":true}
                        ]
                    }}],
                    ["achievementmap",{"data":MAP_JSON}]
                ]
                """;

            cacheJson = cacheJson
                .Replace("UNLOCKED", unlocked.ToString())
                .Replace("MAP_JSON", JsonSerializer.Serialize(mapJson));

            File.WriteAllText(
                Path.Combine(cachePath, "123.json"), cacheJson);

            return new SteamInfo(_tempPath, 76561197960265728UL + 12345);
        }

        [TestMethod]
        public void MissingStatusesAreRestored()
        {
            SteamInfo steamInfo = CreateCache(1);
            SteamAchievementDetailsService service = new();

            List<SteamAchievement>? achievements =
                service.LoadAchievements(steamInfo, 123);

            Assert.IsNotNull(achievements);
            Assert.AreEqual(3, achievements.Count);
            Assert.AreEqual(1, achievements.Count(a => a.IsUnlocked == true));
            Assert.AreEqual(2, achievements.Count(a => a.IsUnlocked == false));
        }

        [TestMethod]
        public void UnknownStatusesArePreserved()
        {
            SteamInfo steamInfo = CreateCache(2);
            SteamAchievementDetailsService service = new();

            List<SteamAchievement>? achievements =
                service.LoadAchievements(steamInfo, 123);

            Assert.IsNotNull(achievements);
            Assert.AreEqual(2, achievements.Count(a => a.IsUnlocked == null));
        }

        [TestMethod]
        public void MissingCacheReturnsNull()
        {
            SteamInfo steamInfo = new(_tempPath, 76561197960265728UL + 12345);
            SteamAchievementDetailsService service = new();

            Assert.IsNull(service.LoadAchievements(steamInfo, 123));
        }
    }
}
