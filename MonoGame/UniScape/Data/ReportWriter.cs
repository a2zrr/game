using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Xml;
using System.Xml.Serialization;
using System.Xml.Xsl;

namespace UniScape.Data
{
    // Turns the profiles into pages with XSLT (XslCompiledTransform):
    //   1. profiles XML  -> one HTML page per player with all their games
    //   2. profiles XML  -> an XML list of every game played: player name, date and score
    //   3. that list      -> the HTML Hi-Scores page
    // We're not allowed to add .xsl files to the repo, so the three stylesheets are written
    // in this class as strings. The XML in between stays in memory, only the HTML pages
    // (not XML) are written, in a Reports folder next to the game.
    public static class ReportWriter
    {
        // 1. A player and their games
        public const string PlayerPageXslt = @"<?xml version='1.0'?>
<xsl:stylesheet version='1.0' xmlns:xsl='http://www.w3.org/1999/XSL/Transform'>
  <xsl:output method='html' encoding='utf-8' indent='yes'/>
  <xsl:param name='player'/>
  <xsl:template match='/'>
    <xsl:apply-templates select='profiles/profile[@name = $player]'/>
  </xsl:template>
  <xsl:template match='profile'>
    <html>
      <head><title>UniScape - <xsl:value-of select='@name'/></title>
        <style>body{font-family:sans-serif;background:#1d2233;color:#eee;margin:2em}
          table{border-collapse:collapse}td,th{padding:.4em 1em;border-bottom:1px solid #445}
          .Escaped{color:#7f7}.Caught{color:#f77}.Quit{color:#aaa}</style></head>
      <body>
        <h1>UniScape - player <xsl:value-of select='@name'/></h1>
        <p>Games played: <xsl:value-of select='count(games/game)'/> -
           escaped: <xsl:value-of select='count(games/game[@result = ""Escaped""])'/> -
           best score:
           <xsl:for-each select='games/game'>
             <xsl:sort select='@score' data-type='number' order='descending'/>
             <xsl:if test='position() = 1'><xsl:value-of select='@score'/></xsl:if>
           </xsl:for-each></p>
        <table>
          <tr><th>Date</th><th>Time</th><th>Result</th><th>Floor reached</th><th>Score</th></tr>
          <xsl:for-each select='games/game'>
            <xsl:sort select='@date' order='descending'/>
            <tr class='{@result}'>
              <td><xsl:value-of select='substring(@date, 1, 10)'/></td>
              <td><xsl:value-of select='substring(@date, 12, 5)'/></td>
              <td><xsl:value-of select='@result'/></td>
              <td><xsl:value-of select='@floor'/></td>
              <td><xsl:value-of select='@score'/></td>
            </tr>
          </xsl:for-each>
        </table>
        <p><a href='hiscores.html'>Hi-Scores</a></p>
      </body>
    </html>
  </xsl:template>
</xsl:stylesheet>";

        // 2. Every game, with only the name, the date and the score
        public const string GamesListXslt = @"<?xml version='1.0'?>
<xsl:stylesheet version='1.0' xmlns:xsl='http://www.w3.org/1999/XSL/Transform'>
  <xsl:output method='xml' encoding='utf-8' indent='yes'/>
  <xsl:template match='/'>
    <playedGames>
      <xsl:for-each select='profiles/profile/games/game'>
        <game player='{../../@name}' date='{@date}' score='{@score}'/>
      </xsl:for-each>
    </playedGames>
  </xsl:template>
</xsl:stylesheet>";

        // 3. The ten best games of the list
        public const string HiScoresXslt = @"<?xml version='1.0'?>
<xsl:stylesheet version='1.0' xmlns:xsl='http://www.w3.org/1999/XSL/Transform'>
  <xsl:output method='html' encoding='utf-8' indent='yes'/>
  <xsl:template match='/playedGames'>
    <html>
      <head><title>UniScape - Hi-Scores</title>
        <style>body{font-family:sans-serif;background:#1d2233;color:#eee;margin:2em}
          table{border-collapse:collapse}td,th{padding:.4em 1em;border-bottom:1px solid #445}</style></head>
      <body>
        <h1>UniScape - Hi-Scores</h1>
        <table>
          <tr><th>#</th><th>Player</th><th>Score</th><th>Date</th></tr>
          <xsl:for-each select='game'>
            <xsl:sort select='@score' data-type='number' order='descending'/>
            <xsl:if test='position() &lt;= 10'>
              <tr>
                <td><xsl:value-of select='position()'/></td>
                <td><a href='player_{@player}.html'><xsl:value-of select='@player'/></a></td>
                <td><xsl:value-of select='@score'/></td>
                <td><xsl:value-of select='substring(@date, 1, 10)'/>&#160;<xsl:value-of select='substring(@date, 12, 5)'/></td>
              </tr>
            </xsl:if>
          </xsl:for-each>
        </table>
      </body>
    </html>
  </xsl:template>
</xsl:stylesheet>";

        private static readonly XmlSerializer BookSerializer = new XmlSerializer(typeof(ProfileBook));

        // The profiles as XML text, made by XmlSerializer
        public static string ProfilesXml(ProfileBook book)
        {
            using var writer = new StringWriter();
            BookSerializer.Serialize(writer, book);
            return writer.ToString();
        }

        public static string Transform(string xslt, string xml, XsltArgumentList arguments = null)
        {
            var transform = new XslCompiledTransform();
            using (XmlReader sheet = XmlReader.Create(new StringReader(xslt)))
            {
                transform.Load(sheet);
            }
            using XmlReader input = XmlReader.Create(new StringReader(xml));
            using var output = new Utf8StringWriter();
            transform.Transform(input, arguments, output);
            return output.ToString();
        }

        public static string PlayerPage(ProfileBook book, string player)
        {
            var arguments = new XsltArgumentList();
            arguments.AddParam("player", "", player);
            return Transform(PlayerPageXslt, ProfilesXml(book), arguments);
        }

        public static string GamesList(ProfileBook book)
        {
            return Transform(GamesListXslt, ProfilesXml(book));
        }

        public static string HiScoresPage(string gamesList)
        {
            return Transform(HiScoresXslt, gamesList);
        }

        // Uses the games list to find a game again (XPath on the DOM) and gives the name of
        // the page of the player who played it, or null if there's no such game
        public static string FindPlayerPage(string gamesList, int score, string date)
        {
            var document = new XmlDocument();
            document.LoadXml(gamesList);
            XmlNode game = document.SelectSingleNode($"/playedGames/game[@score = '{score}' and @date = '{date}']");
            return game == null ? null : PageName(game.Attributes["player"].Value);
        }

        // A StringWriter says its text is UTF-16, and XSLT copies that into the
        // <meta charset> of the page. The files are saved in UTF-8, so we say UTF-8.
        private sealed class Utf8StringWriter : StringWriter
        {
            public override Encoding Encoding => Encoding.UTF8;
        }

        public static string PageName(string player)
        {
            return "player_" + player + ".html";
        }

        // Writes the player pages and the Hi-Scores page, returns the files written
        public static List<string> WriteAll(ProfileBook book, string folder)
        {
            Directory.CreateDirectory(folder);
            var written = new List<string>();
            foreach (PlayerProfile profile in book.Profiles.Where(p => SafeName(p.Name)))
            {
                string path = Path.Combine(folder, PageName(profile.Name));
                File.WriteAllText(path, PlayerPage(book, profile.Name), Encoding.UTF8);
                written.Add(path);
            }

            string hiScores = Path.Combine(folder, "hiscores.html");
            File.WriteAllText(hiScores, HiScoresPage(GamesList(book)), Encoding.UTF8);
            written.Add(hiScores);
            return written;
        }

        // Names are typed in the game with letters and digits only, this is just to be safe
        // before using one in a file name
        private static bool SafeName(string name)
        {
            return !string.IsNullOrEmpty(name) && name.All(char.IsLetterOrDigit);
        }
    }
}
