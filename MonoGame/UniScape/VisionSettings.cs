namespace UniScape
{
    // What a guard or a camera can see and how fast it reacts. The values come from the
    // <guard> and <camera> elements of game.xml. The defaults are the same numbers, used
    // by the tests and if game.xml can't be found next to the game.
    public record VisionSettings(float Range, float AngleDegrees, float SuspicionMilliseconds)
    {
        public static readonly VisionSettings GuardDefault = new VisionSettings(220, 30, 600);
        public static readonly VisionSettings CameraDefault = new VisionSettings(220, 30, 1000);
    }
}
