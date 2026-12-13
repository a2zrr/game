using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Microsoft.Xna.Framework;
using UniScape;
using UniScape.Data;
using UniScape.Map;
using Xunit;

// Seeing and catching the student
public class DetectionTests
{
    private static readonly List<Rectangle> NoWalls = new List<Rectangle>();
    private const float Frame = 1f / 60;

    [Fact]
    public void A_point_straight_ahead_and_in_range_is_seen()
    {
        Assert.True(Watcher.CanSee(new Vector2(0, 0), 0, 220, MathHelper.ToRadians(15), new Vector2(200, 0), NoWalls));
    }

    [Fact]
    public void A_point_too_far_or_too_much_to_the_side_is_not_seen()
    {
        float half = MathHelper.ToRadians(15);
        Assert.False(Watcher.CanSee(Vector2.Zero, 0, 220, half, new Vector2(230, 0), NoWalls));     // beyond 220 px
        Assert.False(Watcher.CanSee(Vector2.Zero, 0, 220, half, new Vector2(100, 40), NoWalls));    // 21.8 degrees off
        Assert.True(Watcher.CanSee(Vector2.Zero, 0, 220, half, new Vector2(100, 25), NoWalls));     // 14 degrees off
        Assert.False(Watcher.CanSee(Vector2.Zero, 0, 220, half, new Vector2(-100, 0), NoWalls));    // behind
    }

    [Fact]
    public void Walls_hide_the_student()
    {
        var wall = new List<Rectangle> { new Rectangle(100, -20, 40, 40) };
        Assert.False(Watcher.CanSee(Vector2.Zero, 0, 220, MathHelper.ToRadians(15), new Vector2(200, 0), wall));
        Assert.True(Watcher.CanSee(Vector2.Zero, 0, 220, MathHelper.ToRadians(15), new Vector2(90, 0), wall)); // in front of the wall
    }

    [Fact]
    public void A_guard_catches_after_600_ms_in_its_light()
    {
        // Guard walking right along y 0, the student 100 px in front of the flashlight
        var guard = new Guard(new GuardRoute(0, 0, 400, 0));
        Vector2 inLight = guard.ConeTip() + new Vector2(100, 0);

        for (int i = 0; i < 33; i++) guard.Watch(inLight, NoWalls, Frame);   // 0.55 s
        Assert.False(guard.HasCaught);
        Assert.True(guard.SuspicionLevel > 0.9f);

        for (int i = 0; i < 4; i++) guard.Watch(inLight, NoWalls, Frame);    // past 0.6 s
        Assert.True(guard.HasCaught);
    }

    [Fact]
    public void Suspicion_goes_back_down_out_of_sight()
    {
        var guard = new Guard(new GuardRoute(0, 0, 400, 0));
        Vector2 inLight = guard.ConeTip() + new Vector2(100, 0);
        Vector2 hidden = guard.ConeTip() + new Vector2(-100, 0);

        for (int i = 0; i < 20; i++) guard.Watch(inLight, NoWalls, Frame);
        for (int i = 0; i < 20; i++) guard.Watch(hidden, NoWalls, Frame);
        Assert.Equal(0, guard.Suspicion, 3);

        // so two short looks don't add up to a catch
        for (int i = 0; i < 30; i++) guard.Watch(inLight, NoWalls, Frame);
        Assert.False(guard.HasCaught);
    }

    [Fact]
    public void A_suspicious_guard_stops_walking()
    {
        var guard = new Guard(new GuardRoute(0, 0, 400, 0));
        guard.Watch(guard.ConeTip() + new Vector2(100, 0), NoWalls, Frame);
        Vector2 before = guard.Position;
        guard.Update(1f);
        Assert.Equal(before, guard.Position);
    }

    [Fact]
    public void A_guard_catches_by_touching()
    {
        var guard = new Guard(new GuardRoute(0, 0, 400, 0), touchDistance: 25);
        Assert.True(guard.Touches(guard.Feet + new Vector2(0, 24)));
        Assert.False(guard.Touches(guard.Feet + new Vector2(0, 26)));
    }

    [Fact]
    public void A_camera_needs_a_full_second()
    {
        var camera = new SecurityCamera(new Placement("camera", 522, 50));
        Vector2 below = camera.ConeTip() + new Vector2(0, 150);

        for (int i = 0; i < 57; i++) camera.Watch(below, NoWalls, Frame);   // 0.95 s
        Assert.False(camera.HasCaught);
        for (int i = 0; i < 4; i++) camera.Watch(below, NoWalls, Frame);
        Assert.True(camera.HasCaught);
    }

    [Fact]
    public void The_camera_frame_follows_where_it_looks()
    {
        var camera = new SecurityCamera(new Placement("camera", 522, 50));
        Assert.Equal(new Rectangle(0, 0, 32, 32), camera.CurrentFrame());                 // looking down
        camera.Update(Constants.CameraSweepSeconds / 4);                                   // turned 45 degrees, down-left
        Assert.Equal(new Rectangle(32, 0, 32, 32), camera.CurrentFrame());
        camera.Update(Constants.CameraSweepSeconds / 2);                                   // the other side
        Assert.Equal(new Rectangle(64, 0, 32, 32), camera.CurrentFrame());
    }

    [Fact]
    public void The_game_xml_numbers_reach_the_guards_and_cameras()
    {
        GameRules rules = GameRules.From(GameSettingsReader.Read(RepoFiles.Xml("game.xml")));
        var session = new GameSession(rules, Building.FromFiles(rules.FloorFiles));
        Guard guard = session.Floor.Guards[0];
        Assert.Equal(220, guard.Vision.Range);
        Assert.Equal(30, guard.Vision.AngleDegrees);
        Assert.Equal(600, guard.Vision.SuspicionMilliseconds);
        Assert.Equal(25, guard.TouchDistance);
        Assert.Equal(1000, session.Floor.Cameras[0].Vision.SuspicionMilliseconds);
    }
}

// Items, doors, floors and the end of a game
public class SessionTests
{
    private const float Frame = 1f / 60;

    private static GameSession NewSession()
    {
        return new GameSession(GameRules.Default, Building.FromFiles(GameRules.Default.FloorFiles), new DateTime(2026, 12, 1, 10, 0, 0));
    }

    private static void Hold(GameSession session, Vector2 move, float seconds)
    {
        for (int i = 0; i < (int)MathF.Round(seconds * 60); i++) session.Update(move, Frame);
    }

    // Puts the student somewhere on the current floor
    private static void Put(GameSession session, float x, float y)
    {
        session.Player.MoveTo(new Vector2(x, y), session.Floor.Map.Obstacles);
    }

    [Fact]
    public void The_game_starts_upstairs_in_classroom_A()
    {
        GameSession session = NewSession();
        Assert.Equal(1, session.Floor.Map.Number);
        Assert.Equal(FirstFloorMap.PlayerStart, session.Player.Position);
        Assert.Equal(SessionState.Playing, session.State);
        Assert.Equal(0, session.Score);
        Assert.Equal(2, session.Floors.Count);
    }

    [Fact]
    public void The_floors_follow_the_order_of_game_xml()
    {
        GameSettings settings = GameSettingsReader.Read(RepoFiles.Xml("game.xml"));
        List<FloorMap> floors = Building.FromFiles(settings.FloorFiles);
        Assert.Equal(new[] { 1, 0 }, floors.Select(f => f.Number));
    }

    [Fact]
    public void The_stairs_stay_locked_without_the_key()
    {
        GameSession session = NewSession();
        Put(session, 1124, 437);
        Hold(session, new Vector2(0, 1), 0.4f);
        Assert.Equal(1, session.Floor.Map.Number);
        Assert.Contains("LOCKED", session.Message);
    }

    [Fact]
    public void The_key_opens_the_stairs_and_leads_to_the_ground_floor()
    {
        GameSession session = NewSession();
        Put(session, 1120, 134);
        Hold(session, new Vector2(0, -1), 0.3f);                  // onto the key of classroom C
        Assert.Equal(1, session.KeysHeld);
        Assert.Equal(GameSession.KeyPoints, session.Score);

        Put(session, 1124, 437);
        Hold(session, new Vector2(0, 1), 0.4f);
        Assert.Equal(0, session.Floor.Map.Number);
        Assert.Equal(0, session.KeysHeld);                        // the key stays in the stairs door
        Assert.True(session.Floors[0].StairsUnlocked);
        Assert.Equal(GameSession.KeyPoints + GameSession.NewFloorPoints, session.Score);
    }

    [Fact]
    public void The_stairs_of_the_ground_floor_go_back_up()
    {
        GameSession session = NewSession();
        session.TakeKey();
        Put(session, 1124, 437);
        Hold(session, new Vector2(0, 1), 0.3f);
        Assert.Equal(0, session.Floor.Map.Number);

        Hold(session, Vector2.Zero, 0.1f);
        Put(session, 1124, 437);
        Hold(session, new Vector2(0, 1), 0.3f);
        Assert.Equal(1, session.Floor.Map.Number);
        Assert.Equal(FirstFloorMap.StairsArrival.X, session.Player.Position.X, 1);
    }

    [Fact]
    public void The_exit_needs_the_key_of_the_ground_floor()
    {
        GameSession session = NewSession();
        session.TakeKey();
        Put(session, 1124, 437);
        Hold(session, new Vector2(0, 1), 0.3f);                   // down, the key is used

        Put(session, 600, 64);
        Hold(session, new Vector2(0, -1), 0.2f);
        Assert.Equal(SessionState.Playing, session.State);
        Assert.Contains("EXIT IS LOCKED", session.Message);

        session.TakeKey();
        Hold(session, Vector2.Zero, 0.1f);
        Hold(session, new Vector2(0, -1), 0.2f);
        Assert.Equal(SessionState.Escaped, session.State);
        Assert.True(session.Score >= GameSession.EscapePoints);
        Assert.Equal(GameResult.Escaped, session.ToPlayedGame().Result);
        Assert.Equal(0, session.ToPlayedGame().Floor);
    }

    [Fact]
    public void Coffee_gives_150_percent_speed_for_5_seconds()
    {
        GameSession session = NewSession();
        session.DrinkCoffee();
        Assert.Equal(1.5f, session.Player.SpeedFactor, 3);
        Assert.Equal(GameSession.CoffeePoints, session.Score);

        Hold(session, Vector2.Zero, 4.9f);
        Assert.Equal(1.5f, session.Player.SpeedFactor, 3);
        Hold(session, Vector2.Zero, 0.2f);
        Assert.Equal(1f, session.Player.SpeedFactor, 3);
        Assert.Equal(0, session.CoffeeLeft);
    }

    [Fact]
    public void A_boosted_student_walks_225_px_per_second()
    {
        var player = new Player(new Vector2(400, 300)) { SpeedFactor = 1.5f };
        for (int i = 0; i < 60; i++) player.Update(new Vector2(1, 0), Frame);
        Assert.Equal(400 + 225, player.Position.X, 1);
    }

    [Fact]
    public void An_item_is_picked_up_only_once()
    {
        GameSession session = NewSession();
        Item coffee = session.Floor.Items.OfType<Coffee>().Single();
        Assert.True(coffee.TryPickUp(coffee.Bounds, session));
        Assert.False(coffee.TryPickUp(coffee.Bounds, session));
        Assert.Equal(GameSession.CoffeePoints, session.Score);
    }

    [Fact]
    public void Walking_into_a_guard_ends_the_game()
    {
        GameSession session = NewSession();
        Guard guard = session.Floor.Guards[0];
        // feet on the guard's feet
        Put(session, guard.Feet.X - 20, guard.Feet.Y - 48);
        session.Update(Vector2.Zero, Frame);
        Assert.Equal(SessionState.Caught, session.State);
        Assert.Equal(GameResult.Caught, session.ToPlayedGame().Result);
        Assert.Equal(1, session.ToPlayedGame().Floor);
    }

    [Fact]
    public void Standing_in_a_flashlight_gets_the_student_caught()
    {
        GameSession session = NewSession();
        // the back row of classroom A, right below the aisle guard
        Put(session, 200, 304);
        Hold(session, Vector2.Zero, 3f);
        Assert.Equal(SessionState.Caught, session.State);
    }

    [Fact]
    public void A_game_stopped_half_way_is_a_quit()
    {
        GameSession session = NewSession();
        PlayedGame game = session.ToPlayedGame();
        Assert.Equal(GameResult.Quit, game.Result);
        Assert.Equal(new DateTime(2026, 12, 1, 10, 0, 0), game.Date);
    }

    [Fact]
    public void Nothing_moves_once_the_game_is_over()
    {
        GameSession session = NewSession();
        Put(session, 200, 304);
        Hold(session, Vector2.Zero, 3f);
        Vector2 position = session.Player.Position;
        float time = session.Time;
        Hold(session, new Vector2(1, 0), 1f);
        Assert.Equal(position, session.Player.Position);
        Assert.Equal(time, session.Time);
    }
}

// The whole game, played with the demo route
public class PlaythroughTests
{
    private static GameSession Play(IEnumerable<string> commands)
    {
        var session = new GameSession(GameRules.Default, Building.FromFiles(GameRules.Default.FloorFiles));
        ConsoleMode.Play(session, commands, TextWriter.Null);
        return session;
    }

    [Fact]
    public void The_demo_route_escapes_through_both_floors()
    {
        GameSession session = Play(DemoRoute.Commands);
        Assert.Equal(SessionState.Escaped, session.State);
        Assert.Contains(session.Events, e => e.Contains("drank the coffee"));
        Assert.Equal(2, session.Events.Count(e => e.Contains("picked up the key")));
        Assert.Contains(session.Events, e => e.Contains("took the stairs to the GROUND FLOOR"));
        Assert.True(session.Time < 60, $"time {session.Time}");
    }

    [Fact]
    public void The_demo_route_also_works_with_settings_read_from_game_xml()
    {
        GameRules rules = GameRules.From(GameSettingsReader.Read(RepoFiles.Xml("game.xml")));
        var session = new GameSession(rules, Building.FromFiles(rules.FloorFiles));
        ConsoleMode.Play(session, DemoRoute.Commands, TextWriter.Null);
        Assert.Equal(SessionState.Escaped, session.State);
    }

    // Real key presses are never exactly on time, each one can be a frame early or late.
    // The route has to survive that, otherwise the video recording would fail.
    [Theory]
    [InlineData(1)]
    [InlineData(2)]
    [InlineData(3)]
    [InlineData(4)]
    [InlineData(5)]
    [InlineData(6)]
    [InlineData(7)]
    [InlineData(8)]
    public void The_demo_route_survives_a_frame_of_timing_error(int seed)
    {
        var random = new Random(seed);
        var shaken = DemoRoute.Commands.Select(command =>
        {
            string[] parts = command.Split(' ');
            float seconds = float.Parse(parts[1], System.Globalization.CultureInfo.InvariantCulture);
            seconds += (random.Next(3) - 1) / 60f;
            return parts[0] + " " + seconds.ToString(System.Globalization.CultureInfo.InvariantCulture);
        });
        Assert.Equal(SessionState.Escaped, Play(shaken).State);
    }

    [Fact]
    public void The_console_version_prints_what_happens()
    {
        var session = new GameSession(GameRules.Default, Building.FromFiles(GameRules.Default.FloorFiles));
        var output = new StringWriter();
        ConsoleMode.Play(session, new[] { "q 0.4", "status", "bad command" }, output);
        string text = output.ToString();
        Assert.Contains("start on the FIRST FLOOR", text);
        Assert.Contains("pos=(40,220)", text);
        Assert.Contains("expected something like", text);
    }
}

// The second floor map
public class FirstFloorTests
{
    private static bool FeetInAnything(FloorMap floor, Vector2 position)
    {
        return floor.Obstacles.Any(o => Player.FeetTouch(position, o));
    }

    [Fact]
    public void The_student_starts_and_arrives_on_free_floor()
    {
        Assert.False(FeetInAnything(FirstFloorMap.Floor, FirstFloorMap.PlayerStart));
        Assert.False(FeetInAnything(FirstFloorMap.Floor, FirstFloorMap.StairsArrival));
        Assert.False(FeetInAnything(GroundFloorMap.Floor, GroundFloorMap.Floor.StairsArrival));
    }

    [Fact]
    public void Each_floor_has_one_key_one_coffee_and_its_way_out()
    {
        foreach (FloorMap floor in Building.AllFloors)
        {
            Assert.Single(floor.Items, i => i.Asset == "key");
            Assert.Single(floor.Items, i => i.Asset == "coffee");
            Assert.NotNull(floor.Stairs);
        }
        Assert.NotNull(GroundFloorMap.Floor.Exit);
        Assert.Null(FirstFloorMap.Floor.Exit);
    }

    [Fact]
    public void No_item_is_hidden_inside_furniture_or_walls()
    {
        foreach (FloorMap floor in Building.AllFloors)
        {
            foreach (Placement item in floor.Items)
            {
                Point size = MapCollisions.SizeOf(item.Asset);
                var bounds = new Rectangle(item.X, item.Y, size.X, size.Y);
                Assert.DoesNotContain(floor.Obstacles, o => o.Contains(bounds));
            }
        }
    }

    [Fact]
    public void The_cameras_hang_inside_a_wall_tile()
    {
        foreach (FloorMap floor in Building.AllFloors)
        {
            foreach (Placement placement in floor.Cameras)
            {
                Vector2 tip = new SecurityCamera(placement).ConeTip();
                Assert.Contains(floor.WallRectangles, w => w.Contains(tip));
            }
        }
    }

    [Fact]
    public void Every_image_of_both_floors_is_in_assets_xml()
    {
        var declared = AssetCatalogReader.Read(RepoFiles.Xml("assets.xml")).Select(a => a.Name).ToHashSet();
        Assert.All(GameData.UsedAssets(), asset => Assert.Contains(asset, declared));
    }

    [Fact]
    public void The_three_doors_of_the_first_floor_are_open()
    {
        foreach (int x in new[] { 200, 680, 1000 })
        {
            // walking down through each door from the classroom to the corridor
            var player = new Player(new Vector2(x, 300), FirstFloorMap.Floor.Obstacles);
            for (int i = 0; i < 60; i++) player.Update(new Vector2(0, 1), 1f / 60);
            Assert.True(player.Position.Y > 440, $"door at {x}: y = {player.Position.Y}");
        }
    }
}

// Loading the XML files when the game starts, and the HTML pages made with XSLT
public class GameDataTests
{
    [Fact]
    public void The_game_finds_and_checks_its_xml_files()
    {
        GameData data = GameData.Load(GameData.FindRepoFolder());
        Assert.True(data.SettingsFromXml);
        Assert.Equal(new[] { "floor_1.xml", "floor_0.xml" }, data.Rules.FloorFiles);
        Assert.Equal(150, data.Rules.CoffeeBoostPercent);
        Assert.Equal(5, data.Rules.CoffeeSeconds);
        Assert.NotEmpty(data.Assets);
        // the only note is about the speeds still being placeholders in game.xml
        Assert.Single(data.Problems);
        Assert.Contains("placeholder", data.Problems[0]);
    }

    [Fact]
    public void Placeholder_speeds_are_replaced_but_real_ones_are_used()
    {
        GameSettings s = GameSettingsReader.Read(RepoFiles.Xml("game.xml"));
        Assert.Equal(Constants.PlayerSpeed, GameRules.From(s).PlayerSpeed);
        Assert.Equal(200, GameRules.From(s with { PlayerSpeed = 200, GuardSpeed = 90 }).PlayerSpeed);
        Assert.Equal(90, GameRules.From(s with { PlayerSpeed = 200, GuardSpeed = 90 }).GuardSpeed);
    }

    [Fact]
    public void Missing_xml_files_give_the_default_settings()
    {
        GameData data = GameData.Load(Path.Combine(Path.GetTempPath(), "no_such_folder_uniscape"));
        Assert.False(data.SettingsFromXml);
        Assert.Equal(GameRules.Default.CoffeeSeconds, data.Rules.CoffeeSeconds);
    }

    private static Scoreboard SampleScores()
    {
        var board = new Scoreboard();
        board.Add("IMED", new PlayedGame { Date = new DateTime(2026, 12, 1, 10, 0, 0), Score = 3470, Result = GameResult.Escaped, Floor = 0 });
        board.Add("IMED", new PlayedGame { Date = new DateTime(2026, 12, 1, 10, 5, 0), Score = 0, Result = GameResult.Caught, Floor = 1 });
        board.Add("SARA", new PlayedGame { Date = new DateTime(2026, 12, 1, 11, 0, 0), Score = 1100, Result = GameResult.Caught, Floor = 0 });
        return board;
    }

    [Fact]
    public void The_scoreboard_sorts_everybody_by_score()
    {
        List<ScoreLine> top = SampleScores().Top(10);
        Assert.Equal(new[] { 3470, 1100, 0 }, top.Select(l => l.Game.Score));
        Assert.Equal("SARA", top[1].Player);
    }

    [Fact]
    public void The_player_page_lists_their_games()
    {
        string html = ReportWriter.PlayerPage(SampleScores().Book, "IMED");
        Assert.Contains("UniScape - player IMED", html);
        Assert.Contains("Games played: 2", html);
        Assert.Contains("best score:", html);
        Assert.Contains("3470", html);
        Assert.Contains("Caught", html);
        Assert.DoesNotContain("SARA", html);
    }

    [Fact]
    public void The_games_list_keeps_only_name_date_and_score()
    {
        string xml = ReportWriter.GamesList(SampleScores().Book);
        var document = new System.Xml.XmlDocument();
        document.LoadXml(xml);
        System.Xml.XmlNodeList games = document.SelectNodes("/playedGames/game");
        Assert.Equal(3, games.Count);
        Assert.Equal(new[] { "player", "date", "score" }, games[0].Attributes.Cast<System.Xml.XmlAttribute>().Select(a => a.Name));
    }

    [Fact]
    public void A_game_of_the_list_leads_back_to_its_player_page()
    {
        string list = ReportWriter.GamesList(SampleScores().Book);
        Assert.Equal("player_SARA.html", ReportWriter.FindPlayerPage(list, 1100, "2026-12-01T11:00:00"));
        Assert.Null(ReportWriter.FindPlayerPage(list, 42, "2026-12-01T11:00:00"));
    }

    [Fact]
    public void The_hi_scores_page_is_sorted()
    {
        string html = ReportWriter.HiScoresPage(ReportWriter.GamesList(SampleScores().Book));
        int best = html.IndexOf("3470", StringComparison.Ordinal);
        int second = html.IndexOf("1100", StringComparison.Ordinal);
        Assert.True(best > 0 && second > best);
        Assert.Contains("player_IMED.html", html);
    }

    [Fact]
    public void The_pages_are_written_as_html_files()
    {
        string folder = Path.Combine(Path.GetTempPath(), "uniscape_reports_test");
        List<string> files = ReportWriter.WriteAll(SampleScores().Book, folder);
        Assert.Equal(3, files.Count);
        Assert.All(files, f => Assert.EndsWith(".html", f));
        Assert.All(files, f => Assert.True(File.Exists(f)));
        string page = File.ReadAllText(Path.Combine(folder, "hiscores.html"));
        Assert.DoesNotContain("<?xml", page);
        Assert.Contains("charset=utf-8", page);
    }
}
