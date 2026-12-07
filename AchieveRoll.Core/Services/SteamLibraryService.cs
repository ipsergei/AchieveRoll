using System.Text;
using ValveKeyValue;
using AchieveRoll.Core.Models;

namespace AchieveRoll.Core.Services
{
    public class SteamLibraryService
    {
        private const uint AppInfoVersion = 0x0756442A;
        private const int HashSize = 20;

        public List<SteamGame> LoadGames(string steamPath)
        {
            string cachePath = Path.Combine(steamPath, "appcache", "librarycache");
            string appInfoPath = Path.Combine(steamPath, "appcache", "appinfo");

            HashSet<uint> appIds = new();

            foreach (string directory in Directory.GetDirectories(cachePath))
            {
                if (uint.TryParse(Path.GetFileName(directory), out uint appId))
                {
                    appIds.Add(appId);
                }
            }

            string[] appInfoFiles = Directory.GetFiles(appInfoPath, "appinfo_*.vdf");

            if (appInfoFiles.Length == 0)
            {
                throw new FileNotFoundException("Файлы метаданных Steam не найдены.");
            }

            Dictionary<uint, SteamGame> games = new();

            foreach (string file in appInfoFiles)
            {
                ReadAppInfoFile(file, appIds, games);
            }

            return games.Values.OrderBy(game => game.Name).ToList();
        }

        private void ReadAppInfoFile(
            string filePath,
            HashSet<uint> appIds,
            Dictionary<uint, SteamGame> games)
        {
            using FileStream stream = new(
                filePath,
                FileMode.Open,
                FileAccess.Read,
                FileShare.ReadWrite | FileShare.Delete);

            using BinaryReader reader = new(stream);

            if (reader.ReadUInt32() != AppInfoVersion)
            {
                throw new InvalidDataException("Неизвестный формат метаданных Steam.");
            }

            // Пропускаем служебные поля заголовка.
            stream.Position = 16;

            uint appCount = reader.ReadUInt32();
            uint indexSize = reader.ReadUInt32();
            uint stringCount = reader.ReadUInt32();
            uint stringTableSize = reader.ReadUInt32();
            uint shardDataSize = reader.ReadUInt32();

            // Пропускаем контрольные суммы.
            stream.Position += 8;

            long indexStart = stream.Position;
            long stringTableStart = indexStart + indexSize;
            long dataStart = stringTableStart + stringTableSize;

            if (dataStart + shardDataSize > stream.Length)
            {
                throw new InvalidDataException("Повреждён файл метаданных Steam.");
            }

            stream.Position = stringTableStart;

            byte[] stringBytes = reader.ReadBytes(checked((int)stringTableSize));
            string[] keys = Encoding.UTF8.GetString(stringBytes).Split('\0');

            if (keys.Length < stringCount)
            {
                throw new InvalidDataException("Некорректная таблица строк Steam.");
            }

            Array.Resize(ref keys, checked((int)stringCount));

            KVSerializerOptions options = new()
            {
                StringTable = new StringTable(keys)
            };

            KVSerializer serializer =
                KVSerializer.Create(KVSerializationFormat.KeyValues1Binary);

            stream.Position = indexStart;

            for (int i = 0; i < appCount; i++)
            {
                if (stream.Position + 16 > stringTableStart)
                {
                    throw new InvalidDataException("Некорректный индекс Steam.");
                }

                uint appId = reader.ReadUInt32();
                uint dataOffset = reader.ReadUInt32();
                uint entrySize = reader.ReadUInt32();
                uint summarySize = reader.ReadUInt32();

                long nextEntry = stream.Position + summarySize;

                if (nextEntry > stringTableStart)
                {
                    throw new InvalidDataException("Некорректная запись Steam.");
                }

                if (appIds.Contains(appId) && entrySize > HashSize)
                {
                    if ((ulong)dataOffset + entrySize > shardDataSize)
                    {
                        throw new InvalidDataException("Некорректный размер записи Steam.");
                    }

                    stream.Position = dataStart + dataOffset + HashSize;

                    byte[] data = reader.ReadBytes(checked((int)entrySize - HashSize));

                    using MemoryStream dataStream = new(data);

                    KVDocument appData = serializer.Deserialize(dataStream, options);

                    if (appData.Root.TryGetValue("common", out KVObject? common) &&
                        common != null &&
                        common.TryGetValue("type", out KVObject? type) &&
                        common.TryGetValue("name", out KVObject? name))
                    {
                        string? gameType = (string)type;
                        string? gameName = (string)name;

                        if (string.Equals(gameType, "game", StringComparison.OrdinalIgnoreCase) &&
                            !string.IsNullOrWhiteSpace(gameName))
                        {
                            games[appId] = new SteamGame(appId, gameName);
                        }
                    }
                }

                stream.Position = nextEntry;
            }
        }
    }
}
