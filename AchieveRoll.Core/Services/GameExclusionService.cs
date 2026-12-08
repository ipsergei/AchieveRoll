using System.Text.Json;

namespace AchieveRoll.Core.Services
{
    public class GameExclusionService
    {
        private readonly string _directoryPath;

        public GameExclusionService(string directoryPath)
        {
            _directoryPath = directoryPath;
        }

        public HashSet<uint> LoadExcludedGames(ulong steamId)
        {
            string filePath = GetFilePath(steamId);

            if (!File.Exists(filePath))
            {
                return new HashSet<uint>();
            }

            string json = File.ReadAllText(filePath);

            return JsonSerializer.Deserialize<HashSet<uint>>(json)
                ?? throw new InvalidDataException(
                    "Не удалось прочитать список исключённых игр.");
        }

        public HashSet<uint> SetExcluded(
            ulong steamId, uint appId, bool isExcluded)
        {
            HashSet<uint> excludedGames =
                LoadExcludedGames(steamId);

            if (isExcluded)
            {
                excludedGames.Add(appId);
            }
            else
            {
                excludedGames.Remove(appId);
            }

            SaveExcludedGames(steamId, excludedGames);

            return excludedGames;
        }

        private void SaveExcludedGames(
            ulong steamId, HashSet<uint> excludedGames)
        {
            Directory.CreateDirectory(_directoryPath);

            string filePath = GetFilePath(steamId);
            string tempPath = filePath + ".tmp";

            JsonSerializerOptions options = new()
            {
                WriteIndented = true
            };

            string json = JsonSerializer.Serialize(
                excludedGames.OrderBy(id => id).ToList(), options);

            File.WriteAllText(tempPath, json);
            File.Move(tempPath, filePath, true);
        }

        private string GetFilePath(ulong steamId)
        {
            return Path.Combine(
                _directoryPath, $"excluded-{steamId}.json");
        }
    }
}
