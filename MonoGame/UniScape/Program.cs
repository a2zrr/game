using UniScape;

// With --console or --validate the game runs in text mode, see ConsoleMode
if (ConsoleMode.Handles(args))
{
    return ConsoleMode.Run(args);
}

using var game = new UniScapeGame(args);
game.Run();
return 0;
