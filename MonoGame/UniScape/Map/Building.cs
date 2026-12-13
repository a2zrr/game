using System;
using System.Collections.Generic;
using System.Linq;

namespace UniScape.Map
{
    // All the floors we have a map for, found by the file name used in game.xml.
    // The floor files themselves can't be added to the repo, so each name points to the
    // C# copy of that floor.
    public static class Building
    {
        public static readonly IReadOnlyList<FloorMap> AllFloors = new[] { FirstFloorMap.Floor, GroundFloorMap.Floor };

        public static FloorMap ByFile(string file)
        {
            return AllFloors.FirstOrDefault(f => string.Equals(f.File, file, StringComparison.OrdinalIgnoreCase))
                ?? throw new ArgumentException($"No map for the floor file {file}");
        }

        // The floors in the order game.xml lists them
        public static List<FloorMap> FromFiles(IEnumerable<string> files)
        {
            return files.Select(ByFile).ToList();
        }
    }
}
