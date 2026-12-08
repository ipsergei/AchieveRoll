using System.Text.Json;
using AchieveRoll.Core.Models;

namespace AchieveRoll.Core.Services
{
    public class GameHistoryService
    {
        private readonly string _directoryPath;

        public GameHistoryService(string directoryPath)
        {
            _directoryPath = directoryPath;
        }

        public List<GameHistoryEntry> LoadHistory(ulong steamId)
        {
            string filePath = GetHistoryPath(steamId);

            if (!File.Exists(filePath))
            {
                return new List<GameHistoryEntry>();
            }

            string json = File.ReadAllText(filePath);

            List<GameHistoryEntry>? history =
                JsonSerializer.Deserialize<List<GameHistoryEntry>>(json);

            if (history == null || history.Any(entry => entry == null))
            {
                throw new InvalidDataException(
                    "Не удалось прочитать историю игр.");
            }

            return history;
        }

        public List<GameHistoryEntry> AddGame(
            ulong steamId, SteamGame game)
        {
            List<GameHistoryEntry> history = LoadHistory(steamId);

            history.RemoveAll(entry => entry.AppId == game.AppId);

            history.Insert(0, new GameHistoryEntry(
                game.AppId,
                game.Name,
                DateTimeOffset.Now));

            SaveHistory(steamId, history);

            return history;
        }

        public List<GameHistoryEntry> RemoveGame(ulong steamId, uint appId)
        {
            List<GameHistoryEntry> history = LoadHistory(steamId);

            history.RemoveAll(entry => entry.AppId == appId);

            SaveHistory(steamId, history);

            return history;
        }

        public List<GameHistoryEntry> ClearHistory(ulong steamId)
        {
            List<GameHistoryEntry> history = new();

            SaveHistory(steamId, history);

            return history;
        }

        private void SaveHistory(
            ulong steamId, List<GameHistoryEntry> history)
        {
            Directory.CreateDirectory(_directoryPath);

            string filePath = GetHistoryPath(steamId);
            string tempPath = filePath + ".tmp";

            JsonSerializerOptions options = new()
            {
                WriteIndented = true
            };

            string json = JsonSerializer.Serialize(history, options);

            File.WriteAllText(tempPath, json);
            File.Move(tempPath, filePath, true);
        }

        private string GetHistoryPath(ulong steamId)
        {
            return Path.Combine(
                _directoryPath, $"history-{steamId}.json");
        }
    }
}
