namespace AchieveRoll.Core.Models
{
    public class SteamAchievementProgress
    {
        public uint AppId { get; }
        public int Unlocked { get; }
        public int Total { get; }

        public SteamAchievementProgress(uint appId, int unlocked, int total)
        {
            AppId = appId;
            Unlocked = unlocked;
            Total = total;
        }
    }
}
