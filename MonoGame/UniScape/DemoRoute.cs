namespace UniScape
{
    // A full game from the first floor to the exit, as console commands (see ConsoleMode):
    // the keys to hold (z up, q left, s down, d right) and for how many seconds.
    // The tests play it to check that the game can really be finished, and the gameplay video
    // was recorded by pressing the same keys for the same times in the real window.
    // It was worked out with the console version, watching where the guards are.
    public static class DemoRoute
    {
        public static readonly string[] Commands =
        {
            // First floor. Out of classroom A along the left wall and the back row,
            // then through the door while the guard walks away up the aisle.
            // Walking into a wall on purpose lines the student up exactly.
            "q 0.5",
            "s 0.65",
            "wait 0.65",
            "d 1.12",
            "s 0.95",

            // Along the top of the corridor: the corridor guard's light stays lower down
            "d 3.2",

            // Into classroom B up to the teacher desk, picking up the coffee on the way,
            // then back out, faster now
            "z 2.1",
            "s 1.43",

            // Past the camera to the left of the door of classroom C, up against the wall.
            // Going up and right at the same time slides along the wall until the doorway, then the right side of the door
            // stops the student exactly in line with it. Up to the teacher desk, wait for the
            // coffee to wear off, right to pick up the key and back
            "d 1.25",
            "z 0.3",
            "zd 0.5",
            "z 1.6",
            "wait 0.5",
            "d 0.85",
            "q 1.0",

            // Down the aisle and the same trick to line up with the door, then the stairs.
            // The key opens them.
            "s 1.3",
            "sd 0.5",
            "s 0.6",
            "d 0.8",
            "s 0.15",
            "wait 0.5",

            // Ground floor. Down to the wall and back up to the top of the corridor, so the
            // student is always at the same height, wait for the hall guard to walk back up,
            // then follow the corridor guard to the door of classroom A
            "s 1.2",
            "z 1.2",
            "q 5.33",

            // Wait for the classroom guard to be on the right, walking away, then up the aisle
            // to the teacher desk, right for the key and back
            "wait 2.82",
            "z 2.3",
            "d 0.6",
            "q 0.67",

            // Down the aisle when the guard has passed again, lined up with the door the same way
            "wait 2.65",
            "s 1.2",
            "sd 0.4",
            "s 0.75",

            // Let the corridor guard pass under, then along the corridor and up the right side
            // of the hall, out of the hall guard's light, to the exit doors
            "wait 2.4",
            "d 3.05",
            "z 3.0",
        };
    }
}
