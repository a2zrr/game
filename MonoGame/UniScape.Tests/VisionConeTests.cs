using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using UniScape;
using UniScape.Map;
using Xunit;

// View cones cut by the walls
public class VisionConeTests
{
    private static readonly List<Rectangle> OneWall = new List<Rectangle> { new Rectangle(100, 0, 40, 100) };
    private const int Middle = VisionCone.Rays / 2;

    [Fact]
    public void A_ray_with_nothing_in_the_way_goes_all_the_way()
    {
        Assert.Equal(220, VisionCone.RayDistance(new Vector2(0, 50), new Vector2(1, 0), 220, new List<Rectangle>()), 3);
    }

    [Fact]
    public void A_ray_stops_at_the_first_wall()
    {
        Assert.Equal(100, VisionCone.RayDistance(new Vector2(0, 50), new Vector2(1, 0), 220, OneWall), 3);
    }

    [Fact]
    public void A_ray_going_away_from_a_wall_is_not_stopped()
    {
        Assert.Equal(220, VisionCone.RayDistance(new Vector2(0, 50), new Vector2(-1, 0), 220, OneWall), 3);
        Assert.Equal(220, VisionCone.RayDistance(new Vector2(0, 150), new Vector2(1, 0), 220, OneWall), 3);
    }

    [Fact]
    public void A_guard_light_stops_at_the_classroom_wall()
    {
        // Pointing left in classroom A, the west wall ends at x 40
        Vector2[] outline = VisionCone.Outline(new Vector2(100, 250), MathF.PI, 240, WallCollisions.GroundFloor);
        Assert.Equal(40, outline[Middle].X, 2);
        Assert.All(outline, p => Assert.True(p.X >= 40 - 0.01f, $"x = {p.X}"));
    }

    [Fact]
    public void The_light_goes_through_a_doorway_but_not_the_walls_around_it()
    {
        // From the corridor straight up into classroom A through its doorway, x 200 to 240
        Vector2[] outline = VisionCone.Outline(new Vector2(220, 500), -MathF.PI / 2, 240, WallCollisions.GroundFloor);
        Assert.Equal(260, outline[Middle].Y, 2);      // the middle ray gets into the classroom
        Assert.True(outline[0].Y > 360, $"y = {outline[0].Y}");               // the side rays hit the wall
        Assert.True(outline[VisionCone.Rays].Y > 360, $"y = {outline[VisionCone.Rays].Y}");
    }

    [Fact]
    public void The_camera_sees_over_the_wall_it_hangs_on()
    {
        // The camera lens is inside the back wall of the hall, its light still reaches the floor
        var camera = new SecurityCamera(GroundFloorMap.Cameras[0]);
        Vector2[] outline = VisionCone.Outline(camera.ConeTip(), camera.Angle, 220, WallCollisions.GroundFloor);
        Assert.Equal(camera.ConeTip().Y + 220, outline[Middle].Y, 2);
    }

    [Fact]
    public void Only_the_wall_row_the_camera_hangs_on_is_ignored()
    {
        var camera = new SecurityCamera(GroundFloorMap.Cameras[0]);
        List<Rectangle> blocking = VisionCone.BlockingWalls(camera.ConeTip(), WallCollisions.GroundFloor);
        Assert.True(blocking.Count < WallCollisions.GroundFloor.Count);
        Assert.Contains(new Rectangle(400, 80, 40, 40), blocking);    // side wall of the hall still blocks
        Assert.DoesNotContain(new Rectangle(520, 40, 40, 60), blocking); // the tile it hangs on doesn't

        // a guard is never inside a wall, so it keeps every wall
        Assert.Equal(WallCollisions.GroundFloor.Count, VisionCone.BlockingWalls(new Vector2(100, 250), WallCollisions.GroundFloor).Count);
    }
}
