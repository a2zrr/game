using System.Xml;

namespace UniScape;

// acces a save.xml avec un DOM et des requetes XPath
public class SauvegardeDOM {
    private DOM2Xpath dom;
    private XmlDocument doc;
    private string chemin;

    // charge le fichier de sauvegarde dans un DOM
    public SauvegardeDOM(string chemin) {
        this.chemin = chemin;
        dom = new DOM2Xpath(chemin);
        doc = dom.getXPath("g", Fichiers.NS, "/g:saves")[0].OwnerDocument;
    }

    // applique une requete XPath sur le fichier de sauvegarde
    public XmlNodeList getXPath(string expression) {
        return dom.getXPath("g", Fichiers.NS, expression);
    }

    // les meilleures parties gagnees (result = won), du meilleur temps au moins bon
    public List<PartieGagnee> MeilleuresParties(int n) {
        List<PartieGagnee> liste = new List<PartieGagnee>();
        foreach (XmlNode noeud in getXPath("//g:partie[@result='won']")) {
            XmlElement partie = (XmlElement)noeud;
            liste.Add(new PartieGagnee(partie.GetAttribute("playerName"), partie.GetAttribute("date"),
                                       partie.GetAttribute("score")));
        }
        liste.Sort((a, b) => string.CompareOrdinal(a.Score, b.Score));
        if (liste.Count > n)
            liste.RemoveRange(n, liste.Count - n);
        return liste;
    }

    // renvoie un identifiant libre de la forme game-001
    public string ProchainId() {
        int n = getXPath("//g:partie").Count + 1;
        string id = "game-" + n.ToString("000");
        while (getXPath("//g:partie[@id='" + id + "']").Count > 0) {
            n++;
            id = "game-" + n.ToString("000");
        }
        return id;
    }

    // ajoute une partie a la fin de la sauvegarde , puis enregistre le fichier
    public void AjouterPartie(string id, string nomJoueur, string date, string score, string resultat) {
        XmlElement partie = doc.CreateElement("partie", Fichiers.NS);
        partie.SetAttribute("id", id);
        partie.SetAttribute("playerName", nomJoueur);
        partie.SetAttribute("date", date);
        partie.SetAttribute("score", score);
        partie.SetAttribute("result", resultat);
        getXPath("/g:saves")[0].AppendChild(partie);
        doc.Save(chemin);
    }

    // verifie avec XPath qu'un profil existe : le fichier existe et contient ce nom
    public static bool ProfilExiste(string nomJoueur) {
        string chemin = Fichiers.Profil(nomJoueur);
        if (!File.Exists(chemin))
            return false;
        DOM2Xpath profil = new DOM2Xpath(chemin);
        return profil.getXPath("g", Fichiers.NS, "/g:profile/g:player/g:name[text()='" + nomJoueur + "']").Count > 0;
    }
}

// une partie gagnee
public class PartieGagnee {
    // nom du joueur
    public string Nom { get; }

    // date de la partie
    public string Date { get; }

    // temps
    public string Score { get; }

    // cree une ligne de la liste des meilleurs temps
    public PartieGagnee(string nom, string date, string score) {
        Nom = nom;
        Date = date;
        Score = score;
    }
}