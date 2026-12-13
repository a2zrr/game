using System.Xml;

// code du cours
public class DOM2Xpath {
    private XmlDocument doc;

    // charge le fichier XML dans un DOM
    public DOM2Xpath(String filename) {
        doc = new XmlDocument();
        doc.Load(filename);
    }

    // applique une expression XPath
    public XmlNodeList getXPath(String nsPrefix, String nsURI, String expression) {
        XmlNode root = doc.DocumentElement;
        XmlNamespaceManager nsmgr = new XmlNamespaceManager(doc.NameTable);
        nsmgr.AddNamespace(nsPrefix, nsURI);
        return root.SelectNodes(expression, nsmgr);
    }

}