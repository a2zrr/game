using System;
using System.Collections.Generic;
using System.Linq;
using System.Xml.Serialization;

namespace UniScape.Data
{
    // All the profiles, the root of the XML we give to the XSLT sheets: <profiles><profile>...
    [XmlRoot("profiles")]
    public class ProfileBook
    {
        [XmlElement("profile")]
        public List<PlayerProfile> Profiles { get; set; } = new List<PlayerProfile>();
    }

    // One finished game with the name of who played it, for the hi-score tables
    public record ScoreLine(string Player, PlayedGame Game);

    // The profiles of everyone who played since the game was started.
    // They stay in memory: saving them would mean writing XML files, which we're not allowed
    // to create in this repo, so the scores are lost when the game is closed.
    public class Scoreboard
    {
        public ProfileBook Book { get; } = new ProfileBook();

        public PlayerProfile ProfileOf(string name)
        {
            PlayerProfile profile = Book.Profiles.FirstOrDefault(p => string.Equals(p.Name, name, StringComparison.OrdinalIgnoreCase));
            if (profile == null)
            {
                profile = new PlayerProfile { Name = name };
                Book.Profiles.Add(profile);
            }
            return profile;
        }

        public void Add(string name, PlayedGame game)
        {
            ProfileOf(name).Games.Add(game);
        }

        // Best games of everybody, highest score first, oldest first on a tie
        public List<ScoreLine> Top(int count)
        {
            return Book.Profiles
                .SelectMany(p => p.Games.Select(g => new ScoreLine(p.Name, g)))
                .OrderByDescending(line => line.Game.Score)
                .ThenBy(line => line.Game.Date)
                .Take(count)
                .ToList();
        }
    }
}
