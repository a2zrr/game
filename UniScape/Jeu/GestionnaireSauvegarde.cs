namespace UniScape;

// enregistre une partie terminee et cree les profils des joueurs
public static class GestionnaireSauvegarde {

    // cree le profil d'un nouveau joueur : <nom>.xml
    public static void CreerProfil(string nomJoueur) {
        Profile profil = new Profile(new Joueur(nomJoueur, DateTime.Today.ToString("yyyy-MM-dd")));
        new XMLManager<Profile>().Save(Fichiers.Profil(nomJoueur), profil, Fichiers.Espaces());
    }

    // enregistre une partie terminee et met a jour les fichiers
    public static void EnregistrerPartie(string nomJoueur, string score, Resultat resultat) {
        string date = DateTime.Today.ToString("yyyy-MM-dd");
        string resultatXml = resultat == Resultat.Gagnee ? "won" : "lost";

        // 1 save.xml : on ajoute un noeud partie avec le DOM puis on enregistre le fichier
        SauvegardeDOM sauvegarde = new SauvegardeDOM(Fichiers.Xml("save.xml"));
        string id = sauvegarde.ProchainId();
        sauvegarde.AjouterPartie(id, nomJoueur, date, score, resultatXml);

        // 2 profil du joueur : on le charge , on ajoute la partie, on le sauvegarde
        XMLManager<Profile> manager = new XMLManager<Profile>();
        Profile profil = manager.Load(Fichiers.Profil(nomJoueur));
        profil.AjouterPartie(new Partie(id, date, score, resultat));
        manager.Save(Fichiers.Profil(nomJoueur), profil, Fichiers.Espaces());

        // 3 XSLT : la page du joueur, la liste des parties, les meilleurs scores
        XMLUtils.XslTransform(Fichiers.Profil(nomJoueur), Fichiers.Xslt("profile-html.xsl"),
                              Fichiers.Html(nomJoueur + ".html"), "playerName", nomJoueur);
        XMLUtils.XslTransform(Fichiers.Xml("save.xml"), Fichiers.Xslt("games-list.xsl"), Fichiers.Xml("games.xml"));
        XMLUtils.XslTransform(Fichiers.Xml("save.xml"), Fichiers.Xslt("highscores-html.xsl"),
                              Fichiers.Html("highscores.html"));
    }
}