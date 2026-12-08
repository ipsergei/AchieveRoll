namespace AchieveRoll.Core.Models
{
    public class SteamAchievement
    {
        public string Id { get; }
        public string Name { get; }
        public string Description { get; }
        public bool? IsUnlocked { get; }

        public string? IconUrl { get; }
        public string? GrayIconUrl { get; }

        public string? DisplayIconUrl =>
            IsUnlocked == true ? IconUrl : GrayIconUrl;

        public SteamAchievement(
            string id,
            string name,
            string description,
            bool? isUnlocked,
            string? iconUrl = null,
            string? grayIconUrl = null)
        {
            Id = id;
            Name = name;
            Description = description;
            IsUnlocked = isUnlocked;
            IconUrl = iconUrl;
            GrayIconUrl = grayIconUrl;
        }
    }
}
