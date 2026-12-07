using System.Text.Json;
using AchieveRoll.Core.Models;

namespace AchieveRoll.Core.Services
{
    public class SteamAchievementDetailsService
    {
        private const ulong SteamIdBase = 76561197960265728UL;

        public List<SteamAchievement>? LoadAchievements(
            SteamInfo steamInfo, uint appId)
        {
            uint accountId = checked((uint)(steamInfo.SteamId - SteamIdBase));

            string filePath = Path.Combine(
                steamInfo.InstallPath,
                "userdata",
                accountId.ToString(),
                "config",
                "librarycache",
                $"{appId}.json");

            if (!File.Exists(filePath))
            {
                return null;
            }

            using FileStream stream = new(
                filePath,
                FileMode.Open,
                FileAccess.Read,
                FileShare.ReadWrite | FileShare.Delete);

            using JsonDocument document = JsonDocument.Parse(stream);

            JsonElement achievementData = FindSection(
                document.RootElement, "achievements");

            JsonElement mapData = FindSection(
                document.RootElement, "achievementmap");

            if (mapData.ValueKind != JsonValueKind.String)
            {
                return null;
            }

            string? mapJson = mapData.GetString();

            if (string.IsNullOrWhiteSpace(mapJson))
            {
                return null;
            }

            using JsonDocument mapDocument = JsonDocument.Parse(mapJson);

            JsonElement gameMap = FindGameMap(mapDocument.RootElement, appId);

            if (gameMap.ValueKind != JsonValueKind.Array)
            {
                return null;
            }

            Dictionary<string, bool?> statuses = ReadStatuses(achievementData);

            List<SteamAchievement> achievements = new();
            HashSet<string> achievementIds = new();

            foreach (JsonElement entry in gameMap.EnumerateArray())
            {
                if (entry.ValueKind != JsonValueKind.Array ||
                    entry.GetArrayLength() != 2 ||
                    entry[0].ValueKind != JsonValueKind.String ||
                    entry[1].ValueKind != JsonValueKind.Object)
                {
                    continue;
                }

                string? id = entry[0].GetString();

                if (string.IsNullOrWhiteSpace(id) || !achievementIds.Add(id))
                {
                    continue;
                }

                JsonElement data = entry[1];

                string name = ReadString(data, "strName") ?? id;
                string description = ReadString(data, "strDescription") ?? "";

                statuses.TryGetValue(id, out bool? isUnlocked);

                achievements.Add(new SteamAchievement(
                    id, name, description, isUnlocked));
            }

            if (!statuses.Values.Contains(null) &&
                statuses.Keys.All(id => achievementIds.Contains(id)))
            {
                FillMissingStatuses(achievements, achievementData);
            }

            return achievements;
        }

        private JsonElement FindSection(JsonElement root, string sectionName)
        {
            if (root.ValueKind != JsonValueKind.Array)
            {
                return default;
            }

            foreach (JsonElement entry in root.EnumerateArray())
            {
                if (entry.ValueKind == JsonValueKind.Array &&
                    entry.GetArrayLength() == 2 &&
                    entry[0].ValueKind == JsonValueKind.String &&
                    entry[0].GetString() == sectionName &&
                    entry[1].ValueKind == JsonValueKind.Object &&
                    entry[1].TryGetProperty("data", out JsonElement data))
                {
                    return data;
                }
            }

            return default;
        }

        private JsonElement FindGameMap(JsonElement root, uint appId)
        {
            if (root.ValueKind != JsonValueKind.Array)
            {
                return default;
            }

            foreach (JsonElement entry in root.EnumerateArray())
            {
                if (entry.ValueKind == JsonValueKind.Array &&
                    entry.GetArrayLength() == 2 &&
                    entry[0].ValueKind == JsonValueKind.Number &&
                    entry[0].TryGetUInt32(out uint cachedAppId) &&
                    cachedAppId == appId)
                {
                    return entry[1];
                }
            }

            return default;
        }

        private Dictionary<string, bool?> ReadStatuses(JsonElement data)
        {
            Dictionary<string, bool?> statuses = new();

            if (data.ValueKind != JsonValueKind.Object)
            {
                return statuses;
            }

            string[] groups =
            {
                "vecHighlight",
                "vecUnachieved",
                "vecAchievedHidden"
            };

            foreach (string group in groups)
            {
                if (!data.TryGetProperty(group, out JsonElement items) ||
                    items.ValueKind != JsonValueKind.Array)
                {
                    continue;
                }

                foreach (JsonElement item in items.EnumerateArray())
                {
                    if (item.ValueKind != JsonValueKind.Object)
                    {
                        continue;
                    }

                    string? id = ReadString(item, "strID");

                    if (string.IsNullOrWhiteSpace(id) ||
                        !item.TryGetProperty("bAchieved", out JsonElement achieved) ||
                        (achieved.ValueKind != JsonValueKind.True &&
                         achieved.ValueKind != JsonValueKind.False))
                    {
                        continue;
                    }

                    bool isUnlocked = achieved.GetBoolean();

                    if (statuses.TryGetValue(id, out bool? previousStatus) &&
                        previousStatus != isUnlocked)
                    {
                        statuses[id] = null;
                    }
                    else
                    {
                        statuses[id] = isUnlocked;
                    }
                }
            }

            return statuses;
        }

        private void FillMissingStatuses(
            List<SteamAchievement> achievements,
            JsonElement data)
        {
            if (data.ValueKind != JsonValueKind.Object ||
                !data.TryGetProperty("nTotal", out JsonElement totalElement) ||
                !data.TryGetProperty("nAchieved", out JsonElement unlockedElement) ||
                totalElement.ValueKind != JsonValueKind.Number ||
                unlockedElement.ValueKind != JsonValueKind.Number ||
                !totalElement.TryGetInt32(out int total) ||
                !unlockedElement.TryGetInt32(out int unlocked))
            {
                return;
            }

            if (total != achievements.Count || unlocked < 0 || unlocked > total)
            {
                return;
            }

            int knownUnlocked = achievements.Count(
                achievement => achievement.IsUnlocked == true);

            int knownLocked = achievements.Count(
                achievement => achievement.IsUnlocked == false);

            if (knownUnlocked > unlocked || knownLocked > total - unlocked)
            {
                return;
            }

            bool? missingStatus = null;

            if (knownUnlocked == unlocked)
            {
                missingStatus = false;
            }
            else if (knownLocked == total - unlocked)
            {
                missingStatus = true;
            }

            if (!missingStatus.HasValue)
            {
                return;
            }

            for (int i = 0; i < achievements.Count; i++)
            {
                SteamAchievement achievement = achievements[i];

                if (achievement.IsUnlocked == null)
                {
                    achievements[i] = new SteamAchievement(
                        achievement.Id,
                        achievement.Name,
                        achievement.Description,
                        missingStatus);
                }
            }
        }

        private string? ReadString(JsonElement data, string propertyName)
        {
            if (data.TryGetProperty(propertyName, out JsonElement value) &&
                value.ValueKind == JsonValueKind.String)
            {
                return value.GetString();
            }

            return null;
        }

        public Dictionary<string, bool?> LoadCachedStatuses(SteamInfo steamInfo, uint appId)
        {
            uint accountId = checked((uint)(steamInfo.SteamId - SteamIdBase));

            string filePath = Path.Combine(
                steamInfo.InstallPath,
                "userdata",
                accountId.ToString(),
                "config",
                "librarycache",
                $"{appId}.json");

            if (!File.Exists(filePath))
            {
                return new Dictionary<string, bool?>();
            }

            using FileStream stream = new(
                filePath,
                FileMode.Open,
                FileAccess.Read,
                FileShare.ReadWrite | FileShare.Delete);

            using JsonDocument document = JsonDocument.Parse(stream);

            JsonElement data = FindSection(
                document.RootElement, "achievements");

            return ReadStatuses(data);
        }
    }
}
