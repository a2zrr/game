using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Content;
using Microsoft.Xna.Framework.Graphics;

namespace UniScape;

// un etage en cours de jeu 
// il est construit a partir des donnees XML Floor, assets.xml, game.xml
public class Niveau {
    private readonly List<Sprite> _sols = new List<Sprite>();
    private readonly List<Sprite> _effets = new List<Sprite>();
    private readonly List<Sprite> _murs = new List<Sprite>();
    private readonly List<Sprite> _objetsMur = new List<Sprite>();
    private readonly List<Sprite> _meubles = new List<Sprite>(); 
    private readonly List<Sprite> _meublesSol = new List<Sprite>();
    private readonly List<Item> _items = new List<Item>();
    private readonly List<Creature> _creatures = new List<Creature>();
    private readonly List<Rectangle> _solides = new List<Rectangle>();
    private readonly string _nom;
    private readonly Player _joueur;
    private Rectangle _escalier;
    private Rectangle _sortie;
    private bool _aEscalier;
    private bool _aSortie;
    public string _Nom => _nom;     // nom de l'etage
    public List<Rectangle> _SolidesEtage => _solides;  // les zones solides de l'etage 
    public Player _Joueur => _joueur;    // le joueur de cet etage,
    public List<Creature> _Creatures => _creatures;     // les gardes et les cameras

    // construit l'etage
    public Niveau(Floor donnees, Dictionary<string, InfoAsset> assets, ContentManager contenu, GameSettings reglages) {
        _nom = donnees._Nom;

        _solides.AddRange(Collisions.SolidesDe(donnees, assets));

        foreach (Zone zone in donnees._Sol)
            AjouterZone(zone, assets, contenu, _sols);
        
        // les lumieres
        foreach (Placement effet in donnees._Effets)
            AjouterPlacement(effet, assets, contenu, _effets);

        // les murs
        foreach (Placement mur in donnees._Murs) {
            if (mur is Zone zone)
                AjouterZone(zone, assets, contenu, _murs);
            else
                AjouterPlacement(mur, assets, contenu, _murs);
        }

        // les objets muraux : les tableaux sont des sprites, les cameras sont des creatures
        foreach (Placement objet in donnees._ObjetsMur) {
            if (objet._Asset == "camera")
                AjouterCamera(objet, assets, contenu, reglages);
            else
                AjouterPlacement(objet, assets, contenu, _objetsMur);
        }

        // les meubles des salles et du couloir
        foreach (Salle salle in donnees._Salles) {
            foreach (Placement meuble in salle._Meubles)
                AjouterMeuble(meuble, assets, contenu);
        }
        foreach (Placement meuble in donnees._Couloir)
            AjouterMeuble(meuble, assets, contenu);

        // les objets a ramasser
        foreach (Placement objet in donnees._Objets) {
            InfoAsset info = assets[objet._Asset];
            TypeItem type = objet._Asset == "key" ? TypeItem.Cle : TypeItem.Cafe;
            _items.Add(new Item(type, Texture(contenu, objet._Asset), new Vector2(objet._X, objet._Y),
                                info._Largeur, info._Hauteur));
        }

        // le joueur
        Personnages personnages = donnees._Personnages;
        InfoAsset infoJoueur = assets[personnages._Joueur._Asset];
        int largeurCaseJoueur = infoJoueur._Largeur / 4;   // la feuille a 4 cadres de meme largeur
        _joueur = new Player(Texture(contenu, personnages._Joueur._Asset),
                             new Vector2(personnages._Joueur._X, personnages._Joueur._Y),
                             largeurCaseJoueur, infoJoueur._Hauteur,
                             reglages._Joueur._Vitesse, 0.2f, 0.15f);
        _joueur._ZoneCollision = infoJoueur._Empreinte;
        _joueur.DefinirDirection(personnages._Joueur._Direction);

        // les gardes
        foreach (PlacementGarde garde in personnages._Gardes)
            AjouterGarde(garde, assets, contenu, reglages);
    }

    // ajoute un sprite fixe
    private void AjouterPlacement(Placement p, Dictionary<string, InfoAsset> assets, ContentManager contenu, List<Sprite> liste) {
        InfoAsset info = assets[p._Asset];
        liste.Add(new Sprite(Texture(contenu, p._Asset), new Vector2(p._X, p._Y), info._Largeur, info._Hauteur,
                             new Rectangle(0, 0, info._Largeur, info._Hauteur)));
    }

    // ajoute une zone : columns x rows tuiles de l'asset, a partir de (x, y)
    private void AjouterZone(Zone zone, Dictionary<string, InfoAsset> assets, ContentManager contenu, List<Sprite> liste) {
        InfoAsset info = assets[zone._Asset];
        for (int c = 0; c < zone._Colonnes; c++) {
            for (int l = 0; l < zone._Lignes; l++) {
                Placement tuile = new Placement { _Asset = zone._Asset, _X = zone._X + c * info._Largeur, _Y = zone._Y + l * info._Hauteur };
                AjouterPlacement(tuile, assets, contenu, liste);
            }
        }
    }

    // ajoute un meuble affiche 
    private void AjouterMeuble(Placement meuble, Dictionary<string, InfoAsset> assets, ContentManager contenu) {
        InfoAsset info = assets[meuble._Asset];
        // un meuble solide est trie avec les personnages ; un meuble au sol est dessine dessous
        if (info._Solide)
            AjouterPlacement(meuble, assets, contenu, _meubles);
        else
            AjouterPlacement(meuble, assets, contenu, _meublesSol);
        if (meuble._Asset == "stairs") {
            _escalier = new Rectangle(meuble._X, meuble._Y, info._Largeur, info._Hauteur);
            _aEscalier = true;
        }
        if (meuble._Asset == "exit") {
            _sortie = new Rectangle(meuble._X, meuble._Y, info._Largeur, info._Hauteur);
            _aSortie = true;
        }
    }

    // ajoute une camera : c'est une creature qui balaie son cone de vue
    private void AjouterCamera(Placement p, Dictionary<string, InfoAsset> assets, ContentManager contenu, GameSettings reglages) {
        InfoAsset info = assets[p._Asset];
        int largeurCase = info._Largeur / 4;   // la feuille a 4 cadres de 32 px
        Creature camera = new Creature(TypeCreature.Camera, Texture(contenu, p._Asset),
                                       new Vector2(p._X, p._Y), largeurCase, info._Hauteur,
                                       new Rectangle(0, 0, largeurCase, info._Hauteur),
                                       0f, Texture(contenu, "fx_camera_cone"),
                                       new Vector2(largeurCase / 2f, info._Hauteur));   // les yeux : bas de la camera
        camera.DefinirVision(reglages._Camera._Portee, reglages._Camera._Angle, reglages._Camera._TempsSuspicion, 0);
        // la camera regarde vers le bas de la salle, et balaie 0.6 radian de chaque cote
        camera.DefinirBalayage(MathHelper.PiOver2, 0.6f);
        _creatures.Add(camera);
    }

    // ajoute un garde
    private void AjouterGarde(PlacementGarde garde, Dictionary<string, InfoAsset> assets, ContentManager contenu, GameSettings reglages) {
        InfoAsset info = assets[garde._Asset];
        int largeurCase = info._Largeur / 4;   // la feuille a 4 cadres (bas, gauche, droite, haut)
        Creature gardien = new Creature(TypeCreature.Gardien, Texture(contenu, garde._Asset),
                                        new Vector2(garde._X, garde._Y), largeurCase, info._Hauteur,
                                        new Rectangle(0, 0, largeurCase, info._Hauteur),
                                        reglages._Garde._Vitesse, Texture(contenu, "fx_flashlight_cone"),
                                        new Vector2(largeurCase / 2f, 18));   // les yeux : haut du corps
        gardien._ZoneCollision = info._Empreinte;
        gardien.DefinirVision(reglages._Garde._Portee, reglages._Garde._Angle,
                              reglages._Garde._TempsSuspicion, reglages._Garde._DistanceContact);
        gardien.DefinirPatrouille(new Vector2(garde._ToX, garde._ToY));
        _creatures.Add(gardien);
    }

    // charge la texture depuis le Content
    private static Texture2D Texture(ContentManager contenu, string nom) {
        string dossier = nom.StartsWith("fx_") ? "fx/" : "png/";
        return contenu.Load<Texture2D>(dossier + nom);
    }

    // fait avancer le joueur et les gardes/cameras d'un pas de temps ; renvoie vrai si le joueur est attrape
    // dt : temps ecoule (secondes) ; facteurVitesse : 1 normal, plus si le joueur a bu du cafe
    public bool MettreAJour(float dt, float facteurVitesse) {
        _joueur.MettreAJour(dt, _solides, facteurVitesse);

        bool attrape = false;
        Vector2 centre = _joueur.Centre;
        foreach (Creature creature in _creatures) {
            // on met a jour toutes les creatures (pas de arret au premier attrape)
            if (creature.MettreAJour(dt, _solides, _solides, centre))
                attrape = true;
        }
        return attrape;
    }

    // ramasse les objets que le joueur touche ; renvoie les types ramasses ce tour-ci
    public List<TypeItem> RamasserItems() {
        List<TypeItem> ramasses = new List<TypeItem>();
        foreach (Item item in _items) {
            if (!item._Pris && item._Rect.Intersects(_joueur.BoiteCollision)) {
                item._Pris = true;
                ramasses.Add(item._Type);
            }
        }
        return ramasses;
    }

    // vrai si le joueur touche les escaliers
    public bool JoueurSurEscalier() => _aEscalier && _escalier.Intersects(_joueur.BoiteCollision);

    // vrai si le joueur touche la sortie
    public bool JoueurSurSortie() => _aSortie && _sortie.Intersects(_joueur.BoiteCollision);

    // dessine seulement le decor
    public void DessinerDecor(SpriteBatch spriteBatch) {
        foreach (Sprite s in _sols) s.Draw(spriteBatch);
        foreach (Sprite s in _effets) s.Draw(spriteBatch);
        foreach (Sprite s in _murs) s.Draw(spriteBatch);
        foreach (Sprite s in _objetsMur) s.Draw(spriteBatch);
        foreach (Creature c in _creatures) {
            if (c._Type == TypeCreature.Camera)
                c.Draw(spriteBatch);
        }
        foreach (Sprite s in _meublesSol) s.Draw(spriteBatch);
        foreach (Sprite s in _meubles) s.Draw(spriteBatch);
        foreach (Item item in _items) {
            if (!item._Pris)
                item.Draw(spriteBatch);
        }
    }

    // dessine l'etage dans l'ordre des couches, puis les cones de lumiere
    public void Dessiner(SpriteBatch spriteBatch) {
        foreach (Sprite s in _sols) s.Draw(spriteBatch);
        foreach (Sprite s in _effets) s.Draw(spriteBatch);
        foreach (Sprite s in _murs) s.Draw(spriteBatch);
        foreach (Sprite s in _objetsMur) s.Draw(spriteBatch);
        foreach (Creature c in _creatures) {
            if (c._Type == TypeCreature.Camera)
                c.Draw(spriteBatch);
        }
        // les meubles au sol (escaliers, sortie)
        foreach (Sprite s in _meublesSol) s.Draw(spriteBatch);
        foreach (Item item in _items) {
            if (!item._Pris)
                item.Draw(spriteBatch);
        }

        // les meubles solides et les personnages sont tries par le bas de leur image :
        List<Sprite> scene = new List<Sprite>(_meubles);
        scene.Add(_joueur);
        foreach (Creature c in _creatures) {
            if (c._Type == TypeCreature.Gardien)
                scene.Add(c);
        }
        scene.Sort((a, b) => a._Rect.Bottom.CompareTo(b._Rect.Bottom));
        foreach (Sprite s in scene) s.Draw(spriteBatch);

        foreach (Creature c in _creatures)
            c.DessinerCone(spriteBatch);
    }
}