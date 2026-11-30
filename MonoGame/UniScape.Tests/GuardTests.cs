using System;
using Microsoft.Xna.Framework;
using UniScape;
using UniScape.Map;
using Xunit;

// Guards patrolling and the camera turning. Nothing is detected yet, so we only test the movement.
public class GuardTests
{
    private static void Run(Guard guard, float seconds)
    {
        for (int frame = 0; frame < seconds * 60; frame++)
        {
            guard.Update(1f / 60);
        }
    }

    [Fact]
    public void The_map_has_three_guards_and_one_camera()
    {
        Assert.Equal(3, GroundFloorMap.Guards.Count);
        Assert.Single(GroundFloorMap.Cameras);
        Assert.Equal(new Placement("camera", 522, 50), GroundFloorMap.Cameras[0]);
    }

    [Fact]
    public void A_guard_starts_at_the_beginning_of_its_route()
    {
        var guard = new Guard(new GuardRoute(600, 128, 600, 400));
        Assert.Equal(new Vector2(600, 128), guard.Position);
        Assert.Equal(new Vector2(0, 1), guard.Direction);
        Assert.Equal(Facing.Down, guard.Facing);
    }

    [Fact]
    public void A_guard_walks_at_its_speed()
    {
        var guard = new Guard(new GuardRoute(600, 128, 600, 400));
        Run(guard, 1f);
        Assert.Equal(128 + Constants.GuardSpeed, guard.Position.Y, 2);
        Assert.Equal(600, guard.Position.X, 3);
    }

    [Fact]
    public void A_guard_turns_around_at_the_end_and_comes_back()
    {
        // 272 px at 80 px/s takes 3.4 s to the end
        var guard = new Guard(new GuardRoute(600, 128, 600, 400));
        Run(guard, 3.5f);
        Assert.Equal(Facing.Up, guard.Facing);
        Assert.True(guard.Position.Y < 400 && guard.Position.Y > 390, $"y = {guard.Position.Y}");

        // and after another trip it's back at the start, facing down again
        Run(guard, 3.5f);
        Assert.Equal(Facing.Down, guard.Facing);
        Assert.True(guard.Position.Y < 150, $"y = {guard.Position.Y}");
    }

    [Fact]
    public void A_guard_never_leaves_its_route()
    {
        var guard = new Guard(new GuardRoute(860, 560, 120, 560));
        for (int frame = 0; frame < 60 * 40; frame++)
        {
            guard.Update(1f / 60);
            Assert.InRange(guard.Position.X, 120, 860);
            Assert.Equal(560, guard.Position.Y, 3);
        }
    }

    [Fact]
    public void The_flashlight_points_where_the_guard_walks()
    {
        var guard = new Guard(new GuardRoute(860, 560, 120, 560)); // walking left
        Assert.Equal(Facing.Left, guard.Facing);
        Assert.Equal(MathF.PI, MathF.Abs(guard.ConeAngle()), 3);
    }

    [Fact]
    public void Guard_frames_are_in_the_order_down_left_right_up()
    {
        Assert.Equal(new Rectangle(0, 0, 40, 60), Guard.FrameFor(Facing.Down));
        Assert.Equal(new Rectangle(120, 0, 40, 60), Guard.FrameFor(Facing.Up));
    }

    [Fact]
    public void The_camera_starts_looking_down()
    {
        var camera = new SecurityCamera(new Placement("camera", 522, 50));
        Assert.Equal(MathF.PI / 2, camera.Angle, 4);
    }

    [Fact]
    public void The_camera_turns_45_degrees_each_way()
    {
        var camera = new SecurityCamera(new Placement("camera", 522, 50));

        // a quarter of the sweep: fully to one side
        camera.Update(Constants.CameraSweepSeconds / 4);
        Assert.Equal(MathF.PI / 2 + MathHelper.ToRadians(45), camera.Angle, 3);

        // half way: back in the middle, then the other side
        camera.Update(Constants.CameraSweepSeconds / 4);
        Assert.Equal(MathF.PI / 2, camera.Angle, 3);
        camera.Update(Constants.CameraSweepSeconds / 4);
        Assert.Equal(MathF.PI / 2 - MathHelper.ToRadians(45), camera.Angle, 3);
    }

    [Fact]
    public void The_camera_never_turns_more_than_45_degrees()
    {
        var camera = new SecurityCamera(new Placement("camera", 522, 50));
        float limit = MathHelper.ToRadians(45) + 0.0001f;
        for (int frame = 0; frame < 60 * 20; frame++)
        {
            camera.Update(1f / 60);
            Assert.InRange(camera.Angle, MathF.PI / 2 - limit, MathF.PI / 2 + limit);
        }
    }
}
