using System.Collections.Generic;
using System.Linq;
using Microsoft.Xna.Framework;

namespace UniScape.Map
{
    // Everything we know about one floor of the building: the decor to draw, what blocks
    // the student, and where the moving things start. GroundFloorMap and FirstFloorMap
    // each build one of these. The lists follow the sections of floor.xsd.
    public class FloorMap
    {
        // Floor number, 0 is the ground floor
        public int Number { get; init; }

        // Name of the floor file in game.xml, like "floor_0.xml"
        public string File { get; init; }

        public string Name { get; init; }

        // Where the student appears when the game starts on this floor
        public Vector2 PlayerStart { get; init; }

        // Where the student appears when they come down or up the stairs
        public Vector2 StairsArrival { get; init; }

        public List<Area> Ground { get; init; } = new List<Area>();
        public List<Placement> Effects { get; init; } = new List<Placement>();
        public List<Area> Walls { get; init; } = new List<Area>();
        public List<Placement> WallObjects { get; init; } = new List<Placement>();
        public List<Placement> Furniture { get; init; } = new List<Placement>();

        // The things that move or can be picked up, kept apart from the decor
        public List<Placement> Items { get; init; } = new List<Placement>();
        public List<GuardRoute> Guards { get; init; } = new List<GuardRoute>();
        public List<Placement> Cameras { get; init; } = new List<Placement>();

        private List<Rectangle> _wallRectangles;
        private List<Rectangle> _obstacles;

        // Solid wall tiles only. The view cones stop at these.
        public List<Rectangle> WallRectangles => _wallRectangles ??= WallCollisions.SolidRectangles(Walls);

        // Walls plus every object, what the student's feet can't go into
        public List<Rectangle> Obstacles => _obstacles ??= MapCollisions.Build(WallRectangles, WallObjects, Furniture);

        // The stairs and the exit doors are solid like the rest of the furniture,
        // walking into them is how the student uses them
        public Rectangle? Stairs => RectangleOf("stairs");
        public Rectangle? Exit => RectangleOf("exit");

        private Rectangle? RectangleOf(string asset)
        {
            Placement p = Furniture.FirstOrDefault(f => f.Asset == asset);
            if (p == null)
            {
                return null;
            }
            Point size = MapCollisions.SizeOf(asset);
            return new Rectangle(p.X, p.Y, size.X, size.Y);
        }
    }
}
