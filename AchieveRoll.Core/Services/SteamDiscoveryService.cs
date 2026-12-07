using System.Diagnostics;
using Microsoft.Win32;
using AchieveRoll.Core.Models;

namespace AchieveRoll.Core.Services
{
    public class SteamDiscoveryService
    {
        private const ulong SteamIdBase = 76561197960265728UL;

        public SteamInfo? FindSteam()
        {
            if (!OperatingSystem.IsWindows())
            {
                return null;
            }

            using RegistryKey? steamKey =
                Registry.CurrentUser.OpenSubKey(@"Software\Valve\Steam");

            if (steamKey == null)
            {
                return null;
            }

            if (steamKey.GetValue("SteamPath") is not string steamPath ||
                string.IsNullOrWhiteSpace(steamPath))
            {
                return null;
            }

            if (!File.Exists(Path.Combine(steamPath, "steam.exe")))
            {
                return null;
            }

            Process[] processes = Process.GetProcessesByName("steam");
            bool isRunning = processes.Length > 0;

            foreach (Process process in processes)
            {
                process.Dispose();
            }

            if (!isRunning)
            {
                return null;
            }

            using RegistryKey? activeProcessKey =
                steamKey.OpenSubKey("ActiveProcess");

            if (activeProcessKey?.GetValue("ActiveUser") is not int accountId ||
                accountId == 0)
            {
                return null;
            }

            ulong steamId = SteamIdBase + unchecked((uint)accountId);

            return new SteamInfo(steamPath, steamId);
        }
    }
}
