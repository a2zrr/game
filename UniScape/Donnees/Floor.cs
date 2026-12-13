using System.Xml.Serialization;

namespace UniScape;

// un etage du jeu
[XmlRoot("floor", Namespace = Fichiers.NS)]
[Serializable]
public class Floor {
    // nom de l'etage
    [XmlAttribute("name")]
    public string _Nom { get; init; } = "";

    // le sol 
    [XmlArray("ground")]
    [XmlArrayItem("area")]
    public List<Zone> _Sol { get; init; } = new List<Zone>();

    // les lumieres et les ombres
    [XmlArray("effects")]
    [XmlArrayItem("effect")]
    public List<Placement> _Effets { get; init; } = new List<Placement>();

    // les murs
    [XmlArray("walls")]
    [XmlArrayItem("area", typeof(Zone))]
    [XmlArrayItem("wall", typeof(Placement))]
    public List<Placement> _Murs { get; init; } = new List<Placement>();

    // les objets accroches aux murs
    [XmlArray("wallObjects")]
    [XmlArrayItem("wallObject")]
    public List<Placement> _ObjetsMur { get; init; } = new List<Placement>();

    // les salles de classe avec leurs meubles
    [XmlArray("rooms")]
    [XmlArrayItem("room")]
    public List<Salle> _Salles { get; init; } = new List<Salle>();

    // les meubles du couloir
    [XmlArray("corridor")]
    [XmlArrayItem("furniture")]
    public List<Placement> _Couloir { get; init; } = new List<Placement>();

    // les objets a ramasser
    [XmlArray("items")]
    [XmlArrayItem("item")]
    public List<Placement> _Objets { get; init; } = new List<Placement>();

    // le joueur et les gardes
    [XmlElement("characters")]
    public Personnages _Personnages { get; set; } = new Personnages();
}

// un objet place sur l'etage 
public class Placement {
    // nom de l'asset
    [XmlAttribute("asset")]
    public string _Asset { get; set; } = "";

    // position horizontale en pixels
    [XmlAttribute("x")]
    public int _X { get; set; }

    // position verticale en pixels
    [XmlAttribute("y")]
    public int _Y { get; set; }
}

// une zone de tuiles
public class Zone : Placement {
    // nombre de colonnes
    [XmlAttribute("columns")]
    public int _Colonnes { get; set; }

    // nombre de lignes
    [XmlAttribute("rows")]
    public int _Lignes { get; set; }
}

// un garde : il patrouille entre (x, y) et (toX, toY)
public class PlacementGarde : Placement {
    // abscisse de l'autre point de patrouille
    [XmlAttribute("toX")]
    public int _ToX { get; set; }

    // ordonnee de l'autre point de patrouille
    [XmlAttribute("toY")]
    public int _ToY { get; set; }
}

// une salle de classe avec ses meubles
public class Salle {
    // nom de la salle
    [XmlAttribute("name")]
    public string _Nom { get; set; } = "";

    // les meubles de la salle
    [XmlElement("furniture")]
    public List<Placement> _Meubles { get; set; } = new List<Placement>();
}

// les personnages de l'etage 
public class Personnages {
    // le joueur au depart
    [XmlElement("player")]
    public PlacementJoueur _Joueur { get; set; } = new PlacementJoueur();

    // les gardes
    [XmlElement("guard")]
    public List<PlacementGarde> _Gardes { get; set; } = new List<PlacementGarde>();
}

// le joueur au depart
public class PlacementJoueur : Placement {
    // direction de depart, down par defaut
    [XmlAttribute("direction")]
    public string _Direction { get; set; } = "down";
}