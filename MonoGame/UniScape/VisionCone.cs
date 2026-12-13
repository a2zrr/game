using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;

namespace UniScape
{
    // The shape of a view cone once walls are taken into account.
    // We shoot a fan of rays from the tip and stop each one at the first wall it meets,
    // the end points of the rays give the outline of what is lit.
    public static class VisionCone
    {
        // More rays = smoother edges where the light hits a wall corner
        public const int Rays = 48;

        // A bit wider than the cone images (about 17 degrees each side) so they're fully covered
        public static readonly float HalfAngle = MathHelper.ToRadians(22);

        // End point of each ray, from one side of the cone to the other.
        // length is how far the cone goes straight ahead, the image width.
        public static Vector2[] Outline(Vector2 tip, float angle, float length, IReadOnlyList<Rectangle> walls)
        {
            List<Rectangle> blocking = BlockingWalls(tip, walls);
            var points = new Vector2[Rays + 1];
            for (int i = 0; i <= Rays; i++)
            {
                float offset = -HalfAngle + 2 * HalfAngle * i / Rays;
                var direction = new Vector2(MathF.Cos(angle + offset), MathF.Sin(angle + offset));

                // Side rays go a bit further so the fan reaches the far edge of the image
                float max = length / MathF.Cos(offset);
                points[i] = tip + direction * RayDistance(tip, direction, max, blocking);
            }
            return points;
        }

        // A camera is mounted on a wall face, so its tip is inside a wall tile.
        // Its light goes over that wall, so we drop every tile of that wall row.
        // A guard's tip is never inside a wall, so for guards nothing is dropped.
        public static List<Rectangle> BlockingWalls(Vector2 tip, IReadOnlyList<Rectangle> walls)
        {
            Rectangle? mount = null;
            foreach (Rectangle wall in walls)
            {
                if (Inside(tip, wall))
                {
                    mount = wall;
                    break;
                }
            }

            var blocking = new List<Rectangle>();
            foreach (Rectangle wall in walls)
            {
                bool sameRow = mount.HasValue && wall.Top == mount.Value.Top && wall.Bottom == mount.Value.Bottom;
                if (!sameRow)
                {
                    blocking.Add(wall);
                }
            }
            return blocking;
        }

        // How far a ray goes before hitting a wall, or max if it hits nothing.
        // Classic ray vs rectangle test: work out where the ray enters and leaves the
        // rectangle on each axis, it hits if those two ranges overlap.
        public static float RayDistance(Vector2 origin, Vector2 direction, float max, IEnumerable<Rectangle> walls)
        {
            float best = max;
            foreach (Rectangle wall in walls)
            {
                if (!AxisRange(origin.X, direction.X, wall.Left, wall.Right, out float enterX, out float exitX)) continue;
                if (!AxisRange(origin.Y, direction.Y, wall.Top, wall.Bottom, out float enterY, out float exitY)) continue;

                float enter = MathF.Max(enterX, enterY);
                float exit = MathF.Min(exitX, exitY);
                if (enter <= exit && enter >= 0 && enter < best)
                {
                    best = enter;
                }
            }
            return best;
        }

        // Distances along the ray where it is between min and max on one axis.
        // False if the ray is parallel to that axis and outside the range, so it can never hit.
        private static bool AxisRange(float start, float step, float min, float max, out float enter, out float exit)
        {
            if (MathF.Abs(step) < 1e-6f)
            {
                enter = float.NegativeInfinity;
                exit = float.PositiveInfinity;
                return start > min && start < max;
            }
            float a = (min - start) / step;
            float b = (max - start) / step;
            enter = MathF.Min(a, b);
            exit = MathF.Max(a, b);
            return true;
        }

        private static bool Inside(Vector2 point, Rectangle wall)
        {
            return point.X > wall.Left && point.X < wall.Right && point.Y > wall.Top && point.Y < wall.Bottom;
        }
    }
}
