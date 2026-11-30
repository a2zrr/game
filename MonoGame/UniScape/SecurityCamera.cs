using System;
using Microsoft.Xna.Framework;
using UniScape.Map;

namespace UniScape
{
    // A camera fixed on a wall. It looks down and slowly turns left and right.
    // Like the guards, it doesn't detect anything yet, it only shows its field of view.
    public class SecurityCamera
    {
        private float _time;

        // Top-left corner of the sprite frame on screen
        public Vector2 Position { get; }

        // Angle of the view cone in radians. Pi / 2 is straight down because Y goes down.
        public float Angle { get; private set; } = MathF.PI / 2;

        public SecurityCamera(Placement placement)
        {
            Position = new Vector2(placement.X, placement.Y);
        }

        public void Update(float seconds)
        {
            _time += seconds;

            // A sine wave gives a smooth back and forth: slows down at each side, fastest in the middle
            float turn = MathHelper.ToRadians(Constants.CameraTurnDegrees);
            Angle = MathF.PI / 2 + turn * MathF.Sin(MathHelper.TwoPi * _time / Constants.CameraSweepSeconds);
        }

        // The lens, at the bottom of the down frame
        public Vector2 ConeTip()
        {
            return Position + new Vector2(Constants.CameraFrameSize / 2f, 24);
        }

        // The camera always looks down, so we keep the down frame
        public static Rectangle Frame()
        {
            return new Rectangle(0, 0, Constants.CameraFrameSize, Constants.CameraFrameSize);
        }
    }
}
