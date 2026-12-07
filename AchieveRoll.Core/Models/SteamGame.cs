namespace AchieveRoll.Core.Models
{
    public class SteamGame
    {
        public uint AppId { get; }
        public string Name { get; }

        public SteamGame(uint appId, string name)
        {
            AppId = appId;
            Name = name;
        }
    }
}
