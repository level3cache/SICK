using System.Text;

namespace SteamIntegrityChecker;

public record GameInfo(string Name, string InstallPath, Dictionary<uint, ulong> Depots);

public record CheckerOptions(bool VerifyHashes, bool Multithreading);

internal static class Program
{
    private static async Task Main(string[] args)
    {
        var options = new CheckerOptions(
            args.Contains("--verifyHashes"),
            args.Contains("--multithreading")
        );

        Console.OutputEncoding = Encoding.UTF8;
        var manager = new SteamLibraryManager();

        try
        {
            await manager.InitializeAsync();
            manager.DisplayLibrary();

            if (manager.TrySelectGame(out var selectedGame))
            {
                var verifier = new GameVerifier(options);
                await verifier.VerifyAsync(selectedGame);
            }
        }
        catch (Exception e)
        {
            Logger.Error($"[CRITICAL] {e.Message}");
        }
        finally
        {
            Console.WriteLine("\nPress any key to exit...");
            Console.ReadKey();
        }
    }
}