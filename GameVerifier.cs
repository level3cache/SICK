using System.Collections.Concurrent;
using System.Security.Cryptography;
using SteamKit2;

namespace SteamIntegrityChecker;

public class GameVerifier(CheckerOptions options)
{
    private static readonly string DefaultSteamPath = SteamLibraryManager.DefaultSteamPath;
    public async Task VerifyAsync(GameInfo game)
    {
        var expectedFiles = GetExpectedFiles(game);
        var actualFiles = GetActualFiles(game.InstallPath);

        var missing = expectedFiles.Keys.Except(actualFiles, StringComparer.OrdinalIgnoreCase).ToList();
        var extra = actualFiles.Except(expectedFiles.Keys, StringComparer.OrdinalIgnoreCase).ToList();

        extra.Sort(StringComparer.OrdinalIgnoreCase);

        Report("Missing Files", missing, ConsoleColor.Red);
        Report("Extra Files", extra, ConsoleColor.Yellow);

        if (options.VerifyHashes)
        {
            Console.WriteLine("\n\x1B[3mVerifying integrity (SHA1)...\x1B[0m");
            var mismatched = await VerifyHashesAsync(game, expectedFiles);
            Report("Mismatched Hashes", mismatched.ToList(), ConsoleColor.Cyan);
        }
    }

    private async Task<ConcurrentBag<string>> VerifyHashesAsync(GameInfo game, Dictionary<string, byte[]> expectedFiles)
    {
        var mismatched = new ConcurrentBag<string>();
        var filesToProcess = expectedFiles.Where(kvp => File.Exists(Path.Combine(game.InstallPath, kvp.Key)));

        if (options.Multithreading)
            await Parallel.ForEachAsync(filesToProcess, async (pair, _) =>
            {
                if (!await IsFileValidAsync(Path.Combine(game.InstallPath, pair.Key), pair.Value))
                    mismatched.Add(pair.Key);
            });
        else
            foreach (var pair in filesToProcess)
                if (!await IsFileValidAsync(Path.Combine(game.InstallPath, pair.Key), pair.Value))
                    mismatched.Add(pair.Key);

        return mismatched;
    }

    private static async Task<bool> IsFileValidAsync(string path, byte[] expectedHash)
    {
        try
        {
            await using var stream = File.OpenRead(path);
            #pragma warning disable CA5350 // Do Not Use Weak Cryptographic Algorithms
            var actualHash = await SHA1.HashDataAsync(stream);
            #pragma warning restore CA5350 // Do Not Use Weak Cryptographic Algorithms
            return actualHash.SequenceEqual(expectedHash);
        }
        catch
        {
            return false;
        }
    }

    private static Dictionary<string, byte[]> GetExpectedFiles(GameInfo game)
    {
        var fileMap = new Dictionary<string, byte[]>(StringComparer.OrdinalIgnoreCase);
        foreach (var (depotId, manifestId) in game.Depots)
        {
            var path = Path.Combine(DefaultSteamPath, "depotcache", $"{depotId}_{manifestId}.manifest");
            if (!File.Exists(path))
            {
                Console.Out.WriteLine($"File {path} does not exist.");
                continue;
            }

            var manifest = DepotManifest.Deserialize(File.ReadAllBytes(path));
            foreach (var file in (manifest.Files ?? []).Where(f => f.TotalSize > 0))
            {
                var normalizedPath = file.FileName.Replace('\\', Path.DirectorySeparatorChar);
                fileMap[normalizedPath] = file.FileHash;
            }
        }

        return fileMap;
    }

    private static List<string> GetActualFiles(string path)
    {
        if (!Directory.Exists(path)) return [];
        return Directory.EnumerateFiles(path, "*", SearchOption.AllDirectories)
            .Select(f => Path.GetRelativePath(path, f))
            .ToList();
    }

    private static void Report(string title, List<string> files, ConsoleColor color)
    {
        Console.ForegroundColor = color;
        Console.WriteLine($"\n{title} ({files.Count}):");
        Console.ResetColor();

        
        if (files.Count == 0)
        {
            Console.ForegroundColor = ConsoleColor.White;
            Console.WriteLine("  No issues found.");
            Console.ResetColor();
        }
        else files.ToList().ForEach(f => Console.WriteLine($"  {f}"));
    }
}