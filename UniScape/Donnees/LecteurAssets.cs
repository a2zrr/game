using System.Xml;
using Microsoft.Xna.Framework;

namespace UniScape;

// les informations d'un asset 
public class InfoAsset {
    public string _Fichier;   // nom du fichier image
    public int _Largeur; // largeur de l'image en pixels 
    public int _Hauteur;  // hauteur de l'image en pixels
    public bool _Solide;  // vrai si le joueur et les gardes ne peuvent pas traverser l'objet
    public Rectangle _Empreinte; // zone de collision
}

public static class LecteurAssets {

    // lit tous les assets ; un asset sans footprint a toute son image comme collision
    public static Dictionary<string, InfoAsset> Lire(string chemin) {
        var assets = new Dictionary<string, InfoAsset>();
        InfoAsset courant = null;

        using (XmlReader reader = XmlReader.Create(chemin)) {
            while (reader.Read()) {
                // on ne regarde que les balises ouvrantes
                if (reader.NodeType != XmlNodeType.Element)
                    continue;

                if (reader.Name == "asset") {
                    courant = new InfoAsset();
                    courant._Fichier = reader.GetAttribute("file");
                    courant._Largeur = int.Parse(reader.GetAttribute("width"));
                    courant._Hauteur = int.Parse(reader.GetAttribute("height"));
                    courant._Solide = reader.GetAttribute("solid") == "true";
                    courant._Empreinte = new Rectangle(0, 0, courant._Largeur, courant._Hauteur);
                    assets[reader.GetAttribute("name")] = courant;
                }
                else if (reader.Name == "footprint") {
                    // la balise footprint est dans l'asset courant
                    courant._Empreinte = new Rectangle(
                        int.Parse(reader.GetAttribute("x")),
                        int.Parse(reader.GetAttribute("y")),
                        int.Parse(reader.GetAttribute("w")),
                        int.Parse(reader.GetAttribute("h")));
                }
            }
        }
        return assets;
    }
}