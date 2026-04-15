namespace SteamIntegrityChecker;

public static class Logger
{
    public static void Warn(string msg)
    {
        Log(msg, ConsoleColor.Yellow);
    }

    public static void Error(string msg)
    {
        Log(msg, ConsoleColor.Red);
    }

    public static void Highlight(string msg)
    {
        Log(msg, ConsoleColor.Magenta);
    }

    private static void Log(string msg, ConsoleColor c)
    {
        Console.ForegroundColor = c;
        Console.WriteLine(msg);
        Console.ResetColor();
    }
}