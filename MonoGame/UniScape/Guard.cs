using System;
using Microsoft.Xna.Framework;
using UniScape.Map;

namespace UniScape
{
    // A guard walking back and forth on a straight line, with a flashlight.
    // There's no detection yet: the guard just patrols and shows what it can see.
    public class Guard
    {
        private readonly Vector2 _start;
        private readonly Vector2 _end;
        private bool _goingToEnd = true;

        // Top-left corner of the sprite frame on screen
        public Vector2 Position { get; private set; }

        // Unit vector of where the guard is walking, the flashlight points the same way
        public Vector2 Direction { get; private set; }

        public Facing Facing => Player.FacingFor(Direction);

        public Guard(GuardRoute route)
        {
            _start = new Vector2(route.X, route.Y);
            _end = new Vector2(route.ToX, route.ToY);
            Position = _start;
            Direction = Vector2.Normalize(_end - _start);
        }

        public void Update(float seconds)
        {
            Vector2 target = _goingToEnd ? _end : _start;
            Vector2 toTarget = target - Position;
            float step = Constants.GuardSpeed * seconds;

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

        // Where the flashlight starts: the middle of the body, a bit forward
        public Vector2 ConeTip()
        {
            Vector2 middle = Position + new Vector2(Constants.GuardFrameWidth / 2f, Constants.GuardFrameHeight / 2f + 4);
            return middle + Direction * 8;
        }

        // Angle of the flashlight in radians, 0 is right and it goes clockwise since Y goes down
        public float ConeAngle()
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
