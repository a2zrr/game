using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;

namespace UniScape
{
    // The student: position, facing and how they walk.
    // No drawing or keyboard code in here so it's easy to test.
    public class Player
    {
        // Max distance moved in one go. A long frame gets split into small steps so the student
        // can't skip over anything. The thinnest obstacle is the bin, 24 px wide.
        private const float MaxStepLength = 10f;

        // Rectangles the feet can't go into: walls and furniture, see MapCollisions.
        private IReadOnlyList<Rectangle> _obstacles;

        // Top-left corner of the sprite frame on screen
        public Vector2 Position { get; private set; }
        public Facing Facing { get; private set; } = Facing.Down;

        // Walking speed in pixels per second, without coffee
        public float Speed { get; }

        // 1 is the normal speed. The coffee sets it to coffeeBoost / 100 (1.5) for a few seconds.
        public float SpeedFactor { get; set; } = 1f;

        // The middle of the feet box, the point guards and cameras look for and the touch is measured from
        public Vector2 Feet => Position + new Vector2(
            Constants.PlayerFeetOffsetX + Constants.PlayerFeetWidth / 2f,
            Constants.PlayerFeetOffsetY + Constants.PlayerFeetHeight / 2f);

        // The feet box on screen, used to pick up items and to use the stairs and the exit
        public Rectangle FeetBox => new Rectangle(
            (int)MathF.Round(Position.X) + Constants.PlayerFeetOffsetX,
            (int)MathF.Round(Position.Y) + Constants.PlayerFeetOffsetY,
            Constants.PlayerFeetWidth, Constants.PlayerFeetHeight);

        // If no obstacles are given the student just walks freely
        public Player(Vector2 startPosition, IReadOnlyList<Rectangle> obstacles = null, float speed = Constants.PlayerSpeed)
        {
            Speed = speed;
            Position = startPosition;
            _obstacles = obstacles ?? Array.Empty<Rectangle>();
        }

        // move is the direction from the keyboard, like (1, 0) or (1, 1).
        // seconds is the time since the last frame.
        public void Update(Vector2 move, float seconds)
        {
            if (move == Vector2.Zero)
            {
                return; // not moving, keep facing the same way
            }

            Facing = FacingFor(move);

            // Normalize so going diagonally isn't faster than going straight
            move.Normalize();
            Vector2 step = move * Speed * SpeedFactor * seconds;

            int pieces = Math.Max(1, (int)MathF.Ceiling(step.Length() / MaxStepLength));
            for (int i = 0; i < pieces; i++)
            {
                MoveBy(step / pieces);
            }
        }

        // Puts the student somewhere else without walking, when they take the stairs
        public void MoveTo(Vector2 position, IReadOnlyList<Rectangle> obstacles)
        {
            Position = position;
            _obstacles = obstacles ?? Array.Empty<Rectangle>();
        }

        // Move on X first, then on Y. If something blocks one axis the other one still moves,
        // so the student slides along it instead of stopping dead.
        // Doing both axes at once could also let a diagonal step cut through a corner.
        private void MoveBy(Vector2 step)
        {
            float x = Position.X + step.X;
            foreach (Rectangle obstacle in _obstacles)
            {
                if (FeetTouch(new Vector2(x, Position.Y), obstacle))
                {
                    // Snap the feet against it on the side we came from
                    x = step.X > 0
                        ? obstacle.Left - Constants.PlayerFeetOffsetX - Constants.PlayerFeetWidth
                        : obstacle.Right - Constants.PlayerFeetOffsetX;
                }
            }

            float y = Position.Y + step.Y;
            foreach (Rectangle obstacle in _obstacles)
            {
                if (FeetTouch(new Vector2(x, y), obstacle))
                {
                    y = step.Y > 0
                        ? obstacle.Top - Constants.PlayerFeetOffsetY - Constants.PlayerFeetHeight
                        : obstacle.Bottom - Constants.PlayerFeetOffsetY;
                }
            }

            // Keep the whole sprite on screen
            x = Math.Clamp(x, 0, Constants.ScreenWidth - Constants.PlayerFrameWidth);
            y = Math.Clamp(y, 0, Constants.ScreenHeight - Constants.PlayerFrameHeight);
            Position = new Vector2(x, y);
        }

        // True if the feet overlap the obstacle when the frame is at position.
        // Just touching an edge doesn't count, that's what lets the student walk along things.
        public static bool FeetTouch(Vector2 position, Rectangle obstacle)
        {
            float left = position.X + Constants.PlayerFeetOffsetX;
            float top = position.Y + Constants.PlayerFeetOffsetY;
            float right = left + Constants.PlayerFeetWidth;
            float bottom = top + Constants.PlayerFeetHeight;
            return left < obstacle.Right && right > obstacle.Left && top < obstacle.Bottom && bottom > obstacle.Top;
        }

        // Face along the bigger axis of the movement, a perfect diagonal counts as left or right
        public static Facing FacingFor(Vector2 move)
        {
            if (Math.Abs(move.X) >= Math.Abs(move.Y))
            {
                return move.X < 0 ? Facing.Left : Facing.Right;
            }
            return move.Y < 0 ? Facing.Up : Facing.Down;
        }

        // The part of player.png to draw for a facing.
        // It's its own small method so we can add a walk animation later.
        public static Rectangle FrameFor(Facing facing)
        {
            return new Rectangle((int)facing * Constants.PlayerFrameWidth, 0,
                                 Constants.PlayerFrameWidth, Constants.PlayerFrameHeight);
        }
    }
}
