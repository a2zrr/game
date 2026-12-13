using Microsoft.Xna.Framework;

namespace UniScape;

// calcule la liste des zones solides d'un etage (murs et meubles) , a partir des donnees XML
// chaque zone solide = footprint de l'asset , place a la position x,y de l'objet
public static class Collisions {
    // renvoie toutes les zones solides de l'etage
    public static List<Rectangle> SolidesDe(Floor donnees, Dictionary<string, InfoAsset> assets) {
        List<Rectangle> solides = new List<Rectangle>();

        // les murs
        foreach (Placement mur in donnees._Murs) {
            if (mur is Zone zone)
                AjouterZone(zone, assets, solides);
            else
                AjouterSolide(mur, assets, solides);
        }

        // les meubles des salles
        foreach (Salle salle in donnees._Salles) {
            foreach (Placement meuble in salle._Meubles)
                AjouterSolide(meuble, assets, solides);
        }

        // les meubles du couloir
        foreach (Placement meuble in donnees._Couloir)
            AjouterSolide(meuble, assets, solides);

        return solides;
    }

    // ajoute la zone solide d'un objet , si son asset est solide
    private static void AjouterSolide(Placement p, Dictionary<string, InfoAsset> assets, List<Rectangle> solides) {
        InfoAsset info = assets[p._Asset];
        if (info._Solide) {
            solides.Add(new Rectangle(p._X + info._Empreinte.X, p._Y + info._Empreinte.Y,
                                      info._Empreinte.Width, info._Empreinte.Height));
        }
    }

    // ajoute une tuile solide pour chaque case de la zone
    private static void AjouterZone(Zone zone, Dictionary<string, InfoAsset> assets, List<Rectangle> solides) {
        InfoAsset info = assets[zone._Asset];
        for (int c = 0; c < zone._Colonnes; c++) {
            for (int l = 0; l < zone._Lignes; l++) {
                Placement tuile = new Placement {
                    _Asset = zone._Asset,
                    _X = zone._X + c * info._Largeur,
                    _Y = zone._Y + l * info._Hauteur
                };
                AjouterSolide(tuile, assets, solides);
            }
        }
    }
}