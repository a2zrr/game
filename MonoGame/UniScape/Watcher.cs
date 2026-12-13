using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;

namespace UniScape
{
    // Something that watches the student with a cone of light: a guard or a camera.
    // The cone is exactly the field of view (comment in game.xml): the student is seen if they
    // stand inside it, closer than the range, inside the angle, and no wall is in the way.
    // Being seen fills up the suspicion. When it reaches suspicionTime the student is caught.
    // Out of sight it goes back down at the same speed, so a quick dash across a cone is fine.
    public abstract class Watcher
    {
        public VisionSettings Vision { get; }

        // How long the student has been seen, in seconds, minus the time spent hidden since
        public float Suspicion { get; private set; }

        // Did the watcher see the student this frame
        public bool SeesPlayer { get; private set; }

        protected Watcher(VisionSettings vision)
        {
            Vision = vision;
        }

        public float HalfAngle => MathHelper.ToRadians(Vision.AngleDegrees / 2);

        // 0 when calm, 1 when the student is caught
        public float SuspicionLevel => Math.Clamp(Suspicion * 1000f / Vision.SuspicionMilliseconds, 0f, 1f);

        public bool HasCaught => Suspicion * 1000f >= Vision.SuspicionMilliseconds;

        // Where the cone starts and where it points (radians, 0 is right, clockwise)
        public abstract Vector2 ConeTip();
        public abstract float ConeAngle();

        // Moves the guard or turns the camera
        public abstract void Update(float seconds);

        // Extra way of catching the student, a guard can just grab them
        public virtual bool Touches(Vector2 playerFeet)
        {
            return false;
        }

        // Is the point inside the cone with nothing in between
        public bool CanSee(Vector2 point, IReadOnlyList<Rectangle> walls)
        {
            return CanSee(ConeTip(), ConeAngle(), Vision.Range, HalfAngle, point, walls);
        }

        public static bool CanSee(Vector2 tip, float angle, float range, float halfAngle, Vector2 point, IReadOnlyList<Rectangle> walls)
        {
            Vector2 toPoint = point - tip;
            float distance = toPoint.Length();
            if (distance > range)
            {
                return false;
            }
            if (distance < 0.001f)
            {
                return true;
            }

            // Smallest angle between where the cone points and the point, between -pi and pi
            float difference = MathHelper.WrapAngle(MathF.Atan2(toPoint.Y, toPoint.X) - angle);
            if (MathF.Abs(difference) > halfAngle)
            {
                return false;
            }

            // Same ray test as the drawing of the cone, so what's lit is what's seen
            List<Rectangle> blocking = VisionCone.BlockingWalls(tip, walls);
            float free = VisionCone.RayDistance(tip, toPoint / distance, distance, blocking);
            return free >= distance - 0.01f;
        }

        // Called every frame with the point the student stands on
        public void Watch(Vector2 playerFeet, IReadOnlyList<Rectangle> walls, float seconds)
        {
            SeesPlayer = CanSee(playerFeet, walls);
            Suspicion = SeesPlayer ? Suspicion + seconds : MathF.Max(0, Suspicion - seconds);
        }

        // Forget everything, used when the student changes floor
        public void Calm()
        {
            Suspicion = 0;
            SeesPlayer = false;
        }
    }
}
