using System.Collections.Generic;
using UniScape.Data;

namespace UniScape
{
    // The tuning numbers of a game, built from game.xml (read with GameSettingsReader).
    // Default holds the same numbers as game.xml for when the file isn't there, and for the tests.
    public class GameRules
    {
        // Under this speed (pixels per second) we take the value as "not tuned yet".
        // game.xml still has speed="1" for the student and the guards, the team wrote it
        // down as a placeholder, so for now our own speeds from Constants are used instead.
        public const int MinimumPlayableSpeed = 20;

        public IReadOnlyList<string> FloorFiles { get; init; } = new[] { "floor_1.xml", "floor_0.xml" };
        public float PlayerSpeed { get; init; } = Constants.PlayerSpeed;
        public float GuardSpeed { get; init; } = Constants.GuardSpeed;
        public float CoffeeBoostPercent { get; init; } = 150;
        public float CoffeeSeconds { get; init; } = 5;
        public float TouchDistance { get; init; } = 25;
        public VisionSettings GuardVision { get; init; } = VisionSettings.GuardDefault;
        public VisionSettings CameraVision { get; init; } = VisionSettings.CameraDefault;

        public static GameRules Default { get; } = new GameRules();

        public static GameRules From(GameSettings s)
        {
            return new GameRules
            {
                FloorFiles = s.FloorFiles,
                PlayerSpeed = s.PlayerSpeed >= MinimumPlayableSpeed ? s.PlayerSpeed : Constants.PlayerSpeed,
                GuardSpeed = s.GuardSpeed >= MinimumPlayableSpeed ? s.GuardSpeed : Constants.GuardSpeed,
                CoffeeBoostPercent = s.CoffeeBoost,
                CoffeeSeconds = s.CoffeeTime,
                TouchDistance = s.GuardTouchDistance,
                GuardVision = new VisionSettings(s.GuardVisionRange, (float)s.GuardVisionAngle, s.GuardSuspicionTime),
                CameraVision = new VisionSettings(s.CameraVisionRange, (float)s.CameraVisionAngle, s.CameraSuspicionTime),
            };
        }
    }
}
