using System.Linq;
using Microsoft.Xna.Framework;
using UniScape;
using UniScape.Data;
using UniScape.Map;
using Xunit;

// Collisions on the real ground floor map: walls and every object on it.
// The feet box is 24 x 16, starting 8 px right and 40 px down from the frame's top-left corner.
public class WallTests
{
    private static Player OnGroundFloor(float x, float y)
    {
        return new Player(new Vector2(x, y), MapCollisions.GroundFloor);
    }

    // Walk for a number of seconds at 60 FPS like in the game
    private static void Walk(Player player, Vector2 move, float seconds)
    {
        for (int frame = 0; frame < seconds * 60; frame++)
        {
            player.Update(move, 1f / 60);
        }
    }

    private static bool FeetInAnything(Player player)
    {
        return MapCollisions.GroundFloor.Any(obstacle => Player.FeetTouch(player.Position, obstacle));
    }

    [Fact]
    public void The_back_wall_of_the_classroom_blocks_the_student()
    {
        // In classroom A the front of the back wall goes from y 40 to y 100.
        // x 330 is right of the desks so nothing else is in the way.
        var player = OnGroundFloor(330, 200);
        Walk(player, new Vector2(0, -1), 2f);
        Assert.Equal(60, player.Position.Y, 3); // feet top at 60 + 40 = 100, right against the wall
        Assert.Equal(330, player.Position.X, 3);
    }

    [Fact]
    public void The_student_walks_along_a_wall()
    {
        // Feet against the back wall, walking right should only stop at the side wall at x 400
        var player = OnGroundFloor(290, 60);
        Walk(player, new Vector2(1, 0), 2f);
        Assert.Equal(368, player.Position.X, 3); // feet right edge at 368 + 8 + 24 = 400
        Assert.Equal(60, player.Position.Y, 3);
    }

    [Fact]
    public void Walking_diagonally_into_a_wall_slides_along_it()
    {
        // In the corridor, going down-left into the south wall, whose top is at y 680.
        // Going down gets blocked but going left carries on until the west wall.
        var player = OnGroundFloor(600, 600);
        Walk(player, new Vector2(-1, 1), 7f);
        Assert.Equal(624, player.Position.Y, 3); // feet bottom at 624 + 56 = 680
        Assert.Equal(32, player.Position.X, 3);  // feet left edge at 32 + 8 = 40
    }

    [Fact]
    public void Diagonal_movement_never_goes_inside_anything()
    {
        // Try all 4 diagonals from a few spots, the feet should never end up inside a wall or an object
        Vector2[] starts = { new(200, 200), new(1150, 470), new(600, 300), new(1000, 476) };
        Vector2[] diagonals = { new(1, 1), new(1, -1), new(-1, 1), new(-1, -1) };
        foreach (Vector2 start in starts)
        {
            foreach (Vector2 direction in diagonals)
            {
                var player = OnGroundFloor(start.X, start.Y);
                for (int frame = 0; frame < 300; frame++)
                {
                    player.Update(direction, 1f / 60);
                    Assert.False(FeetInAnything(player), $"from {start} going {direction}, frame {frame}");
                }
            }
        }
    }

    [Fact]
    public void A_long_frame_cannot_jump_over_a_wall()
    {
        // A single 1 second frame is 150 px, way more than a wall is thick
        var player = OnGroundFloor(330, 200);
        player.Update(new Vector2(0, -1), 1f);
        Assert.Equal(60, player.Position.Y, 3);
    }

    [Fact]
    public void A_long_frame_cannot_jump_over_the_bin()
    {
        // The bin is the thinnest object, 24 px wide at x 1140. One 1 second frame going left
        // from x 1180 would land past it without the small steps.
        var player = OnGroundFloor(1180, 420);
        player.Update(new Vector2(-1, 0), 1f);
        Assert.Equal(1164 - 8, player.Position.X, 3); // feet left edge against the bin's right side
    }

    [Fact]
    public void The_doorway_is_open_but_the_teacher_desk_blocks()
    {
        // Start in the corridor and go straight up through the classroom A doorway, x 200 to 240.
        // The teacher's desk right behind it, y 108 to 168, stops the student.
        var player = OnGroundFloor(200, 500);
        Walk(player, new Vector2(0, -1), 4f);
        Assert.Equal(128, player.Position.Y, 3); // feet top at 128 + 40 = 168
    }

    [Fact]
    public void Lockers_block_the_student()
    {
        // Lockers at x 840 to 960 stick out under the corridor wall, down to y 470
        var player = OnGroundFloor(900, 520);
        Walk(player, new Vector2(0, -1), 2f);
        Assert.Equal(430, player.Position.Y, 3);
    }

    [Fact]
    public void The_stairs_block_the_student()
    {
        // The stairs start at x 1100 in the corridor
        var player = OnGroundFloor(1000, 560);
        Walk(player, new Vector2(1, 0), 2f);
        Assert.Equal(1068, player.Position.X, 3); // feet right edge at 1068 + 32 = 1100
    }

    [Fact]
    public void The_exit_blocks_the_student()
    {
        // The exit doors are 120 x 100 at the top of the entrance hall
        var player = OnGroundFloor(600, 200);
        Walk(player, new Vector2(0, -1), 2f);
        Assert.Equal(60, player.Position.Y, 3);
    }

    [Fact]
    public void Light_effects_do_not_block()
    {
        // Walking right across the lamp light in the corridor, nothing is in the way
        var player = OnGroundFloor(300, 560);
        Walk(player, new Vector2(1, 0), 1f);
        Assert.Equal(450, player.Position.X, 3);
    }

    [Fact]
    public void Only_solid_wall_pieces_become_wall_rectangles()
    {
        var walls = WallCollisions.GroundFloor;
        // Both doorways are open
        Assert.DoesNotContain(new Rectangle(200, 400, 40, 60), walls);
        Assert.DoesNotContain(new Rectangle(1000, 400, 40, 60), walls);
        // and some real walls are in the list
        Assert.Contains(new Rectangle(0, 0, 40, 40), walls);       // wall_top
        Assert.Contains(new Rectangle(120, 40, 40, 60), walls);    // wall_front
        Assert.Contains(new Rectangle(160, 400, 40, 60), walls);   // corner next to the door
        Assert.All(walls, w => Assert.True(w.Width == 40 && (w.Height == 40 || w.Height == 60)));
    }

    [Fact]
    public void Every_object_on_the_map_has_a_collision_rectangle()
    {
        // 172 wall tiles, 2 whiteboards and 29 pieces of furniture
        Assert.Equal(172 + 2 + 29, MapCollisions.GroundFloor.Count);
        Assert.Contains(new Rectangle(1100, 532, 120, 120), MapCollisions.GroundFloor); // stairs
        Assert.Contains(new Rectangle(80, 196, 80, 60), MapCollisions.GroundFloor);     // a desk
        Assert.Contains(new Rectangle(140, 50, 160, 40), MapCollisions.GroundFloor);    // a whiteboard
    }

    [Fact]
    public void The_start_position_is_free()
    {
        Assert.False(FeetInAnything(OnGroundFloor(GroundFloorMap.PlayerStart.X, GroundFloorMap.PlayerStart.Y)));
    }

    [Fact]
    public void Solid_walls_match_assets_xml()
    {
        // Read assets.xml with the XmlReader and compare it with WallCollisions
        var wallAssets = AssetCatalogReader.Read(RepoFiles.Xml("assets.xml"))
                                           .Where(a => a.Name.StartsWith("wall_"))
                                           .ToList();
        Assert.Equal(8, wallAssets.Count);
        foreach (AssetInfo asset in wallAssets)
        {
            Assert.Equal(asset.Solid, WallCollisions.IsSolid(asset.Name));
            Assert.Equal(new Point(asset.Width, asset.Height), WallCollisions.SizeOf(asset.Name));
        }
    }

    [Fact]
    public void Object_sizes_match_assets_xml()
    {
        // Same check for every object that blocks, so the hardcoded sizes can't drift
        var assets = AssetCatalogReader.Read(RepoFiles.Xml("assets.xml")).ToDictionary(a => a.Name);
        var placed = GroundFloorMap.Furniture.Concat(GroundFloorMap.WallObjects).Select(p => p.Asset).Distinct();
        foreach (string name in placed)
        {
            Assert.Equal(new Point(assets[name].Width, assets[name].Height), MapCollisions.SizeOf(name));
        }
    }
}
