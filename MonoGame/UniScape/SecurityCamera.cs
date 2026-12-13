using System;
using Microsoft.Xna.Framework;
using UniScape.Map;

namespace UniScape
{
    // A camera fixed on a wall. It looks down and slowly turns left and right.
    // It catches the student on its own (comment in game.xml), with a longer suspicion time
    // than the guards. It keeps turning even when it sees the student.
    public class SecurityCamera : Watcher
    {
        private float _time;

        // Top-left corner of the sprite frame on screen
        public Vector2 Position { get; }

        // Angle of the view cone in radians. Pi / 2 is straight down because Y goes down.
        public float Angle { get; private set; } = MathF.PI / 2;

        public SecurityCamera(Placement placement, VisionSettings vision = null)
            : base(vision ?? VisionSettings.CameraDefault)
        {
            Position = new Vector2(placement.X, placement.Y);
        }

        public override void Update(float seconds)
        {
            _time += seconds;

            // A sine wave gives a smooth back and forth: slows down at each side, fastest in the middle
            float turn = MathHelper.ToRadians(Constants.CameraTurnDegrees);
            Angle = MathF.PI / 2 + turn * MathF.Sin(MathHelper.TwoPi * _time / Constants.CameraSweepSeconds);
        }

        // The lens, at the bottom of the down frame
        public override Vector2 ConeTip()
        {
            return Position + new Vector2(Constants.CameraFrameSize / 2f, 24);
        }

        public override float ConeAngle()
        {
            return Angle;
        }

        // camera.png has 4 frames: down, left, right, up. It mostly looks down, and when
        // it's turned far to one side we show the frame looking that way.
        public Rectangle CurrentFrame()
        {
            float fromDown = Angle - MathF.PI / 2;
            Facing facing = Facing.Down;
            if (fromDown > MathHelper.ToRadians(30)) facing = Facing.Left;       // looking down-left
            else if (fromDown < -MathHelper.ToRadians(30)) facing = Facing.Right; // looking down-right
            return new Rectangle((int)facing * Constants.CameraFrameSize, 0, Constants.CameraFrameSize, Constants.CameraFrameSize);
        }

        // The down frame
        public static Rectangle Frame()
        {
            return new Rectangle(0, 0, Constants.CameraFrameSize, Constants.CameraFrameSize);
        }
    }
}
