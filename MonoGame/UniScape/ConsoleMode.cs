using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using Microsoft.Xna.Framework;
using UniScape.Data;

namespace UniScape
{
    // The game without graphics, in the console. The PDF asks for a version like this where the
    // components and the basic actions work and print what happens. It uses the same classes
    // as the window version (GameSession, Player, Guard...), only the drawing is missing.
    //
    //   UniScape.exe --validate          checks every XML file of the repo against its schema
    //   UniScape.exe --console           plays in the console, one command per line
    //   UniScape.exe --console demo      plays the built-in demo route to the exit
    //   UniScape.exe --console <file>    plays the commands written in a text file
    //
    // A command is the keys to hold (z q s d, several together for a diagonal) and for how many
    // seconds, like "d 1.5" or "zd 0.4". "wait 2" waits, "status" prints the state, "quit" stops.
    public static class ConsoleMode
    {
        private const float Frame = 1f / 60;

        public static bool Handles(string[] args)
        {
            return args.Length > 0 && (args[0] == "--validate" || args[0] == "--console");
        }

        public static int Run(string[] args)
        {
            bool interactive = args[0] == "--console" && args.Length == 1;
            OpenConsole(interactive);

            if (args[0] == "--validate")
            {
                return Validate(GameData.FindRepoFolder());
            }

            GameData data = GameData.Load();
            Console.WriteLine("UniScape - console version");
            Console.WriteLine(data.SettingsFromXml ? "settings read from game.xml" : "default settings");
            foreach (string problem in data.Problems)
            {
                Console.WriteLine("  note: " + problem);
            }
            PrintRules(data.Rules);

            var session = GameSession.New(data.Rules);
            IEnumerable<string> commands;
            if (interactive)
            {
                Console.WriteLine("commands: <keys> <seconds> (keys among z q s d), wait <seconds>, status, quit");
                commands = ReadLines(Console.In);
            }
            else if (args[1] == "demo")
            {
                commands = DemoRoute.Commands;
            }
            else
            {
                commands = File.ReadAllLines(args[1]);
            }

            Play(session, commands, Console.Out, echo: !interactive);
            PrintEnd(session, Console.Out);
            return 0;
        }

        private static IEnumerable<string> ReadLines(TextReader reader)
        {
            string line;
            while ((line = reader.ReadLine()) != null)
            {
                yield return line;
            }
        }

        // Plays the commands and prints what happens. Also used by the tests.
        public static void Play(GameSession session, IEnumerable<string> commands, TextWriter output, bool echo = true)
        {
            int printed = 0;
            foreach (string raw in commands)
            {
                string line = raw.Split('#')[0].Trim().ToLowerInvariant();
                if (line.Length == 0) continue;
                if (line == "quit" || line == "exit") break;
                if (echo) output.WriteLine("> " + line);

                if (line == "status")
                {
                    output.WriteLine(Status(session));
                    continue;
                }

                string[] parts = line.Split(' ', StringSplitOptions.RemoveEmptyEntries);
                if (parts.Length != 2 || !float.TryParse(parts[1], NumberStyles.Float, CultureInfo.InvariantCulture, out float seconds))
                {
                    output.WriteLine("  ? expected something like: d 1.5");
                    continue;
                }

                Vector2 move = parts[0] == "wait" ? Vector2.Zero : MoveFor(parts[0]);
                Hold(session, move, seconds);

                // Print what happened during the command, then where everyone is
                for (; printed < session.Events.Count; printed++)
                {
                    output.WriteLine("  " + session.Events[printed]);
                }
                output.WriteLine("  " + Status(session));
                if (session.State != SessionState.Playing) break;
            }
        }

        // Holds the keys for that long, 60 frames per second like the real game
        public static void Hold(GameSession session, Vector2 move, float seconds)
        {
            int frames = (int)MathF.Round(seconds / Frame);
            for (int i = 0; i < frames && session.State == SessionState.Playing; i++)
            {
                session.Update(move, Frame);
            }
        }

        public static Vector2 MoveFor(string keys)
        {
            Vector2 move = Vector2.Zero;
            if (keys.Contains('q')) move.X -= 1;
            if (keys.Contains('d')) move.X += 1;
            if (keys.Contains('z')) move.Y -= 1;
            if (keys.Contains('s')) move.Y += 1;
            return move;
        }

        public static string Status(GameSession s)
        {
            string watchers = string.Join(" ", s.Floor.Watchers.Select(w => w is Guard g
                ? string.Format(CultureInfo.InvariantCulture, "guard({0:0},{1:0}) {2:0.00}", g.Position.X, g.Position.Y, w.SuspicionLevel)
                : string.Format(CultureInfo.InvariantCulture, "camera {0:0.00}", w.SuspicionLevel)));
            return string.Format(CultureInfo.InvariantCulture,
                "t={0:0.00} floor {1} pos=({2:0},{3:0}) keys={4} coffee={5:0.0} score={6} {7} [{8}]",
                s.Time, s.Floor.Map.Number, s.Player.Position.X, s.Player.Position.Y, s.KeysHeld, s.CoffeeLeft, s.Score, s.State, watchers);
        }

        private static void PrintRules(GameRules r)
        {
            Console.WriteLine(string.Format(CultureInfo.InvariantCulture,
                "floors: {0} | student {1} px/s, coffee {2}% for {3} s | guards {4} px/s, sight {5} px {6} deg {7} ms, touch {8} px | cameras {9} px {10} deg {11} ms",
                string.Join(", ", r.FloorFiles), r.PlayerSpeed, r.CoffeeBoostPercent, r.CoffeeSeconds, r.GuardSpeed,
                r.GuardVision.Range, r.GuardVision.AngleDegrees, r.GuardVision.SuspicionMilliseconds, r.TouchDistance,
                r.CameraVision.Range, r.CameraVision.AngleDegrees, r.CameraVision.SuspicionMilliseconds));
        }

        private static void PrintEnd(GameSession session, TextWriter output)
        {
            output.WriteLine($"game over: {session.State}, score {session.Score}");

            // The game as it would be saved in the profile, serialized with XmlSerializer
            var profile = new PlayerProfile { Name = "CONSOLE" };
            profile.Games.Add(session.ToPlayedGame());
            using var writer = new StringWriter();
            ProfileSerializer.Write(profile, writer);
            output.WriteLine(writer.ToString());
        }

        // Checks every XML file of the repo that has a schema and prints the result
        public static int Validate(string repo)
        {
            if (repo == null)
            {
                Console.WriteLine("xml and xsd folders not found");
                return 1;
            }
            var pairs = new[] { ("game.xml", "game.xsd"), ("assets.xml", "assets.xsd"), ("floor.xml", "floor.xsd") };
            int invalid = 0;
            foreach ((string xml, string xsd) in pairs)
            {
                List<string> errors = XmlValidator.Validate(Path.Combine(repo, "xml", xml), Path.Combine(repo, "xsd", xsd));
                Console.WriteLine(errors.Count == 0 ? $"{xml}: valid against {xsd}" : $"{xml}: NOT valid against {xsd}");
                foreach (string error in errors)
                {
                    Console.WriteLine("    " + error);
                }
                if (errors.Count > 0) invalid++;
            }
            return invalid;
        }

        // The game is a Windows program with no console of its own. When the output isn't
        // redirected to a file we borrow the console of the terminal that started it,
        // or open a new one to play in.
        private static void OpenConsole(bool interactive)
        {
            if (!OperatingSystem.IsWindows() || Console.IsOutputRedirected)
            {
                return;
            }
            if (interactive || !AttachConsole(-1))
            {
                AllocConsole();
            }
            Console.SetOut(new StreamWriter(Console.OpenStandardOutput()) { AutoFlush = true });
            Console.SetIn(new StreamReader(Console.OpenStandardInput()));
        }

        [DllImport("kernel32.dll")]
        private static extern bool AttachConsole(int processId);

        [DllImport("kernel32.dll")]
        private static extern bool AllocConsole();
    }
}
