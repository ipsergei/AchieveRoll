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

                string? iconUrl = BuildIconUrl(appId, ReadString(item, "icon"));

                string? grayIconUrl = BuildIconUrl(appId, ReadString(item, "icon_gray"));

                achievements.Add(new SteamAchievement(id, name, description, null, iconUrl, grayIconUrl));
            }

            return achievements;
        }

        private string? BuildIconUrl(uint appId, string? fileName)
        {
            if (string.IsNullOrWhiteSpace(fileName))
            {
                return null;
            }

            return "https://shared.fastly.steamstatic.com/" +
                   $"community_assets/images/apps/{appId}/" +
                   Uri.EscapeDataString(fileName);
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

        public List<SteamAchievement> ApplyIcons(
            List<SteamAchievement> achievements,
            List<SteamAchievement> catalog)
        {
            Dictionary<string, SteamAchievement> catalogById =
                catalog.ToDictionary(achievement => achievement.Id);

            List<SteamAchievement> result = new();

            foreach (SteamAchievement achievement in achievements)
            {
                if (catalogById.TryGetValue(
                    achievement.Id, out SteamAchievement? catalogItem))
                {
                    result.Add(new SteamAchievement(
                        achievement.Id,
                        achievement.Name,
                        achievement.Description,
                        achievement.IsUnlocked,
                        catalogItem.IconUrl,
                        catalogItem.GrayIconUrl));
                }
                else
                {
                    result.Add(achievement);
                }
            }

            return result;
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
                    isUnlocked,
                    achievement.IconUrl,
                    achievement.GrayIconUrl));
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
                        missingStatus,
                        achievement.IconUrl,
                        achievement.GrayIconUrl);
                }
            }

            return result;
        }

        public List<SteamAchievement> ApplyBinaryStatuses(
            List<SteamAchievement> achievements,
            Dictionary<string, bool> binaryStatuses,
            SteamAchievementProgress? progress)
        {
            if (progress == null ||
                progress.Total != achievements.Count ||
                binaryStatuses.Count == 0)
            {
                return achievements;
            }

            Dictionary<string, bool?> statuses = new();

            foreach (SteamAchievement achievement in achievements)
            {
                bool? status = achievement.IsUnlocked;

                if (binaryStatuses.TryGetValue(
                    achievement.Id, out bool binaryStatus))
                {
                    if (status.HasValue && status.Value != binaryStatus)
                    {
                        return achievements;
                    }

                    status = binaryStatus;
                }

                if (status.HasValue)
                {
                    statuses[achievement.Id] = status;
                }
            }

            int unlocked = statuses.Values.Count(status => status == true);

            int locked = statuses.Values.Count(status => status == false);

            if (unlocked != progress.Unlocked ||
                locked > progress.Total - progress.Unlocked)
            {
                return achievements;
            }

            return ApplyProgress(achievements, statuses, progress);
        }
    }
}
