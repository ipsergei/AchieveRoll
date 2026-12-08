using System.Text.Json;
using AchieveRoll.Core.Models;
using System.Diagnostics;

namespace AchieveRoll.Core.Services
{
    public class SteamAchievementService
    {
        private const ulong SteamIdBase = 76561197960265728UL;

        public Dictionary<uint, SteamAchievementProgress> LoadProgress(
            SteamInfo steamInfo)
        {
            uint accountId = checked((uint)(steamInfo.SteamId - SteamIdBase));

            string cachePath = Path.Combine(
                steamInfo.InstallPath,
                "userdata",
                accountId.ToString(),
                "config",
                "librarycache");

            string progressPath = Path.Combine(
                cachePath, "achievement_progress.json");

            if (!File.Exists(progressPath))
            {
                throw new FileNotFoundException(
                    "Файл прогресса достижений Steam не найден.");
            }

            using FileStream stream = new(
                progressPath,
                FileMode.Open,
                FileAccess.Read,
                FileShare.ReadWrite | FileShare.Delete);

            using JsonDocument document = JsonDocument.Parse(stream);

            if (!document.RootElement.TryGetProperty("mapCache", out JsonElement mapCache) ||
                mapCache.ValueKind != JsonValueKind.Array)
            {
                throw new InvalidDataException(
                    "Неизвестный формат кеша достижений Steam.");
            }

            Dictionary<uint, SteamAchievementProgress> progress = new();

            foreach (JsonElement entry in mapCache.EnumerateArray())
            {
                if (entry.ValueKind != JsonValueKind.Array ||
                    entry.GetArrayLength() != 2)
                {
                    continue;
                }

                JsonElement data = entry[1];

                if (data.ValueKind != JsonValueKind.Object)
                {
                    continue;
                }

                if (!data.TryGetProperty("appid", out JsonElement appIdElement) ||
                    !data.TryGetProperty("unlocked", out JsonElement unlockedElement) ||
                    !data.TryGetProperty("total", out JsonElement totalElement))
                {
                    continue;
                }

                uint appId = appIdElement.GetUInt32();
                int unlocked = unlockedElement.GetInt32();
                int total = totalElement.GetInt32();

                if (unlocked < 0 || total < 0 || unlocked > total)
                {
                    continue;
                }

                progress[appId] = new SteamAchievementProgress(
                    appId, unlocked, total);
            }

            foreach (string filePath in Directory.GetFiles(cachePath, "*.json"))
            {
                if (!uint.TryParse(Path.GetFileNameWithoutExtension(filePath), out uint appId) ||
                    progress.ContainsKey(appId))
                {
                    continue;
                }

                try
                {
                    SteamAchievementProgress? gameProgress = ReadGameProgress(filePath, appId);

                    if (gameProgress != null)
                    {
                        progress[appId] = gameProgress;
                    }
                }
                catch (Exception exception) when (
                    exception is IOException ||
                    exception is JsonException ||
                    exception is UnauthorizedAccessException)
                {
                    Debug.WriteLine(
                        $"Ошибка чтения кеша игры {appId}: {exception.Message}");
                }
            }

            return progress;
        }

        public SteamAchievementProgress? LoadGameProgress(SteamInfo steamInfo, uint appId)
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

            return ReadGameProgress(filePath, appId);
        }

        private SteamAchievementProgress? ReadGameProgress(string filePath, uint appId)
        {
            using FileStream stream = new(
                filePath,
                FileMode.Open,
                FileAccess.Read,
                FileShare.ReadWrite | FileShare.Delete);

            using JsonDocument document = JsonDocument.Parse(stream);

            if (document.RootElement.ValueKind != JsonValueKind.Array)
            {
                return null;
            }

            foreach (JsonElement entry in document.RootElement.EnumerateArray())
            {
                if (entry.ValueKind != JsonValueKind.Array ||
                    entry.GetArrayLength() != 2 ||
                    entry[0].ValueKind != JsonValueKind.String ||
                    entry[0].GetString() != "achievements")
                {
                    continue;
                }

                if (entry[1].ValueKind != JsonValueKind.Object ||
                    !entry[1].TryGetProperty("data", out JsonElement data) ||
                    data.ValueKind != JsonValueKind.Object)
                {
                    return null;
                }

                if (!data.TryGetProperty("nTotal", out JsonElement totalElement) ||
                    !data.TryGetProperty("nAchieved", out JsonElement unlockedElement))
                {
                    return null;
                }

                if (totalElement.ValueKind != JsonValueKind.Number ||
                    unlockedElement.ValueKind != JsonValueKind.Number ||
                    !totalElement.TryGetInt32(out int total) ||
                    !unlockedElement.TryGetInt32(out int unlocked))
                {
                    return null;
                }

                if (total <= 0 || unlocked < 0 || unlocked > total)
                {
                    return null;
                }

                return new SteamAchievementProgress(appId, unlocked, total);
            }

            return null;
        }
    }
}
