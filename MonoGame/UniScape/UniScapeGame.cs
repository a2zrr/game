using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Microsoft.Xna.Framework.Input;
using UniScape.Data;
using UniScape.Map;

namespace UniScape
{
    // The screens the game can show
    public enum Screen
    {
        Title,
        Playing,
        Paused,
        GameOver,
        HiScores,
    }

    // The window, the screens and the drawing. The rules of a game are in GameSession,
    // this class only reads the keyboard, hands the movement to the session and draws it.
    public class UniScapeGame : Game
    {
        private const int MaxNameLength = 10;

        // After being caught or escaping, the scene stays a moment before the results show up
        private const float ResultDelay = 1.2f;

        private readonly GraphicsDeviceManager _graphics;
        private SpriteBatch _spriteBatch;
        private TextureCache _textures;
        private PixelFont _font;
        private ConeRenderer _cones;
        private readonly Dictionary<FloorMap, MapRenderer> _maps = new Dictionary<FloorMap, MapRenderer>();

        private GameData _data;
        private readonly Scoreboard _scoreboard = new Scoreboard();
        private GameSession _session;
        private Screen _screen = Screen.Title;
        private string _name = "PLAYER";
        private float _screenTime;
        private string _reportInfo = "";

        private KeyboardState _previousKeys;

        // Only there when the game is started with --record, see FrameRecorder
        private readonly string _recordPath;
        private readonly string _ffmpegPath;
        private FrameRecorder _recorder;

        public UniScapeGame(string[] args = null)
        {
            args ??= Array.Empty<string>();
            int record = Array.IndexOf(args, "--record");
            if (record >= 0 && record + 1 < args.Length) _recordPath = args[record + 1];
            int ffmpeg = Array.IndexOf(args, "--ffmpeg");
            if (ffmpeg >= 0 && ffmpeg + 1 < args.Length) _ffmpegPath = args[ffmpeg + 1];

            _graphics = new GraphicsDeviceManager(this);
            _graphics.PreferredBackBufferWidth = Constants.ScreenWidth;
            _graphics.PreferredBackBufferHeight = Constants.ScreenHeight;
            Window.Title = "UniScape";
            IsMouseVisible = true;
        }

        protected override void Initialize()
        {
            // Reads and validates game.xml and assets.xml (read only)
            _data = GameData.Load();
            Window.TextInput += OnTextInput;
            base.Initialize(); // calls LoadContent()
        }

        protected override void LoadContent()
        {
            _spriteBatch = new SpriteBatch(GraphicsDevice);
            _textures = new TextureCache(GraphicsDevice);
            _font = new PixelFont(GraphicsDevice);
            _cones = new ConeRenderer(GraphicsDevice);
            foreach (FloorMap floor in Building.AllFloors)
            {
                _maps[floor] = new MapRenderer(_textures, floor);
            }
            if (_recordPath != null)
            {
                _recorder = FrameRecorder.Start(_recordPath, _ffmpegPath, Constants.ScreenWidth, Constants.ScreenHeight);
            }
        }

        protected override void Dispose(bool disposing)
        {
            // Closing the recorder lets ffmpeg finish the video file properly
            _recorder?.Dispose();
            _recorder = null;
            base.Dispose(disposing);
        }

        // Typing the name on the title screen. TextInput gives real characters,
        // so it works with any keyboard layout.
        private void OnTextInput(object sender, TextInputEventArgs e)
        {
            if (_screen != Screen.Title)
            {
                return;
            }
            if (e.Key == Keys.Back)
            {
                if (_name.Length > 0) _name = _name[..^1];
            }
            else if (char.IsLetterOrDigit(e.Character) && e.Character < 128 && _name.Length < MaxNameLength)
            {
                _name += char.ToUpperInvariant(e.Character);
            }
        }

        // Runs every frame before Draw
        protected override void Update(GameTime gameTime)
        {
            KeyboardState keys = Keyboard.GetState();

            // Time since the last frame in seconds, about 0.0167 at 60 FPS.
            // Multiplying the speed by it keeps the speed the same whatever the frame rate.
            float seconds = (float)gameTime.ElapsedGameTime.TotalSeconds;
            _screenTime += seconds;

            switch (_screen)
            {
                case Screen.Title:
                    if (Pressed(keys, Keys.Escape)) Exit();
                    else if (Pressed(keys, Keys.Enter) && _name.Length > 0) StartGame();
                    else if (Pressed(keys, Keys.Tab)) Show(Screen.HiScores);
                    break;

                case Screen.Playing:
                    if (Pressed(keys, Keys.Escape) || Pressed(keys, Keys.P))
                    {
                        Show(Screen.Paused);
                        break;
                    }
                    _session.Update(InputReader.ReadMove(keys), seconds);
                    if (_session.State != SessionState.Playing)
                    {
                        EndGame();
                    }
                    break;

                case Screen.Paused:
                    if (Pressed(keys, Keys.Enter) || Pressed(keys, Keys.P)) Show(Screen.Playing);
                    else if (Pressed(keys, Keys.Escape))
                    {
                        EndGame(); // counts as a game quit
                        Show(Screen.Title);
                    }
                    break;

                case Screen.GameOver:
                    if (_screenTime > ResultDelay)
                    {
                        if (Pressed(keys, Keys.Enter)) StartGame();
                        else if (Pressed(keys, Keys.Escape)) Show(Screen.Title);
                    }
                    break;

                case Screen.HiScores:
                    if (Pressed(keys, Keys.Escape) || Pressed(keys, Keys.Enter) || Pressed(keys, Keys.Tab)) Show(Screen.Title);
                    break;
            }

            _previousKeys = keys;
            base.Update(gameTime);
        }

        // True only on the frame the key goes down, so holding Enter doesn't fire twice
        private bool Pressed(KeyboardState keys, Keys key)
        {
            return keys.IsKeyDown(key) && !_previousKeys.IsKeyDown(key);
        }

        private void Show(Screen screen)
        {
            _screen = screen;
            _screenTime = 0;
        }

        private void StartGame()
        {
            _session = GameSession.New(_data.Rules);
            Show(Screen.Playing);
        }

        // Puts the game in the player's profile and rebuilds the HTML pages with XSLT
        private void EndGame()
        {
            _scoreboard.Add(_name, _session.ToPlayedGame());
            try
            {
                string folder = Path.Combine(AppContext.BaseDirectory, "Reports");
                ReportWriter.WriteAll(_scoreboard.Book, folder);
                _reportInfo = "PAGES: REPORTS/" + ReportWriter.PageName(_name).ToUpperInvariant() + " AND HISCORES.HTML";
            }
            catch (Exception e) when (e is IOException || e is UnauthorizedAccessException)
            {
                _reportInfo = "COULD NOT WRITE THE HTML PAGES";
            }
            Show(Screen.GameOver);
        }

        // Runs every frame after Update and draws everything from back to front
        protected override void Draw(GameTime gameTime)
        {
            GraphicsDevice.Clear(Color.Black);

            switch (_screen)
            {
                case Screen.Title:
                    DrawFloorOnly(FirstFloorMap.Floor);
                    DrawTitle();
                    break;
                case Screen.HiScores:
                    DrawFloorOnly(FirstFloorMap.Floor);
                    DrawHiScores();
                    break;
                case Screen.Playing:
                    DrawSession();
                    break;
                case Screen.Paused:
                    DrawSession();
                    DrawPaused();
                    break;
                case Screen.GameOver:
                    DrawSession();
                    if (_screenTime > ResultDelay) DrawResults();
                    break;
            }

            _recorder?.Capture(GraphicsDevice, gameTime.TotalGameTime.TotalSeconds);
            base.Draw(gameTime);
        }

        private void Begin()
        {
            // AlphaBlend goes with the premultiplied textures from TextureLoader
            _spriteBatch.Begin(SpriteSortMode.Deferred, BlendState.AlphaBlend, SamplerState.LinearClamp);
        }

        // The map behind the menus, darkened
        private void DrawFloorOnly(FloorMap floor)
        {
            Begin();
            _maps[floor].Draw(_spriteBatch);
            _font.FillRectangle(_spriteBatch, new Rectangle(0, 0, Constants.ScreenWidth, Constants.ScreenHeight), Color.Black * 0.6f);
            _spriteBatch.End();
        }

        private void DrawSession()
        {
            FloorState floor = _session.Floor;

            Begin();
            _maps[floor.Map].Draw(_spriteBatch);
            _spriteBatch.End();

            // Then the fields of view, cut by the walls. They're triangles, not sprites,
            // so they're drawn between two SpriteBatch passes. They light the floor
            // but stay under the people. They turn red as the watcher gets suspicious.
            foreach (SecurityCamera camera in floor.Cameras)
            {
                _cones.Draw(_textures.Get("fx_camera_cone"), camera.ConeTip(), camera.Angle, floor.Map.WallRectangles, Alert(camera));
            }
            foreach (Guard guard in floor.Guards)
            {
                _cones.Draw(_textures.Get("fx_flashlight_cone"), guard.ConeTip(), guard.ConeAngle(), floor.Map.WallRectangles, Alert(guard));
            }

            Begin();

            // Items bob up and down a little so they're easy to spot
            float bob = MathF.Round(MathF.Sin(_session.Time * 4) * 2);
            foreach (Item item in floor.Items.Where(i => !i.Taken))
            {
                _spriteBatch.Draw(_textures.Get(item.Asset), new Vector2(item.Placement.X, item.Placement.Y + bob), Color.White);
            }

            foreach (SecurityCamera camera in floor.Cameras)
            {
                _spriteBatch.Draw(_textures.Get("camera"), camera.Position, camera.CurrentFrame(), Color.White);
            }

            // Guards and the student sorted by their feet, whoever is lower on screen is in front.
            // Positions are rounded to whole pixels to keep the pixel art sharp,
            // otherwise something like x = 10.4 gets blurred by the linear filter.
            var people = new List<(float feet, Action draw)>();
            foreach (Guard guard in floor.Guards)
            {
                Guard g = guard;
                people.Add((g.Position.Y + Constants.GuardFrameHeight,
                    () => _spriteBatch.Draw(_textures.Get("guard"), Rounded(g.Position), Guard.FrameFor(g.Facing), Color.White)));
            }
            Player player = _session.Player;
            people.Add((player.Position.Y + Constants.PlayerFrameHeight,
                () => _spriteBatch.Draw(_textures.Get("player"), Rounded(player.Position), Player.FrameFor(player.Facing), Color.White)));
            foreach (var person in people.OrderBy(p => p.feet))
            {
                person.draw();
            }

            // A ? over a watcher that has noticed something, a ! when it's a catch
            foreach (Guard guard in floor.Guards)
            {
                DrawAlert(guard, guard.Position + new Vector2(Constants.GuardFrameWidth / 2f, -6));
            }
            foreach (SecurityCamera camera in floor.Cameras)
            {
                DrawAlert(camera, camera.Position + new Vector2(Constants.CameraFrameSize / 2f, -10));
            }

            DrawHud();

            // Fade in from black after taking the stairs
            float sinceChange = _session.Time - _session.FloorChangedAt;
            if (sinceChange < 0.6f)
            {
                _font.FillRectangle(_spriteBatch, new Rectangle(0, 0, Constants.ScreenWidth, Constants.ScreenHeight), Color.Black * (1 - sinceChange / 0.6f));
            }

            _spriteBatch.End();
        }

        private static float Alert(Watcher watcher)
        {
            return watcher.SuspicionLevel;
        }

        private void DrawAlert(Watcher watcher, Vector2 top)
        {
            if (watcher.Suspicion <= 0)
            {
                return;
            }
            bool caught = watcher.HasCaught || (_session.State == SessionState.Caught && watcher.Touches(_session.Player.Feet));
            string mark = caught ? "!" : "?";
            Color color = caught ? Color.Red : Color.Lerp(Color.Yellow, Color.OrangeRed, watcher.SuspicionLevel);
            int scale = 3;
            _font.DrawShadowed(_spriteBatch, mark, top - new Vector2(PixelFont.Measure(mark, scale) / 2f, PixelFont.GlyphHeight * scale + 6), scale, color);

            // A little bar that fills up, when it's full the student is caught
            var bar = new Rectangle((int)top.X - 14, (int)top.Y - 4, 28, 4);
            _font.FillRectangle(_spriteBatch, bar, Color.Black * 0.7f);
            _font.FillRectangle(_spriteBatch, new Rectangle(bar.X, bar.Y, (int)(bar.Width * watcher.SuspicionLevel), bar.Height), color);
        }

        private void DrawHud()
        {
            _font.FillRectangle(_spriteBatch, new Rectangle(0, 0, Constants.ScreenWidth, 30), Color.Black * 0.65f);

            int seconds = (int)_session.Time;
            string time = $"{seconds / 60}:{seconds % 60:00}";
            string key = _session.KeysHeld > 0 ? "YES" : "NO";
            string text = $"{_name}   {_session.Floor.Map.Name}   SCORE {_session.Score}   TIME {time}   KEY {key}";
            _font.Draw(_spriteBatch, text, new Vector2(12, 8), 2, Color.White);

            if (_session.CoffeeLeft > 0)
            {
                string coffee = $"COFFEE {_session.CoffeeLeft:0.0}";
                _font.Draw(_spriteBatch, coffee, new Vector2(Constants.ScreenWidth - 12 - PixelFont.Measure(coffee, 2), 8), 2, Color.Orange);
            }
            else
            {
                string help = "ESC: PAUSE";
                _font.Draw(_spriteBatch, help, new Vector2(Constants.ScreenWidth - 12 - PixelFont.Measure(help, 2), 8), 2, Color.Gray);
            }

            if (_session.MessageLeft > 0)
            {
                float alpha = MathF.Min(1, _session.MessageLeft / 0.5f);
                string message = _session.Message;
                int width = PixelFont.Measure(message, 3) + 32;
                var panel = new Rectangle((Constants.ScreenWidth - width) / 2, Constants.ScreenHeight - 70, width, 40);
                _font.FillRectangle(_spriteBatch, panel, Color.Black * (0.7f * alpha));
                _font.DrawCentered(_spriteBatch, message, panel.Y + 10, 3, Color.White * alpha);
            }
        }

        private void DrawTitle()
        {
            Begin();
            _font.DrawCentered(_spriteBatch, "UNISCAPE", 90, 12, Color.Gold);
            _font.DrawCentered(_spriteBatch, "LOCKED IN THE UNIVERSITY AT NIGHT. GET OUT WITHOUT BEING SEEN.", 200, 2, Color.White);

            bool blink = (int)(_screenTime * 2) % 2 == 0;
            _font.DrawCentered(_spriteBatch, "YOUR NAME: " + _name + (blink ? "_" : " "), 260, 4, Color.LightSkyBlue);

            _font.DrawCentered(_spriteBatch, "ENTER: NEW GAME     TAB: HI-SCORES     ESC: QUIT", 340, 3, Color.White);

            string[] help =
            {
                "MOVE WITH THE ARROWS OR Z Q S D",
                "STAY OUT OF THE FLASHLIGHTS AND THE CAMERA CONES",
                "A GUARD CATCHES YOU IF YOU GET TOO CLOSE",
                "THE KEY OF EACH FLOOR OPENS THE STAIRS, THEN THE EXIT",
                "THE COFFEE MAKES YOU FASTER FOR A FEW SECONDS",
            };
            for (int i = 0; i < help.Length; i++)
            {
                _font.DrawCentered(_spriteBatch, help[i], 420 + i * 30, 2, Color.LightGray);
            }

            string status = _data.SettingsFromXml ? "SETTINGS: GAME.XML (VALID)" : "SETTINGS: DEFAULT VALUES";
            _font.Draw(_spriteBatch, status, new Vector2(12, Constants.ScreenHeight - 26), 2, Color.Gray);
            _spriteBatch.End();
        }

        private void DrawHiScores()
        {
            Begin();
            _font.DrawCentered(_spriteBatch, "HI-SCORES", 80, 8, Color.Gold);
            DrawScoreTable(200, 10);
            _font.DrawCentered(_spriteBatch, "ESC: BACK", 640, 3, Color.White);
            _spriteBatch.End();
        }

        private void DrawScoreTable(int top, int count)
        {
            List<ScoreLine> lines = _scoreboard.Top(count);
            if (lines.Count == 0)
            {
                _font.DrawCentered(_spriteBatch, "NO GAMES PLAYED YET", top, 3, Color.LightGray);
                return;
            }
            for (int i = 0; i < lines.Count; i++)
            {
                PlayedGame g = lines[i].Game;
                string line = $"{i + 1,2}. {lines[i].Player,-10} {g.Score,6}  {g.Result,-7}  FLOOR {g.Floor}";
                _font.DrawCentered(_spriteBatch, line, top + i * 30, 3, i == 0 ? Color.Gold : Color.White);
            }
        }

        private void DrawPaused()
        {
            Begin();
            _font.FillRectangle(_spriteBatch, new Rectangle(0, 0, Constants.ScreenWidth, Constants.ScreenHeight), Color.Black * 0.6f);
            _font.DrawCentered(_spriteBatch, "PAUSED", 260, 8, Color.White);
            _font.DrawCentered(_spriteBatch, "ENTER: RESUME     ESC: QUIT TO MENU", 360, 3, Color.White);
            _spriteBatch.End();
        }

        private void DrawResults()
        {
            Begin();
            _font.FillRectangle(_spriteBatch, new Rectangle(0, 0, Constants.ScreenWidth, Constants.ScreenHeight), Color.Black * 0.75f);

            bool escaped = _session.State == SessionState.Escaped;
            _font.DrawCentered(_spriteBatch, escaped ? "YOU ESCAPED!" : "CAUGHT!", 60, 8, escaped ? Color.LightGreen : Color.Red);

            string reason = _session.CaughtBy switch
            {
                CaughtBy.GuardSaw => "A GUARD SAW YOU",
                CaughtBy.GuardTouched => "A GUARD GRABBED YOU",
                CaughtBy.Camera => "A CAMERA FILMED YOU",
                _ => escaped ? "YOU WALKED OUT OF THE EXIT DOORS" : "",
            };
            _font.DrawCentered(_spriteBatch, reason, 140, 3, Color.White);

            int seconds = (int)_session.Time;
            _font.DrawCentered(_spriteBatch, $"SCORE {_session.Score}     TIME {seconds / 60}:{seconds % 60:00}", 190, 4, Color.Gold);

            _font.DrawCentered(_spriteBatch, "BEST GAMES", 260, 3, Color.LightSkyBlue);
            DrawScoreTable(300, 5);

            _font.DrawCentered(_spriteBatch, _reportInfo, 480, 2, Color.Gray);
            _font.DrawCentered(_spriteBatch, "ENTER: PLAY AGAIN     ESC: MENU", 560, 3, Color.White);
            _spriteBatch.End();
        }

        private static Vector2 Rounded(Vector2 position)
        {
            return new Vector2(MathF.Round(position.X), MathF.Round(position.Y));
        }
    }
}
