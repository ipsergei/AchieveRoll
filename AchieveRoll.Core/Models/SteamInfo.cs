namespace AchieveRoll.Core.Models
{
    public class SteamInfo
    {
        public string InstallPath { get; }
        public ulong SteamId { get; }

        public SteamInfo(string installPath, ulong steamId)
        {
            InstallPath = installPath;
            SteamId = steamId;
        }
    }
}
