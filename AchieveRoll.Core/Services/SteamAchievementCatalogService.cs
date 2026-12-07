using System.Net.Http;
using System.Text.Json;
using AchieveRoll.Core.Models;

namespace AchieveRoll.Core.Services
{
    public class SteamAchievementCatalogService
    {
        private static readonly HttpClient _httpClient = new()
        {
            Timeout = TimeSpan.FromSeconds(15)
        };

        public async Task<List<SteamAchievement>> LoadAchievementsAsync(
            uint appId)
        {
            string url =
                "https://api.steampowered.com/IPlayerService/" +
                $"GetGameAchievements/v1/?appid={appId}&language=russian";

            using Stream stream = await _httpClient.GetStreamAsync(url);
            using JsonDocument document = await JsonDocument.ParseAsync(stream);

            if (document.RootElement.ValueKind != JsonValueKind.Object ||
                !document.RootElement.TryGetProperty("response", out JsonElement response) ||
                response.ValueKind != JsonValueKind.Object ||
                !response.TryGetProperty("achievements", out JsonElement items) ||
                items.ValueKind != JsonValueKind.Array)
            {
                throw new InvalidDataException(
                    "Не удалось получить список достижений Steam.");
            }

            List<SteamAchievement> achievements = new();
            HashSet<string> achievementIds = new();

            foreach (JsonElement item in items.EnumerateArray())
            {
                if (item.ValueKind != JsonValueKind.Object)
                {
                    continue;
                }

                string? id = ReadString(item, "internal_name");

                if (string.IsNullOrWhiteSpace(id) || !achievementIds.Add(id))
                {
                    continue;
                }

                string name = ReadString(item, "localized_name") ?? id;
                string description = ReadString(item, "localized_desc") ?? "";

                achievements.Add(new SteamAchievement(
                    id, name, description, null));
            }

            return achievements;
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

        public List<SteamAchievement> ApplyProgress(
            List<SteamAchievement> achievements,
            Dictionary<string, bool?> statuses,
            SteamAchievementProgress? progress)
        {
            List<SteamAchievement> result = new();

            foreach (SteamAchievement achievement in achievements)
            {
                statuses.TryGetValue(achievement.Id, out bool? isUnlocked);

                result.Add(new SteamAchievement(
                    achievement.Id,
                    achievement.Name,
                    achievement.Description,
                    isUnlocked));
            }

            if (progress == null ||
                progress.Total != result.Count ||
                progress.Unlocked < 0 ||
                progress.Unlocked > progress.Total ||
                statuses.Values.Contains(null) ||
                !statuses.Keys.All(id => result.Any(item => item.Id == id)))
            {
                return result;
            }

            int knownUnlocked = result.Count(item => item.IsUnlocked == true);
            int knownLocked = result.Count(item => item.IsUnlocked == false);

            if (knownUnlocked > progress.Unlocked ||
                knownLocked > progress.Total - progress.Unlocked)
            {
                return result;
            }

            bool? missingStatus = null;

            if (knownUnlocked == progress.Unlocked)
            {
                missingStatus = false;
            }
            else if (knownLocked == progress.Total - progress.Unlocked)
            {
                missingStatus = true;
            }

            if (!missingStatus.HasValue)
            {
                return result;
            }

            for (int i = 0; i < result.Count; i++)
            {
                SteamAchievement achievement = result[i];

                if (achievement.IsUnlocked == null)
                {
                    result[i] = new SteamAchievement(
                        achievement.Id,
                        achievement.Name,
                        achievement.Description,
                        missingStatus);
                }
            }

            return result;
        }
    }
}