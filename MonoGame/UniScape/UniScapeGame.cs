using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Microsoft.Xna.Framework.Input;
using UniScape.Map;

namespace UniScape
{
    // The ground floor with the student walking around on it.
    // Walls and every object on the map block the student.
    // Guards patrol and the camera turns, both show their field of view, but nothing
    // happens yet if they see the student.
    public class UniScapeGame : Game
    {
        private readonly GraphicsDeviceManager _graphics;
        private SpriteBatch _spriteBatch;
        private MapRenderer _map;

        private Texture2D _playerTexture;
        private Player _player;

        private Texture2D _guardTexture;
        private Texture2D _flashlightTexture;
        private readonly List<Guard> _guards = new List<Guard>();

        private Texture2D _cameraTexture;
        private Texture2D _cameraConeTexture;
        private readonly List<SecurityCamera> _cameras = new List<SecurityCamera>();

        // The cone images point right with their tip in the middle of the left edge.
        // Their length and angle already match the 220 px range and 30 degrees of game.xml.
        private ConeRenderer _cones;

        public UniScapeGame()
        {
            _graphics = new GraphicsDeviceManager(this);
            _graphics.PreferredBackBufferWidth = Constants.ScreenWidth;
            _graphics.PreferredBackBufferHeight = Constants.ScreenHeight;
            Window.Title = "UniScape";
            IsMouseVisible = true;
        }

        protected override void Initialize()
        {
            _player = new Player(GroundFloorMap.PlayerStart, MapCollisions.GroundFloor);
            foreach (GuardRoute route in GroundFloorMap.Guards)
            {
                _guards.Add(new Guard(route));
            }
            foreach (Placement camera in GroundFloorMap.Cameras)
            {
                _cameras.Add(new SecurityCamera(camera));
            }
            base.Initialize(); // calls LoadContent()
        }

        protected override void LoadContent()
        {
            _spriteBatch = new SpriteBatch(GraphicsDevice);
            _map = new MapRenderer(GraphicsDevice);
            _playerTexture = TextureLoader.Load(GraphicsDevice, "player.png");
            _guardTexture = TextureLoader.Load(GraphicsDevice, "guard.png");
            _flashlightTexture = TextureLoader.Load(GraphicsDevice, "fx_flashlight_cone.png");
            _cameraTexture = TextureLoader.Load(GraphicsDevice, "camera.png");
            _cameraConeTexture = TextureLoader.Load(GraphicsDevice, "fx_camera_cone.png");
            _cones = new ConeRenderer(GraphicsDevice);
        }

        // Runs every frame before Draw, reads the keyboard and moves everyone
        protected override void Update(GameTime gameTime)
        {
            KeyboardState keys = Keyboard.GetState();
            if (keys.IsKeyDown(Keys.Escape))
            {
                Exit();
            }

            // Time since the last frame in seconds, about 0.0167 at 60 FPS.
            // Multiplying the speed by it keeps the speed the same whatever the frame rate.
            float seconds = (float)gameTime.ElapsedGameTime.TotalSeconds;
            _player.Update(InputReader.ReadMove(keys), seconds);

            foreach (Guard guard in _guards)
            {
                guard.Update(seconds);
            }
            foreach (SecurityCamera camera in _cameras)
            {
                camera.Update(seconds);
            }

            base.Update(gameTime);
        }

        // Runs every frame after Update and draws everything from back to front
        protected override void Draw(GameTime gameTime)
        {
            GraphicsDevice.Clear(Color.Black);

            // AlphaBlend goes with the premultiplied textures from TextureLoader
            _spriteBatch.Begin(SpriteSortMode.Deferred, BlendState.AlphaBlend, SamplerState.LinearClamp);

            // Map first
            _map.Draw(_spriteBatch);
            _spriteBatch.End();

            // Then the fields of view, cut by the walls. They're triangles, not sprites,
            // so they're drawn between two SpriteBatch passes. They light the floor
            // but stay under the people.
            foreach (SecurityCamera camera in _cameras)
            {
                _cones.Draw(_cameraConeTexture, camera.ConeTip(), camera.Angle, WallCollisions.GroundFloor);
            }
            foreach (Guard guard in _guards)
            {
                _cones.Draw(_flashlightTexture, guard.ConeTip(), guard.ConeAngle(), WallCollisions.GroundFloor);
            }

            _spriteBatch.Begin(SpriteSortMode.Deferred, BlendState.AlphaBlend, SamplerState.LinearClamp);
            foreach (SecurityCamera camera in _cameras)
            {
                _spriteBatch.Draw(_cameraTexture, camera.Position, SecurityCamera.Frame(), Color.White);
            }
            foreach (Guard guard in _guards)
            {
                _spriteBatch.Draw(_guardTexture, Rounded(guard.Position), Guard.FrameFor(guard.Facing), Color.White);
            }

            // The student last, so they're always on top.
            // The position is rounded to whole pixels to keep the pixel art sharp,
            // otherwise something like x = 10.4 gets blurred by the linear filter.
            _spriteBatch.Draw(_playerTexture, Rounded(_player.Position), Player.FrameFor(_player.Facing), Color.White);

            _spriteBatch.End();
            base.Draw(gameTime);
        }

        private static Vector2 Rounded(Vector2 position)
        {
            return new Vector2(System.MathF.Round(position.X), System.MathF.Round(position.Y));
        }
    }
}
