namespace AchieveRoll.Core.Models
{
    public class SteamAchievement
    {
        public string Id { get; }
        public string Name { get; }
        public string Description { get; }
        public bool? IsUnlocked { get; }

        public SteamAchievement(
            string id,
            string name,
            string description,
            bool? isUnlocked)
        {
            Id = id;
            Name = name;
            Description = description;
            IsUnlocked = isUnlocked;
        }
    }
}
