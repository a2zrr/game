using System.Collections.Generic;
using Microsoft.Xna.Framework;

namespace UniScape.Map
{
    // The first floor (floor_1.xml in game.xml), where the game starts. There's no floor_1.xml
    // in the repo yet and we're not allowed to create XML files, so the positions were taken
    // from the reference picture docs/floor_1_start.png, on the same 40 px grid as the ground floor.
    // Three classrooms on top, the corridor at the bottom and the stairs down on the right.
    public static class FirstFloorMap
    {
        // The student sits between the desks of classroom A when the game starts
        public static readonly Vector2 PlayerStart = new Vector2(100, 220);

        // Coming back up the stairs puts the student next to them, like on the ground floor
        public static readonly Vector2 StairsArrival = new Vector2(1000, 476);

        public static readonly List<GuardRoute> Guards = new List<GuardRoute>
        {
            // up and down the middle aisle of classroom A, as far as its door
            new GuardRoute(190, 170, 190, 300),
            // along the corridor, from the door of classroom C to the lockers on the left
            new GuardRoute(1000, 556, 120, 556),
        };

        // On the corridor wall, left of the door of classroom C, watching the way to the stairs
        public static readonly List<Placement> Cameras = new List<Placement>
        {
            new Placement("camera", 962, 404),
        };

        // The key opens the stairs, the coffee is a speed boost
        public static readonly List<Placement> Items = new List<Placement>
        {
            new Placement("coffee", 698, 262), // classroom B, between the desks
            new Placement("key", 1134, 150),   // classroom C, right of the teacher desk
        };

        public static readonly List<Area> Ground = new List<Area>
        {
            new Area("floor_corridor", 0, 0, 32, 18),
            new Area("floor_classroom", 40, 0, 9, 11),
            new Area("floor_classroom", 440, 0, 10, 11),
            new Area("floor_classroom", 880, 0, 9, 11),
        };

        public static readonly List<Placement> Effects = new List<Placement>
        {
            // shadows under the back walls and the corridor wall
            new Placement("fx_shadow_south", 40, 100),
            new Placement("fx_shadow_south", 440, 100),
            new Placement("fx_shadow_south", 880, 100),
            new Placement("fx_shadow_south", 40, 460),

            // shadows on the right of the side walls
            new Placement("fx_shadow_east", 40, 100),
            new Placement("fx_shadow_east", 440, 100),
            new Placement("fx_shadow_east", 880, 100),
            new Placement("fx_shadow_east", 40, 460),

            // moonlight through the six windows
            new Placement("fx_moonlight", 76, 100),
            new Placement("fx_moonlight", 316, 100),
            new Placement("fx_moonlight", 476, 100),
            new Placement("fx_moonlight", 756, 100),
            new Placement("fx_moonlight", 916, 100),
            new Placement("fx_moonlight", 1156, 100),

            // the lamp left on in classroom B, and the corridor lamps
            new Placement("fx_lamp_pool", 530, 96),
            new Placement("fx_lamp_pool", 120, 502),
            new Placement("fx_lamp_pool", 530, 490),
            new Placement("fx_lamp_pool", 910, 502),
        };

        public static readonly List<Area> Walls = new List<Area>
        {
            // north and south walls, no exit up here
            new Area("wall_top", 0, 0, 32, 1),
            new Area("wall_top", 0, 680, 32, 1),

            // wall tops between the classrooms and the corridor, with the three doors
            new Area("wall_top", 0, 360, 5, 1),
            new Area("wall_top", 240, 360, 11, 1),
            new Area("wall_top", 720, 360, 7, 1),
            new Area("wall_top", 1040, 360, 6, 1),

            // side walls and the walls between the classrooms
            new Area("wall_top", 0, 40, 1, 8),
            new Area("wall_top", 400, 40, 1, 8),
            new Area("wall_top", 840, 40, 1, 8),
            new Area("wall_top", 1240, 40, 1, 8),
            new Area("wall_top", 0, 400, 1, 7),
            new Area("wall_top", 1240, 400, 1, 7),

            // back wall of classroom A
            new Area("wall_corner_inner_left", 40, 40, 1, 1),
            new Area("wall_window", 80, 40, 1, 1),
            new Area("wall_front", 120, 40, 5, 1),
            new Area("wall_window", 320, 40, 1, 1),
            new Area("wall_corner_inner_right", 360, 40, 1, 1),

            // back wall of classroom B
            new Area("wall_corner_inner_left", 440, 40, 1, 1),
            new Area("wall_window", 480, 40, 1, 1),
            new Area("wall_front", 520, 40, 6, 1),
            new Area("wall_window", 760, 40, 1, 1),
            new Area("wall_corner_inner_right", 800, 40, 1, 1),

            // back wall of classroom C
            new Area("wall_corner_inner_left", 880, 40, 1, 1),
            new Area("wall_window", 920, 40, 1, 1),
            new Area("wall_front", 960, 40, 5, 1),
            new Area("wall_window", 1160, 40, 1, 1),
            new Area("wall_corner_inner_right", 1200, 40, 1, 1),

            // corridor wall, one long wall with the doors of A, B and C
            new Area("wall_corner_inner_left", 40, 400, 1, 1),
            new Area("wall_front", 80, 400, 2, 1),
            new Area("wall_corner_outer_right", 160, 400, 1, 1),
            new Area("wall_doorway", 200, 400, 1, 1),
            new Area("wall_corner_outer_left", 240, 400, 1, 1),
            new Area("wall_front", 280, 400, 9, 1),
            new Area("wall_corner_outer_right", 640, 400, 1, 1),
            new Area("wall_doorway", 680, 400, 1, 1),
            new Area("wall_corner_outer_left", 720, 400, 1, 1),
            new Area("wall_front", 760, 400, 5, 1),
            new Area("wall_corner_outer_right", 960, 400, 1, 1),
            new Area("wall_doorway", 1000, 400, 1, 1),
            new Area("wall_corner_outer_left", 1040, 400, 1, 1),
            new Area("wall_front", 1080, 400, 3, 1),
            new Area("wall_corner_inner_right", 1200, 400, 1, 1),
        };

        public static readonly List<Placement> WallObjects = new List<Placement>
        {
            new Placement("board", 140, 50),
            new Placement("board", 560, 50),
            new Placement("board", 980, 50),
        };

        public static readonly List<Placement> Furniture = new List<Placement>
        {
            // Classroom A
            new Placement("teacher_desk", 160, 108),
            new Placement("desk", 80, 196),
            new Placement("desk", 80, 280),
            new Placement("desk", 240, 196),
            new Placement("desk", 240, 280),

            // Classroom B
            new Placement("teacher_desk", 580, 108),
            new Placement("desk", 466, 196),
            new Placement("desk", 466, 280),
            new Placement("desk", 600, 196),
            new Placement("desk", 600, 280),
            new Placement("desk", 734, 196),
            new Placement("desk", 734, 280),

            // Classroom C
            new Placement("teacher_desk", 1000, 108),
            new Placement("desk", 900, 196),
            new Placement("desk", 900, 280),
            new Placement("desk", 1044, 196),
            new Placement("desk", 1044, 280),
            new Placement("bookshelf", 1158, 192),
            new Placement("plant", 1204, 296),

            // Corridor: lockers, the break corner and the stairs down
            new Placement("lockers", 40, 400),
            new Placement("lockers", 80, 400),
            new Placement("lockers", 120, 400),
            new Placement("lockers", 280, 400),
            new Placement("lockers", 320, 400),
            new Placement("lockers", 360, 400),
            new Placement("lockers", 400, 400),
            new Placement("vending_machine", 470, 400),
            new Placement("bench", 544, 430),
            new Placement("bin", 632, 444),
            new Placement("lockers", 760, 400),
            new Placement("lockers", 800, 400),
            new Placement("lockers", 840, 400),
            new Placement("lockers", 880, 400),
            new Placement("plant", 1204, 416),
            new Placement("stairs", 1100, 532),
        };

        // Has to stay last, see GroundFloorMap.Floor
        public static readonly FloorMap Floor = new FloorMap
        {
            Number = 1,
            File = "floor_1.xml",
            Name = "FIRST FLOOR",
            PlayerStart = PlayerStart,
            StairsArrival = StairsArrival,
            Ground = Ground,
            Effects = Effects,
            Walls = Walls,
            WallObjects = WallObjects,
            Furniture = Furniture,
            Items = Items,
            Guards = Guards,
            Cameras = Cameras,
        };
    }
}
