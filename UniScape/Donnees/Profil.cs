using System.Text.RegularExpressions;
using System.Xml.Serialization;

namespace UniScape;

// le profil d'un joueur
[XmlRoot("profile", Namespace = Fichiers.NS)]
[Serializable]
public class Profile {
    // le joueur info : identifiant, nom, date de creation
    [XmlElement("player")]
    public Joueur _Joueur { get; set; } = new Joueur();

    // liste de toutes les parties de ce joueur
    [XmlArray("parties")]
    [XmlArrayItem("partie")]
    public List<Partie> _Parties { get; set; } = new List<Partie>();

    // constructeur vide pour xmlserializer
    public Profile() { }

    // cree un profil vide pour ce joueur
    public Profile(Joueur joueur) {
        _Joueur = joueur;
    }

    // ajoute une partie terminee au profil
    public void AjouterPartie(Partie partie) {
        _Parties.Add(partie);
    }
}

// le joueur
[Serializable]
public class Joueur {
    // identifiant du joueur
    [XmlAttribute("id")]
    public string _Id { get; init; } = "";

    private string _nom = "";

    // nom du joueur : lettres, chiffres, _ ou - (1 a 16 caracteres), car le nom sert de nom de fichier
    [XmlElement("name")]
    public string _Name {
        get => _nom;
        set {
            if (value == null || !Regex.IsMatch(value, @"^[A-Za-z0-9_\-]{1,16}$"))
                throw new System.Exception("Invalid value: the name must be 1 to 16 characters (letters, digits, _ or -)");
            _nom = value;
        }
    }

    // date de creation du profil
    [XmlElement("created")]
    public string _Created { get; init; } = "";

    // constructeur vide
    public Joueur() { }

    // cree un joueur : l'identifiant est "player-" suivi du nom
    public Joueur(string nom, string dateCreation) {
        _Id = "player-" + nom;
        _Created = dateCreation;
        _Name = nom;
    }
}

// resultat d'une partie
public enum Resultat {
    // le joueur est sorti du dernier etage
    [XmlEnum("won")]
    Gagnee,

    // le joueur a ete attrape
    [XmlEnum("lost")]
    Perdue
}

// une partie terminee , rangee dans le profil du joueur
[Serializable]
public class Partie {
    // identifiant de la partie ex : game-001
    [XmlAttribute("id")]
    public string _Id { get; init; } = "";

    // date de la partie
    [XmlAttribute("date")]
    public string _Date { get; init; } = "";

    // resultat de la partie (enum)
    [XmlAttribute("result")]
    public Resultat _Resultat { get; init; }

    // fichier de sauvegarde global
    [XmlAttribute("saveFile")]
    public string _FichierSauvegarde { get; init; } = "save.xml";

    // temps de la partie
    [XmlAttribute("score")]
     public string _Score { get; init; } = "";

    // constructeur vide
    public Partie() { }

    // cree une partie terminee
    public Partie(string id, string date, string score, Resultat resultat) {
        _Id = id;
        _Date = date;
        _Score = score;
        _Resultat = resultat;
    }

    // texte court : date, temps et resultat
    public override string ToString() => _Date + " - " + _Score + " - " + _Resultat;
}