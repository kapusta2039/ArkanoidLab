namespace ArkanoidLab;

internal static class Program
{
    [STAThread]
    private static void Main()
    {
        using var game = new ArkanoidGame();
        game.Run();
    }
}
