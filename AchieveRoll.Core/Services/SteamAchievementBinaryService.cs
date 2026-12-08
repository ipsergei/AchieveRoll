using SteamKit2;
using AchieveRoll.Core.Models;

namespace AchieveRoll.Core.Services
{
    public class SteamAchievementBinaryService
    {
        private const ulong SteamIdBase = 76561197960265728UL;

        public Dictionary<string, bool> LoadStatuses(
            SteamInfo steamInfo, uint appId)
        {
            Dictionary<string, bool> statuses = new();

            uint accountId = checked(
                (uint)(steamInfo.SteamId - SteamIdBase));

            string statsPath = Path.Combine(
                steamInfo.InstallPath,
                "appcache",
                "stats");

            string schemaPath = Path.Combine(
                statsPath,
                $"UserGameStatsSchema_{appId}.bin");

            string userPath = Path.Combine(
                statsPath,
                $"UserGameStats_{accountId}_{appId}.bin");

            if (!File.Exists(schemaPath) || !File.Exists(userPath))
            {
                return statuses;
            }

            if (!KeyValue.TryLoadAsBinary(schemaPath, out KeyValue? schema) ||
                schema == null ||
                !KeyValue.TryLoadAsBinary(userPath, out KeyValue? userData) ||
                userData == null)
            {
                return statuses;
            }

            if (schema.Name != appId.ToString() ||
                userData.Name != "cache")
            {
                return statuses;
            }

            foreach (KeyValue stat in schema["stats"].Children)
            {
                if (string.IsNullOrWhiteSpace(stat.Name))
                {
                    continue;
                }

                KeyValue bits = stat["bits"];

                if (bits.Children.Count == 0)
                {
                    continue;
                }

                if (!int.TryParse(
                    userData[stat.Name]["data"].Value, out int mask))
                {
                    continue;
                }

                foreach (KeyValue bit in bits.Children)
                {
                    if (!int.TryParse(bit.Name, out int bitIndex) ||
                        bitIndex < 0 || bitIndex > 31)
                    {
                        continue;
                    }

                    string? achievementId = bit["name"].Value;

                    if (string.IsNullOrWhiteSpace(achievementId))
                    {
                        continue;
                    }

                    bool isUnlocked =
                        (unchecked((uint)mask) & (1u << bitIndex)) != 0;

                    if (!statuses.TryAdd(achievementId, isUnlocked))
                    {
                        return new Dictionary<string, bool>();
                    }
                }
            }

            return statuses;
        }
    }
}
