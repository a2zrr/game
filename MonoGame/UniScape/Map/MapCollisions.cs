using System.Collections.Generic;
using Microsoft.Xna.Framework;

namespace UniScape.Map
{
    // Everything on the map the student can't walk through: the walls, all the furniture
    // and the whiteboards. The floor and the light effects don't block.
    public static class MapCollisions
    {
        // Image sizes from assets.xml. Hardcoded so the collisions also work in the tests,
        // where no texture is loaded. A test checks they still match assets.xml.
        private static readonly Dictionary<string, Point> ObjectSizes = new Dictionary<string, Point>
        {
            ["desk"] = new Point(80, 60),
            ["teacher_desk"] = new Point(120, 60),
            ["bookshelf"] = new Point(80, 60),
            ["lockers"] = new Point(40, 70),
            ["vending_machine"] = new Point(48, 72),
            ["plant"] = new Point(32, 48),
            ["bin"] = new Point(24, 28),
            ["bench"] = new Point(80, 40),
            ["stairs"] = new Point(120, 120),
            ["exit"] = new Point(120, 100),
            ["board"] = new Point(160, 40),

            // the two items, they don't block but we need their size to pick them up
            ["key"] = new Point(24, 24),
            ["coffee"] = new Point(24, 28),
        };

        // All the blocking rectangles of the ground floor, built once
        public static readonly List<Rectangle> GroundFloor = BuildGroundFloor();

        public static Point SizeOf(string asset)
        {
            return ObjectSizes[asset];
        }

        // One rectangle per object, the size of its whole image
        public static List<Rectangle> ObjectRectangles(IEnumerable<Placement> placements)
        {
            var rectangles = new List<Rectangle>();
            foreach (Placement p in placements)
            {
                Point size = SizeOf(p.Asset);
                rectangles.Add(new Rectangle(p.X, p.Y, size.X, size.Y));
            }
            return rectangles;
        }

        private static List<Rectangle> BuildGroundFloor()
        {
            return Build(WallCollisions.GroundFloor, GroundFloorMap.WallObjects, GroundFloorMap.Furniture);
        }

        // Same thing for any floor: the solid wall tiles, then the wall objects and the furniture
        public static List<Rectangle> Build(IEnumerable<Rectangle> walls, IEnumerable<Placement> wallObjects, IEnumerable<Placement> furniture)
        {
            var rectangles = new List<Rectangle>(walls);
            rectangles.AddRange(ObjectRectangles(wallObjects));
            rectangles.AddRange(ObjectRectangles(furniture));
            return rectangles;
        }
    }
}
