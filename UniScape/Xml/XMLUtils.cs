using System.Xml;
using System.Xml.Schema;
using System.Xml.XPath;
using System.Xml.Xsl;

// code du cours
public static class XMLUtils {

    // valide le fichier XML avec le schema XSD
    public static async Task ValidateXmlFile(string schemaNamespace, string xsdFilePath, string xmlFilePath) {
        var settings = new XmlReaderSettings();
        settings.Schemas.XmlResolver = new XmlUrlResolver();
        settings.Schemas.Add(schemaNamespace, xsdFilePath);
        settings.ValidationType = ValidationType.Schema;
        Console.WriteLine("Number of schemas used in the validation: " + settings.Schemas.Count);
        settings.ValidationEventHandler += ValidationCallBack;
        var readItems = XmlReader.Create(xmlFilePath, settings);
        while (readItems.Read()) { }
    }

    private static void ValidationCallBack(object sender, ValidationEventArgs e) {
        if (e.Severity.Equals(XmlSeverityType.Warning)) {
            Console.Write("WARNING : ");
            Console.WriteLine(e.Message);
        }
        else if (e.Severity.Equals(XmlSeverityType.Error)) {
            Console.Write("ERROR : ");
            Console.WriteLine(e.Message);
        }
    }

    // transformation XSLT avec un parametre (ex : le nom du joueur)
    public static void XslTransform(string xmlFilePath, string xsltFilePath, string htmlFilePath,
                                    string paramName, string paramValue) {
        XPathDocument xpathDoc = new XPathDocument(xmlFilePath);
        XslCompiledTransform xslt = new XslCompiledTransform();
        xslt.Load(xsltFilePath, new XsltSettings(true, false), new XmlUrlResolver());
        XsltArgumentList args = new XsltArgumentList();
        args.AddParam(paramName, "", paramValue);
        XmlTextWriter htmlWriter = new XmlTextWriter(htmlFilePath, null);
        xslt.Transform(xpathDoc, args, htmlWriter, new XmlUrlResolver());
        htmlWriter.Close();
    }

    // meme transformation XSLT, sans parametre (pour games-list.xsl et highscores-html.xsl)
    public static void XslTransform(string xmlFilePath, string xsltFilePath, string outputFilePath) {
        XPathDocument xpathDoc = new XPathDocument(xmlFilePath);
        XslCompiledTransform xslt = new XslCompiledTransform();
        xslt.Load(xsltFilePath, new XsltSettings(true, false), new XmlUrlResolver());
        XmlTextWriter writer = new XmlTextWriter(outputFilePath, null);
        writer.Formatting = Formatting.Indented;   // indente le XML genere
        xslt.Transform(xpathDoc, new XsltArgumentList(), writer, new XmlUrlResolver());
        writer.Close();
    }
}