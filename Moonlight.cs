using System;
using System.Diagnostics;
using System.IO;
using System.Linq;

namespace MoonlightLauncher
{
    class Program
    {
        static void Main(string[] args)
        {
            Console.Title = "Moonlight Roblox Launcher v1.5.0";
            Console.ForegroundColor = ConsoleColor.Cyan;
            Console.WriteLine("==========================================");
            Console.WriteLine("      MOONLIGHT ROBLOX LAUNCHER v1.5      ");
            Console.WriteLine("==========================================");
            Console.ResetColor();

            while (true)
            {
                Console.WriteLine("\nChoose an option:");
                Console.WriteLine("1. Launch Roblox");
                Console.WriteLine("2. Open Roblox Versions Folder");
                Console.WriteLine("3. Check Roblox Installation Status");
                Console.WriteLine("4. Exit");
                Console.Write("\nEnter choice (1-4): ");

                string choice = Console.ReadLine();

                switch (choice)
                {
                    case "1":
                        LaunchRoblox();
                        break;
                    case "2":
                        OpenVersionsFolder();
                        break;
                    case "3":
                        CheckInstallation();
                        break;
                    case "4":
                        Console.WriteLine("Closing Moonlight...");
                        return;
                    default:
                        Console.ForegroundColor = ConsoleColor.Yellow;
                        Console.WriteLine("Invalid option. Please enter 1, 2, 3, or 4.");
                        Console.ResetColor();
                        break;
                }
            }
        }

        static string GetLatestRobloxExecutable()
        {
            string localAppData = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
            string versionsPath = Path.Combine(localAppData, "Roblox", "Versions");

            if (!Directory.Exists(versionsPath))
                return null;

            var versionDirs = Directory.GetDirectories(versionsPath, "version-*")
                                       .OrderByDescending(Directory.GetLastWriteTime);

            foreach (var dir in versionDirs)
            {
                string exePath = Path.Combine(dir, "RobloxPlayerBeta.exe");
                if (File.Exists(exePath))
                    return exePath;
            }

            return null;
        }

        static void LaunchRoblox()
        {
            Console.WriteLine("\nSearching for RobloxPlayerBeta.exe...");
            string exePath = GetLatestRobloxExecutable();

            if (exePath != null)
            {
                Console.ForegroundColor = ConsoleColor.Green;
                Console.WriteLine($"Found: {exePath}");
                Console.WriteLine("Launching Roblox...");
                Console.ResetColor();

                Process.Start(new ProcessStartInfo
                {
                    FileName = exePath,
                    UseShellExecute = true
                });
            }
            else
            {
                Console.ForegroundColor = ConsoleColor.Red;
                Console.WriteLine("Roblox installation not found in AppData\\Local\\Roblox\\Versions.");
                Console.ResetColor();
            }
        }

        static void OpenVersionsFolder()
        {
            string localAppData = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
            string versionsPath = Path.Combine(localAppData, "Roblox", "Versions");

            if (Directory.Exists(versionsPath))
            {
                Process.Start("explorer.exe", versionsPath);
                Console.WriteLine("Opened Roblox Versions folder.");
            }
            else
            {
                Console.WriteLine("Roblox Versions folder not found.");
            }
        }

        static void CheckInstallation()
        {
            string exePath = GetLatestRobloxExecutable();
            if (exePath != null)
            {
                Console.ForegroundColor = ConsoleColor.Green;
                Console.WriteLine($"\n[OK] Roblox is installed at:\n{exePath}");
            }
            else
            {
                Console.ForegroundColor = ConsoleColor.Red;
                Console.WriteLine("\n[MISSING] RobloxPlayerBeta.exe could not be found.");
            }
            Console.ResetColor();
        }
    }
}
