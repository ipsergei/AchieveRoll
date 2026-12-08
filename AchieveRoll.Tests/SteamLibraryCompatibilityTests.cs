using System.Text;
using AchieveRoll.Core.Models;
using AchieveRoll.Core.Services;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace AchieveRoll.Tests
{
    [TestClass]
    public class SteamLibraryCompatibilityTests
    {
        private string _tempPath = null!;

        [TestInitialize]
        public void Setup()
        {
            _tempPath = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString());
            Directory.CreateDirectory(Path.Combine(_tempPath, "appcache", "librarycache"));
        }

        [TestCleanup]
        public void Cleanup()
        {
            Directory.Delete(_tempPath, true);
        }

        [TestMethod]
        public void OldFormatLoadsGames()
        {
            CreateCachedApp(10);
            CreateCachedApp(20);
            CreateCachedApp(30);

            WriteLegacyFile();

            SteamLibraryService service = new();
            List<SteamGame> games = service.LoadGames(_tempPath);

            Assert.AreEqual(2, games.Count);
            Assert.AreEqual(30u, games[0].AppId);
            Assert.AreEqual("Alpha", games[0].Name);
            Assert.AreEqual(10u, games[1].AppId);
            Assert.AreEqual("Zulu", games[1].Name);
        }

        [TestMethod]
        public void NewFormatLoadsGames()
        {
            CreateCachedApp(10);
            WriteShardFile();

            SteamLibraryService service = new();
            List<SteamGame> games = service.LoadGames(_tempPath);

            Assert.AreEqual(1, games.Count);
            Assert.AreEqual(10u, games[0].AppId);
            Assert.AreEqual("New format", games[0].Name);
        }

        [TestMethod]
        public void NewFormatIsPreferred()
        {
            CreateCachedApp(10);
            WriteLegacyFile();
            WriteShardFile();

            SteamLibraryService service = new();
            List<SteamGame> games = service.LoadGames(_tempPath);

            Assert.AreEqual(1, games.Count);
            Assert.AreEqual("New format", games[0].Name);
        }

        [TestMethod]
        public void EmptyNewFolderUsesOldFormat()
        {
            CreateCachedApp(10);
            Directory.CreateDirectory(Path.Combine(_tempPath, "appcache", "appinfo"));
            WriteLegacyFile();

            SteamLibraryService service = new();
            List<SteamGame> games = service.LoadGames(_tempPath);

            Assert.AreEqual(1, games.Count);
            Assert.AreEqual("Zulu", games[0].Name);
        }

        [TestMethod]
        public void MissingMetadataThrowsException()
        {
            SteamLibraryService service = new();

            Assert.ThrowsExactly<FileNotFoundException>(
                () => service.LoadGames(_tempPath));
        }

        private void CreateCachedApp(uint appId)
        {
            Directory.CreateDirectory(Path.Combine(
                _tempPath, "appcache", "librarycache", appId.ToString()));
        }

        private void WriteLegacyFile()
        {
            string path = Path.Combine(_tempPath, "appcache", "appinfo.vdf");

            using BinaryWriter writer = new(File.Create(path));

            writer.Write(0x07564429u);
            writer.Write(1u);
            writer.Write(0L);

            WriteLegacyEntry(writer, 10, "game", "Zulu");
            WriteLegacyEntry(writer, 20, "tool", "Tool");
            WriteLegacyEntry(writer, 30, "Game", "Alpha");
            WriteLegacyEntry(writer, 40, "game", "Not cached");
            writer.Write(0u);

            long stringTableStart = writer.BaseStream.Position;
            writer.Write(4u);
            writer.Write(GetStringTable());

            writer.BaseStream.Position = 8;
            writer.Write(stringTableStart);
        }

        private void WriteLegacyEntry(
            BinaryWriter writer, uint appId, string type, string name)
        {
            byte[] data = CreateAppData(type, name);

            writer.Write(appId);
            writer.Write((uint)(60 + data.Length));
            writer.Write(new byte[60]);
            writer.Write(data);
        }

        private void WriteShardFile()
        {
            string directory = Path.Combine(_tempPath, "appcache", "appinfo");
            Directory.CreateDirectory(directory);

            byte[] keys = GetStringTable();
            byte[] data = CreateAppData("game", "New format");

            using BinaryWriter writer = new(
                File.Create(Path.Combine(directory, "appinfo_00.vdf")));

            writer.Write(0x0756442Au);
            writer.Write(1u);
            writer.Write(0u);
            writer.Write(256u);
            writer.Write(1u);
            writer.Write(80u);
            writer.Write(4u);
            writer.Write((uint)keys.Length);
            writer.Write((uint)(20 + data.Length));
            writer.Write(0u);
            writer.Write(0u);

            writer.Write(10u);
            writer.Write(0u);
            writer.Write((uint)(20 + data.Length));
            writer.Write(64u);
            writer.Write(new byte[64]);

            writer.Write(keys);
            writer.Write(new byte[20]);
            writer.Write(data);
        }

        private byte[] GetStringTable()
        {
            return Encoding.UTF8.GetBytes("appinfo\0common\0type\0name\0");
        }

        private byte[] CreateAppData(string type, string name)
        {
            using MemoryStream stream = new();
            using BinaryWriter writer = new(stream);

            writer.Write((byte)0);
            writer.Write(0);
            writer.Write((byte)0);
            writer.Write(1);

            writer.Write((byte)1);
            writer.Write(2);
            writer.Write(Encoding.UTF8.GetBytes(type + "\0"));

            writer.Write((byte)1);
            writer.Write(3);
            writer.Write(Encoding.UTF8.GetBytes(name + "\0"));

            writer.Write((byte)8);
            writer.Write((byte)8);
            writer.Write((byte)8);
            writer.Flush();

            return stream.ToArray();
        }
    }
}
