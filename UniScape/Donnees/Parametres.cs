using System.Xml.Serialization;

namespace UniScape;

// les reglages du jeu
[XmlRoot("game", Namespace = Fichiers.NS)]
[Serializable]
public class GameSettings {
    // liste des fichiers d'etages
    [XmlArray("floors")]
    [XmlArrayItem("floor")]
    public List<FichierEtage> _Etages { get; init; } = new List<FichierEtage>();

    // reglages du joueur
    [XmlElement("player")]
    public ParametresJoueur _Joueur { get; init; } = new ParametresJoueur();

    // reglages des gardes
    [XmlElement("guard")]
    public ParametresGarde _Garde { get; init; } = new ParametresGarde();

    // reglages des cameras
    [XmlElement("camera")]
    public ParametresCamera _Camera { get; init; } = new ParametresCamera();
}

// un fichier d'etage
public class FichierEtage {
    // nom du fichier
    [XmlAttribute("file")]
    public string _Fichier { get; init; } = "";
}

// reglages du joueur
public class ParametresJoueur {
    // vitesse (pixels par seconde)
    [XmlAttribute("speed")]
    public int _Vitesse { get; init; }

    // pourcentage de vitesse donne par le cafe
    [XmlAttribute("coffeeBoost")]
    public int _BoostCafe { get; init; }

    // duree de l'effet du cafe en secondes
    [XmlAttribute("coffeeTime")]
    public int _DureeCafe { get; init; }
}

// reglages des gardes
public class ParametresGarde {
    // vitesse
    [XmlAttribute("speed")]
    public int _Vitesse { get; init; }

    // distance maximale de vue en pixels
    [XmlAttribute("visionRange")]
    public int _Portee { get; init; }

    // angle total du cone de vue en degres
    [XmlAttribute("visionAngle")]
    public double _Angle { get; init; }

    // temps passe dans le cone avant d'etre attrape en millisecondes
    [XmlAttribute("suspicionTime")]
    public int _TempsSuspicion { get; init; }

    // distance a partir de laquelle le garde attrape tout de suite en pixel
    [XmlAttribute("touchDistance")]
    public int _DistanceContact { get; init; }
}

// reglages des cameras de surveillance
public class ParametresCamera {
    // distance maximale de vue (pixels)
    [XmlAttribute("visionRange")]
    public int _Portee { get; init; }

    // angle total du cone de vue (degres)
    [XmlAttribute("visionAngle")]
    public double _Angle { get; init; }

    // temps dans le cone avant d'etre attrape (millisecondes)
    [XmlAttribute("suspicionTime")]
    public int _TempsSuspicion { get; init; }
}