using System.Diagnostics.CodeAnalysis;
using System.Runtime.InteropServices;
using Gameloop.Vdf;
using Gameloop.Vdf.Linq;

namespace SteamIntegrityChecker;

public class SteamLibraryManager {
    public static string DefaultSteamPath
    {
        get
        {
            if (RuntimeInformation.IsOSPlatform(OSPlatform.Windows))
            {
                return @"C:\Program Files (x86)\Steam\";
            }

            if (RuntimeInformation.IsOSPlatform(OSPlatform.Linux))
            {
                var homeDir = Environment.GetEnvironmentVariable("HOME");
                if (homeDir != null)
                {
                    return Path.Combine(homeDir, ".local/share/Steam/");
                }
                throw new Exception("Cannot determine home directory.");
            }

            throw new PlatformNotSupportedException("Couldn't identify OS Platform");
        }
    }

    private readonly List<GameInfo> _games = [];

    public async Task InitializeAsync()
    {
        var libraryFoldersPath = Path.Combine(DefaultSteamPath, "steamapps", "libraryfolders.vdf");
        if (!File.Exists(libraryFoldersPath))
            throw new FileNotFoundException("Steam library configuration (libraryfolders.vdf) not found.");

        var vdfContent = await File.ReadAllTextAsync(libraryFoldersPath);
        var volRoot = VdfConvert.Deserialize(vdfContent);

        foreach (var drive in volRoot.Value.Children<VProperty>()) await ProcessDriveAsync(drive);

        _games.Sort((x, y) => string.Compare(x.Name, y.Name, StringComparison.OrdinalIgnoreCase));
    }

    private async Task ProcessDriveAsync(VProperty drive)
    {
        var drivePath = drive.Value["path"]?.ToString() ?? string.Empty;
        var apps = drive.Value["apps"]?.Children<VProperty>() ?? [];

        foreach (var app in apps)
        {
            var appId = app.Key;
            var manifestPath = Path.Combine(drivePath, "steamapps", $"appmanifest_{appId}.acf");

            try
            {
                if (!File.Exists(manifestPath)) continue;

                var vdfContent = await File.ReadAllTextAsync(manifestPath);
                var manifest = VdfConvert.Deserialize(vdfContent);
                _games.Add(MapManifestToGame(manifest, drivePath));
            }
            catch (Exception e)
            {
                Logger.Error($"Failed to process AppID {appId}: {e.Message}");
            }
        }
    }

    private static GameInfo MapManifestToGame(VProperty manifest, string drivePath)
    {
        var root = manifest.Value;
        var depots = new Dictionary<uint, ulong>();
        var installedDepots = root["InstalledDepots"]?.Children<VProperty>() ?? [];

        foreach (var depot in installedDepots)
            if (uint.TryParse(depot.Key, out var depotId) &&
                ulong.TryParse(depot.Value["manifest"]?.ToString(), out var manifestId))
                depots.Add(depotId, manifestId);

        return new GameInfo(
            root["name"]?.ToString() ?? "Unknown Game",
            Path.Combine(drivePath, "steamapps", "common", root["installdir"]?.ToString() ?? string.Empty),
            depots
        );
    }

    public void DisplayLibrary()
    {
        Console.WriteLine("\n--- Installed Games ---");
        for (var i = 0; i < _games.Count; i++) Console.WriteLine($"[{i + 1,2}] {_games[i].Name}");
    }

    public bool TrySelectGame([NotNullWhen(true)] out GameInfo? game)
    {
        game = null;
        while (true)
        {
            Console.Write("\nEnter ID (or 'q' to quit): ");
            var input = Console.ReadLine()?.Trim().ToLowerInvariant() ?? "";

            if (string.Equals(input, "q", StringComparison.OrdinalIgnoreCase)) return false;

            if (int.TryParse(input, out var index) && index > 0 && index <= _games.Count)
            {
                game = _games[index - 1];
                Logger.Highlight($"Selected: {game.Name}");
                return true;
            }

            Logger.Warn("Invalid selection.");
        }
    }
}