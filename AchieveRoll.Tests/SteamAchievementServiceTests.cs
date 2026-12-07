using Microsoft.VisualStudio.TestTools.UnitTesting;
using AchieveRoll.Core.Models;
using AchieveRoll.Core.Services;

namespace AchieveRoll.Tests
{
    [TestClass]
    public class SteamAchievementServiceTests
    {
        [TestMethod]
        public void InvalidCacheDoesNotStopLoading()
        {
            string tempPath = Path.Combine(
                Path.GetTempPath(), Guid.NewGuid().ToString());

            string cachePath = Path.Combine(
                tempPath, "userdata", "12345", "config", "librarycache");

            Directory.CreateDirectory(cachePath);

            try
            {
                File.WriteAllText(
                    Path.Combine(cachePath, "achievement_progress.json"),
                    """
                    {"mapCache":[[1,{"appid":1,"unlocked":1,"total":3}]]}
                    """);

                File.WriteAllText(
                    Path.Combine(cachePath, "2.json"),
                    "{");

                File.WriteAllText(
                    Path.Combine(cachePath, "3.json"),
                    """
                    [["achievements",{"data":{"nTotal":5,"nAchieved":2}}]]
                    """);

                SteamInfo steamInfo = new(
                    tempPath, 76561197960265728UL + 12345);

                SteamAchievementService service = new();

                Dictionary<uint, SteamAchievementProgress> progress =
                    service.LoadProgress(steamInfo);

                Assert.AreEqual(2, progress.Count);
                Assert.IsTrue(progress.ContainsKey(1));
                Assert.IsFalse(progress.ContainsKey(2));
                Assert.AreEqual(5, progress[3].Total);
                Assert.AreEqual(2, progress[3].Unlocked);
            }
            finally
            {
                Directory.Delete(tempPath, true);
            }
        }
    }
}
