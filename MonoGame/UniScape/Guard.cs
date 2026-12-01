using System;
using Microsoft.Xna.Framework;
using UniScape.Map;

namespace UniScape
{
    // A guard walking back and forth on a straight line with a flashlight.
    // What it sees is its flashlight cone (see Watcher). When it notices the student it stops
    // to look, and walks on once it has calmed down. Getting too close is also a catch.
    public class Guard : Watcher
    {
        private readonly Vector2 _start;
        private readonly Vector2 _end;
        private readonly float _speed;
        private bool _goingToEnd = true;

        // Top-left corner of the sprite frame on screen
        public Vector2 Position { get; private set; }

        // Unit vector of where the guard is walking, the flashlight points the same way
        public Vector2 Direction { get; private set; }

        public Facing Facing => Player.FacingFor(Direction);

        // Closer than this (touchDistance in game.xml, in pixels) and the student is caught
        public float TouchDistance { get; }

        public Guard(GuardRoute route, VisionSettings vision = null, float touchDistance = 25, float speed = Constants.GuardSpeed)
            : base(vision ?? VisionSettings.GuardDefault)
        {
            _start = new Vector2(route.X, route.Y);
            _end = new Vector2(route.ToX, route.ToY);
            _speed = speed;
            TouchDistance = touchDistance;
            Position = _start;
            Direction = Vector2.Normalize(_end - _start);
        }

        public override void Update(float seconds)
        {
            // Something caught its eye: it stands still and keeps looking that way
            if (Suspicion > 0)
            {
                return;
            }

            Vector2 target = _goingToEnd ? _end : _start;
            Vector2 toTarget = target - Position;
            float step = _speed * seconds;

            if (toTarget.Length() <= step)
            {
                // Reached the end of the line, turn around. The bit of distance left over
                // is dropped, at 80 px/s that's less than 1.5 px per frame.
                Position = target;
                _goingToEnd = !_goingToEnd;
                Direction = -Direction;
            }
            else
            {
                Direction = Vector2.Normalize(toTarget);
                Position += Direction * step;
            }
        }

        // The middle of the guard's feet, compared with the student's feet for the touch
        public Vector2 Feet => Position + new Vector2(Constants.GuardFrameWidth / 2f, Constants.GuardFrameHeight - 6);

        public override bool Touches(Vector2 playerFeet)
        {
            return Vector2.Distance(Feet, playerFeet) <= TouchDistance;
        }

        // Where the flashlight starts: the middle of the body, a bit forward
        public override Vector2 ConeTip()
        {
            Vector2 middle = Position + new Vector2(Constants.GuardFrameWidth / 2f, Constants.GuardFrameHeight / 2f + 4);
            return middle + Direction * 8;
        }

        // Angle of the flashlight in radians, 0 is right and it goes clockwise since Y goes down
        public override float ConeAngle()
        {
            return MathF.Atan2(Direction.Y, Direction.X);
        }

        public static Rectangle FrameFor(Facing facing)
        {
            return new Rectangle((int)facing * Constants.GuardFrameWidth, 0,
                                 Constants.GuardFrameWidth, Constants.GuardFrameHeight);
        }
    }
}
