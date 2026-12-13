namespace UniScape;

// chemins des fichiers du projet et espace de noms XML du jeu
public static class Fichiers {
    // espace de noms de tous les fichiers XML du jeu
    public const string NS = "http://www.univ-grenoble-alpes.fr/l3miage/game";

    private static readonly string _racine = TrouverRacine();

    // remonte depuis le programme jusqu'au dossier qui contient le dossier "xml"
    private static string TrouverRacine() {
        string dossier = AppContext.BaseDirectory;
        for (int i = 0; i < 10; i++) {
            if (Directory.Exists(Path.Combine(dossier, "xml")))
                return dossier;
            dossier = Path.GetFullPath(Path.Combine(dossier, ".."));
        }
        return Directory.GetCurrentDirectory();
    }

    // chemin d'un fichier du dossier xml
    public static string Xml(string nom) => Path.Combine(_racine, "xml", nom);

    // chemin d'un schema du dossier xsd
    public static string Xsd(string nom) => Path.Combine(_racine, "xsd", nom);

    // chemin d'une feuille de transformation du dossier xslt
    public static string Xslt(string nom) => Path.Combine(_racine, "xslt", nom);

    // chemin d'une page HTML generee , le dossier html est cree si besoin
    public static string Html(string nom) {
        string dossier = Path.Combine(_racine, "html");
        Directory.CreateDirectory(dossier);
        return Path.Combine(dossier, nom);
    }

    // chemin du fichier profil d'un joueur : xml/profiles/<nom>.xml
    public static string Profil(string nomJoueur) => Path.Combine(_racine, "xml", "profiles", nomJoueur + ".xml");

    // dossier qui contient les profils des joueurs
    public static string DossierProfils() => Path.Combine(_racine, "xml", "profiles");

    // espaces de noms pour la sauvegarde : le namespace du jeu devient l'espace par defaut
    public static System.Xml.Serialization.XmlSerializerNamespaces Espaces() {
        var ns = new System.Xml.Serialization.XmlSerializerNamespaces();
        ns.Add("", NS);
        return ns;
    }
}