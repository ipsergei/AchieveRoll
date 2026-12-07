namespace AchieveRoll.Core.Models
{
    public class GameHistoryEntry
    {
        public uint AppId { get; }
        public string GameName { get; }
        public DateTimeOffset SelectedAt { get; }

        public GameHistoryEntry(
            uint appId,
            string gameName,
            DateTimeOffset selectedAt)
        {
            AppId = appId;
            GameName = gameName;
            SelectedAt = selectedAt;
        }
    }
}
