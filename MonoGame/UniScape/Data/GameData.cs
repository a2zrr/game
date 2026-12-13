using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UniScape.Map;

namespace UniScape.Data
{
    // Everything the game reads from the XML files when it starts:
    // game.xml and assets.xml are checked against their schemas (XmlReader + XmlSchemaSet),
    // the settings of game.xml are read with the DOM and XPath, and the asset list of
    // assets.xml with an XmlReader. The files are only read, never written.
    public class GameData
    {
        public GameRules Rules { get; private set; } = GameRules.Default;

        // Where the xml and xsd folders were found, null if they weren't
        public string RepoFolder { get; private set; }

        // Problems found while loading. The game still starts, with the default values.
        public List<string> Problems { get; } = new List<string>();

        public List<AssetInfo> Assets { get; private set; } = new List<AssetInfo>();

        public bool SettingsFromXml { get; private set; }

        // The xml and xsd folders aren't copied next to the .exe, so we look for them in the
        // folders above it. Running from bin/Debug/net10.0 that finds the root of the repo.
        public static string FindRepoFolder(string startFolder = null)
        {
            var folder = new DirectoryInfo(startFolder ?? AppContext.BaseDirectory);
            while (folder != null)
            {
                if (File.Exists(Path.Combine(folder.FullName, "xml", "game.xml")) &&
                    File.Exists(Path.Combine(folder.FullName, "xsd", "game.xsd")))
                {
                    return folder.FullName;
                }
                folder = folder.Parent;
            }
            return null;
        }

        public static GameData Load(string repoFolder = null)
        {
            var data = new GameData { RepoFolder = repoFolder ?? FindRepoFolder() };
            if (data.RepoFolder == null || !File.Exists(Path.Combine(data.RepoFolder, "xml", "game.xml")))
            {
                data.RepoFolder = null;
                data.Problems.Add("xml/game.xml not found, using the default settings");
                return data;
            }

            string Xml(string name) => Path.Combine(data.RepoFolder, "xml", name);
            string Xsd(string name) => Path.Combine(data.RepoFolder, "xsd", name);

            // game.xml: validated first, only used if it's valid
            List<string> gameErrors = XmlValidator.Validate(Xml("game.xml"), Xsd("game.xsd"));
            if (gameErrors.Count == 0)
            {
                GameSettings settings = GameSettingsReader.Read(Xml("game.xml"));
                data.Rules = GameRules.From(settings);
                data.SettingsFromXml = true;

                if (settings.PlayerSpeed < GameRules.MinimumPlayableSpeed || settings.GuardSpeed < GameRules.MinimumPlayableSpeed)
                {
                    data.Problems.Add($"game.xml speeds are placeholders, using {Constants.PlayerSpeed} and {Constants.GuardSpeed} px/s");
                }
                foreach (string file in settings.FloorFiles)
                {
                    if (!Building.AllFloors.Any(f => f.File == file))
                    {
                        data.Problems.Add($"game.xml lists {file} but there's no map for it");
                    }
                }
            }
            else
            {
                data.Problems.Add("game.xml is not valid, using the default settings: " + gameErrors[0]);
            }

            // assets.xml: every image the floors use has to be declared there
            List<string> assetErrors = XmlValidator.Validate(Xml("assets.xml"), Xsd("assets.xsd"));
            if (assetErrors.Count == 0)
            {
                data.Assets = AssetCatalogReader.Read(Xml("assets.xml"));
                var declared = new HashSet<string>(data.Assets.Select(a => a.Name));
                foreach (string asset in UsedAssets().Distinct())
                {
                    if (!declared.Contains(asset))
                    {
                        data.Problems.Add($"assets.xml has no entry for {asset}");
                    }
                }
            }
            else
            {
                data.Problems.Add("assets.xml is not valid: " + assetErrors[0]);
            }

            return data;
        }

        // Every image name used by the maps of all floors
        public static IEnumerable<string> UsedAssets()
        {
            foreach (FloorMap floor in Building.AllFloors)
            {
                foreach (Area a in floor.Ground) yield return a.Asset;
                foreach (Placement p in floor.Effects) yield return p.Asset;
                foreach (Area a in floor.Walls) yield return a.Asset;
                foreach (Placement p in floor.WallObjects) yield return p.Asset;
                foreach (Placement p in floor.Furniture) yield return p.Asset;
                foreach (Placement p in floor.Items) yield return p.Asset;
                foreach (Placement p in floor.Cameras) yield return p.Asset;
            }
            yield return "player";
            yield return "guard";
            yield return "fx_flashlight_cone";
            yield return "fx_camera_cone";
        }
    }
}
