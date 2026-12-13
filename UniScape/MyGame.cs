using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Microsoft.Xna.Framework.Input;

namespace UniScape;

// les etats du jeu
public enum EtatJeu {
    Menu, Scores, Jeu, Pause, Perdu, Gagne
}

// le jeu UniScape : le menu, les meilleures parties, la partie, la pause et la fin
public class MyGame : Game {
    private const int LargeurEcran = 1280;
    private const int HauteurEcran = 720;
    private const int LongueurNomMax = 16;
    private const int DebutBandeau = 680;   // le bandeau d'information est dans la marge du bas (y 680 a 720)

    // couleurs des ecrans (menu, meilleures parties, fin)
    private static readonly Color Or = new Color(255, 215, 0);
    private static readonly Color BleuClair = new Color(135, 206, 250);
    private static readonly Color GrisClair = new Color(211, 211, 211);
    private static readonly Color Gris = new Color(128, 128, 128);

    private readonly GraphicsDeviceManager _graphics;
    private SpriteBatch _spriteBatch;
    private PolicePixel _police;
    private Texture2D _pixel;

    private GameSettings _reglages;
    private Dictionary<string, InfoAsset> _assets;
    private List<Floor> _donneesEtages = new List<Floor>();
    private Niveau _niveau;
    private Niveau _fond;      // etage 1 affiche en fond du menu (comme au debut du jeu)
    private int _indexEtage;

    private EtatJeu _etat = EtatJeu.Menu;
    private string _nomSaisi = "";
    private string _nomJoueur = "";
    private string _messageMenu = "";
    private string _tempsFinal = "";
    private string _raison = "";  // la cause de la fin : garde, camera ou sortie
    private List<PartieGagnee> _meilleures = new List<PartieGagnee>();

    private float _tempsEcoule;   // temps de la partie, en secondes
    private float _tempsCafe;     // temps de cafe restant, en secondes
    private bool _aLaCle;         // vrai si la cle de cet etage est prise
    private string _message = ""; // message court affiche en bas de l'ecran
    private float _tempsMessage;  // duree restante du message, en secondes
    private bool _afficherCollisions; // touche F3 : on dessine les zones de collision en rouge

    private KeyboardState _clavierPrecedent;

    // cree la fenetre du jeu
    public MyGame() {
        _graphics = new GraphicsDeviceManager(this);
        Content.RootDirectory = "Content";
        IsMouseVisible = true;
        Window.Title = "UniScape";
        Window.TextInput += SaisieTexte;
    }

    // regle la taille de la fenetre a 1280 x 720
    protected override void Initialize() {
        _graphics.PreferredBackBufferWidth = LargeurEcran;
        _graphics.PreferredBackBufferHeight = HauteurEcran;
        _graphics.ApplyChanges();
        base.Initialize();
    }

    // charge les textures, la police, les reglages, les assets et les etages (avec validation XML)
    protected override void LoadContent() {
        _spriteBatch = new SpriteBatch(GraphicsDevice);
        _pixel = new Texture2D(GraphicsDevice, 1, 1);
        _pixel.SetData(new[] { Color.White });
        _police = new PolicePixel(_pixel);

        // validation au demarrage 
        XMLUtils.ValidateXmlFile(Fichiers.NS, Fichiers.Xsd("game.xsd"), Fichiers.Xml("game.xml")).Wait();
        _reglages = new XMLManager<GameSettings>().Load(Fichiers.Xml("game.xml"));

        XMLUtils.ValidateXmlFile(Fichiers.NS, Fichiers.Xsd("assets.xsd"), Fichiers.Xml("assets.xml")).Wait();
        _assets = LecteurAssets.Lire(Fichiers.Xml("assets.xml"));

        foreach (FichierEtage fichier in _reglages._Etages) {
            XMLUtils.ValidateXmlFile(Fichiers.NS, Fichiers.Xsd("floor.xsd"), Fichiers.Xml(fichier._Fichier)).Wait();
            _donneesEtages.Add(new XMLManager<Floor>().Load(Fichiers.Xml(fichier._Fichier)));
        }

        // le fond du menu
        _fond = new Niveau(_donneesEtages[0], _assets, Content, _reglages);
        base.LoadContent();
    }

    // lit le clavier selon l'etat du jeu
    protected override void Update(GameTime gameTime) {
        KeyboardState clavier = Keyboard.GetState();
        float dt = (float)gameTime.ElapsedGameTime.TotalSeconds;

        if (Presse(clavier, Keys.F3))
            _afficherCollisions = !_afficherCollisions;

        switch (_etat) {
            case EtatJeu.Menu:
                MettreAJourMenu(clavier);
                break;
            case EtatJeu.Scores:
                if (Presse(clavier, Keys.Escape)) _etat = EtatJeu.Menu;
                break;
            case EtatJeu.Jeu:
                MettreAJourJeu(clavier, dt);
                break;
            case EtatJeu.Pause:
                if (Presse(clavier, Keys.P)) _etat = EtatJeu.Jeu;
                else if (Presse(clavier, Keys.Escape)) RetourMenu();
                break;
            default:
                // fin de partie : Entree rejoue la partie, Echap revient au menu
                if (Presse(clavier, Keys.Enter)) DemarrerPartie(_nomJoueur);
                else if (Presse(clavier, Keys.Escape)) RetourMenu();
                break;
        }

        _clavierPrecedent = clavier;
        base.Update(gameTime);
    }

    // dessine la fenetre selon l'etat du jeu
    protected override void Draw(GameTime gameTime) {
        GraphicsDevice.Clear(new Color(18, 24, 38));
        _spriteBatch.Begin(samplerState: SamplerState.PointClamp);

        switch (_etat) {
            case EtatJeu.Menu:
                DessinerMenu();
                break;
            case EtatJeu.Scores:
                DessinerScores();
                break;
            case EtatJeu.Jeu:
            case EtatJeu.Pause:
                DessinerJeu();
                if (_etat == EtatJeu.Pause)
                    DessinerPause();
                break;
            default:
                DessinerFin();
                break;
        }

        _spriteBatch.End();
        base.Draw(gameTime);
    }

    // ---------------------------------------------------------------- menu

    // vrai si la touche vient d'etre appuyee 
    private bool Presse(KeyboardState clavier, Keys touche) {
        return clavier.IsKeyDown(touche) && !_clavierPrecedent.IsKeyDown(touche);
    }

    // le menu : on tape le nom, Entree pour jouer, TAB pour les meilleures parties, Echap pour quitter
    private void MettreAJourMenu(KeyboardState clavier) {
        if (Presse(clavier, Keys.Escape)) {
            Exit();
            return;
        }
        if (Presse(clavier, Keys.Tab)) {
            ChargerMeilleures();
            _etat = EtatJeu.Scores;
            return;
        }
        if (Presse(clavier, Keys.Back) && _nomSaisi.Length > 0) {
            _nomSaisi = _nomSaisi.Substring(0, _nomSaisi.Length - 1);
        }
        if (Presse(clavier, Keys.Enter)) {
            if (_nomSaisi.Length == 0)
                _messageMenu = "Type your name before playing.";
            else
                DemarrerPartie(_nomSaisi);
        }
    }

    // ajoute la lettre tapee au nom
    private void SaisieTexte(object sender, TextInputEventArgs e) {
        if (_etat != EtatJeu.Menu)
            return;
        char c = e.Character;
        bool lettreOk = c < 128 && (char.IsLetterOrDigit(c) || c == '_' || c == '-');
        if (lettreOk && _nomSaisi.Length < LongueurNomMax)
            _nomSaisi += c;
    }

    // lance une partie
    private void DemarrerPartie(string nom) {
        if (!File.Exists(Fichiers.Profil(nom))) {
            GestionnaireSauvegarde.CreerProfil(nom);
            Console.WriteLine("New profile created: " + nom);
        }
        else if (!SauvegardeDOM.ProfilExiste(nom)) {
            _messageMenu = "The profile of " + nom + " is invalid (see xml/profiles).";
            return;
        }

        _nomJoueur = nom;
        _tempsEcoule = 0f;
        _tempsCafe = 0f;
        _messageMenu = "";
        ChargerEtage(0);
        _etat = EtatJeu.Jeu;
    }

    // charge un etage 
    private void ChargerEtage(int index) {
        _indexEtage = index;
        _niveau = new Niveau(_donneesEtages[index], _assets, Content, _reglages);
        _aLaCle = false;
        _tempsCafe = 0f;
        AfficherMessage(_niveau._Nom + ": take the key!", 3f);
    }

    // retourne au menu
    private void RetourMenu() {
        _etat = EtatJeu.Menu;
        _nomSaisi = _nomJoueur;
        _messageMenu = "";
    }

    // lit les 10 meilleures parties gagnees dans save.xml (pour le tableau TAB et la fin)
    private void ChargerMeilleures() {
        _meilleures = new SauvegardeDOM(Fichiers.Xml("save.xml")).MeilleuresParties(10);
    }

    // ---------------------------------------------------------------- partie

    // une image de partie : mouvements, objets, cafe, sortie, escaliers et attrapes
    private void MettreAJourJeu(KeyboardState clavier, float dt) {
        if (Presse(clavier, Keys.P)) {
            _etat = EtatJeu.Pause;
            return;
        }
        if (Presse(clavier, Keys.Escape)) {
            RetourMenu();
            return;
        }

        _tempsEcoule += dt;
        if (_tempsCafe > 0f) _tempsCafe -= dt;
        if (_tempsMessage > 0f) _tempsMessage -= dt;

        // le cafe multiplie la vitesse
        float facteur = _tempsCafe > 0f ? _reglages._Joueur._BoostCafe / 100f : 1f;
        bool attrape = _niveau.MettreAJour(dt, facteur);
        if (attrape) {
            FinDePartie(Resultat.Perdue, RaisonAttrape());
            return;
        }

        foreach (TypeItem type in _niveau.RamasserItems()) {
            if (type == TypeItem.Cle) {
                _aLaCle = true;
                AfficherMessage("You have the key!", 2f);
            }
            else {
                _tempsCafe = _reglages._Joueur._DureeCafe;
                AfficherMessage("Coffee! You move faster.", 2f);
            }
        }

        // la sortie
        if (_niveau.JoueurSurSortie()) {
            if (_aLaCle)
                FinDePartie(Resultat.Gagnee, "YOU GOT OUT WITHOUT BEING SEEN");
            else
                AfficherMessage("The exit is locked: you need the key!", 0.5f);
            return;
        }

        // les escaliers
        if (_niveau.JoueurSurEscalier()) {
            if (!_aLaCle)
                AfficherMessage("You need the key to go down!", 0.5f);
            else if (_indexEtage + 1 < _donneesEtages.Count)
                ChargerEtage(_indexEtage + 1);
        }
    }

    // la cause de la capture
    private string RaisonAttrape() {
        foreach (Creature c in _niveau._Creatures) {
            if (c._EnAlerte)
                return c._Type == TypeCreature.Camera ? "A CAMERA SAW YOU" : "A GUARD GRABBED YOU";
        }
        return "A GUARD GRABBED YOU";
    }

    // affiche un message en bas de l'ecran pendant la duree donnee (secondes)
    private void AfficherMessage(string texte, float duree) {
        _message = texte;
        _tempsMessage = duree;
    }

    // termine la partie : calcule le temps, enregistre la partie, lit les meilleurs temps
    private void FinDePartie(Resultat resultat, string raison) {
        _tempsFinal = FormaterTemps(_tempsEcoule);
        _raison = raison;
        _etat = resultat == Resultat.Gagnee ? EtatJeu.Gagne : EtatJeu.Perdu;
        try {
            GestionnaireSauvegarde.EnregistrerPartie(_nomJoueur, _tempsFinal, resultat);
        }
        catch (Exception e) {
            Console.WriteLine("ERROR: the game could not be saved: " + e.Message);
        }
        ChargerMeilleures();
    }

    // formate un temps en secondes au format MM:SS:fff (minutes:secondes:millisecondes)
    private static string FormaterTemps(float secondes) {
        int total = (int)Math.Round(secondes * 1000f);
        int minutes = total / 60000;
        int sec = (total % 60000) / 1000;
        int ms = total % 1000;
        return minutes.ToString("00") + ":" + sec.ToString("00") + ":" + ms.ToString("000");
    }

    // ---------------------------------------------------------------- dessin

    // ecrit un texte avec son coin haut gauche en (x, y)
    private void Texte(string texte, int x, int y, Color couleur, int echelle = 2) {
        _police.Ecrire(_spriteBatch, texte, x, y, couleur, echelle);
    }

    // ecrit un texte centre sur x = 640, son haut a la hauteur y
    private void TexteCentre(string texte, int y, Color couleur, int echelle = 2) {
        _police.EcrireCentre(_spriteBatch, texte, y, couleur, echelle);
    }

    // remplit un rectangle 
    private void Remplir(int x, int y, int largeur, int hauteur, Color couleur) {
        _spriteBatch.Draw(_pixel, new Rectangle(x, y, largeur, hauteur), couleur);
    }

    // trace le contour d'un rectangle d'un pixel d'epaisseur (pour F3)
    private void Contour(Rectangle r, Color couleur) {
        Remplir(r.X, r.Y, r.Width, 1, couleur);
        Remplir(r.X, r.Bottom - 1, r.Width, 1, couleur);
        Remplir(r.X, r.Y, 1, r.Height, couleur);
        Remplir(r.Right - 1, r.Y, 1, r.Height, couleur);
    }

    // F3 : contour rouge des zones solides, du joueur et des gardes
    private void DessinerCollisions() {
        foreach (Rectangle solide in _niveau._SolidesEtage)
            Contour(solide, Color.Red);
        Contour(_niveau._Joueur.BoiteCollision, Color.Red);
        foreach (Creature c in _niveau._Creatures) {
            if (c._Type == TypeCreature.Gardien)
                Contour(c.BoiteCollision, Color.Red);
        }
    }

    // fond des ecrans menu et tableau : le premier etage sans personnages, a 40 % de sa luminosite
    private void DessinerFond() {
        _fond.DessinerDecor(_spriteBatch);
        Remplir(0, 0, LargeurEcran, HauteurEcran, new Color(0, 0, 0, 153));
    }

    // le menu : titre, phrase d'accroche, nom du joueur, commandes et aide
    private void DessinerMenu() {
        DessinerFond();

        TexteCentre("UNISCAPE", 90, Or, 12);
        TexteCentre("LOCKED IN THE UNIVERSITY AT NIGHT. GET OUT WITHOUT BEING SEEN.", 200, Color.White, 2);
        TexteCentre("YOUR NAME: " + _nomSaisi + "_", 260, BleuClair, 4);
        TexteCentre("ENTER: NEW GAME     TAB: HI-SCORES     ESC: QUIT", 340, Color.White, 3);

        // les 5 lignes d'aide
        string[] aide = {
            "MOVE WITH THE ARROWS OR Z Q S D",
            "STAY OUT OF THE FLASHLIGHTS AND THE CAMERA CONES",
            "A GUARD CATCHES YOU IF YOU GET TOO CLOSE",
            "THE KEY OF EACH FLOOR OPENS THE STAIRS, THEN THE EXIT",
            "THE COFFEE MAKES YOU FASTER FOR A FEW SECONDS"
        };
        int[] hauteurs = { 420, 450, 480, 510, 540 };
        for (int i = 0; i < aide.Length; i++)
            TexteCentre(aide[i], hauteurs[i], GrisClair, 2);

        if (_messageMenu != "")
            TexteCentre(_messageMenu, 600, new Color(240, 138, 138), 2);
    }

    // une ligne des meilleures parties : "1. NAME   02:05:250   2026-11-20", centree
    private void LigneScore(int rang, PartieGagnee partie, int y, Color couleur) {
        string ligne = (rang + 1) + ". " + partie.Nom + "   " + partie.Score + "   " + partie.Date;
        TexteCentre(ligne, y, couleur, 3);
    }

    // le tableau TAB : les 10 meilleures parties gagnees, du meilleur temps au moins bon
    private void DessinerScores() {
        DessinerFond();

        TexteCentre("HI-SCORES", 60, Or, 8);
        TexteCentre("BEST WON GAMES", 160, BleuClair, 3);
        if (_meilleures.Count == 0) {
            TexteCentre("NO ESCAPE YET", 220, GrisClair, 3);
        }
        else {
            for (int i = 0; i < _meilleures.Count; i++)
                LigneScore(i, _meilleures[i], 220 + i * 30, Or);
        }

        TexteCentre("ESC: MENU", 600, Color.White, 3);
    }

    // dessine l'etage, les alertes (!) et les zones de collision (F3)
    private void DessinerScene() {
        _niveau.Dessiner(_spriteBatch);

        // le "!" au-dessus du garde ou de la camera qui vient d'attraper le joueur
        foreach (Creature c in _niveau._Creatures) {
            if (c._EnAlerte)
                Texte("!", (int)c._Position.X + 12, (int)c._Position.Y - 34, Color.Red, 3);
        }

        if (_afficherCollisions)
            DessinerCollisions();
    }

    // dessine la scene de jeu et le bandeau d'information dans la marge du bas
    private void DessinerJeu() {
        DessinerScene();

        // bandeau du bas : temps, cle, cafe, etage (la scene n'est pas recouverte)
        Remplir(0, DebutBandeau, LargeurEcran, HauteurEcran - DebutBandeau, new Color(0, 0, 0, 200));
        Texte("TIME " + FormaterTemps(_tempsEcoule), 16, 692, Color.White);
        Texte("KEY: " + (_aLaCle ? "YES" : "NO"), 380, 692, _aLaCle ? Color.LightGreen : Color.Orange);
        string cafe = _tempsCafe > 0f ? "COFFEE: " + _tempsCafe.ToString("0.0") + " S" : "COFFEE: -";
        Texte(cafe, 640, 692, new Color(246, 209, 126));
        Texte(_niveau._Nom, 960, 692, new Color(101, 200, 169));

        if (_tempsMessage > 0f)
            TexteCentre(_message, 630, Color.White, 2);
    }

    // dessine l'ecran de pause, par dessus la partie
    private void DessinerPause() {
        Remplir(0, 0, LargeurEcran, HauteurEcran, new Color(0, 0, 0, 170));
        TexteCentre("PAUSE", 340, Color.White, 2);
        TexteCentre("P: RESUME     ESC: MENU", 380, GrisClair, 2);
    }

    // dessine l'ecran de fin : ESCAPED ou CAUGHT, le temps, les meilleures parties et les pages generees
    private void DessinerFin() {
        // la scene reste visible (figee) derriere l'ecran de fin, a 40 % de sa luminosite
        DessinerScene();
        Remplir(0, 0, LargeurEcran, HauteurEcran, new Color(0, 0, 0, 153));

        bool gagne = _etat == EtatJeu.Gagne;
        TexteCentre(gagne ? "ESCAPED!" : "CAUGHT!", 60, gagne ? Color.Lime : Color.Red, 8);
        TexteCentre(_raison, 140, Color.White, 3);
        TexteCentre("TIME " + _tempsFinal, 190, Or, 4);

        TexteCentre("BEST GAMES", 260, BleuClair, 3);
        if (_meilleures.Count == 0) {
            TexteCentre("NO ESCAPE YET", 300, GrisClair, 3);
        }
        else {
            for (int i = 0; i < Math.Min(5, _meilleures.Count); i++)
                LigneScore(i, _meilleures[i], 300 + i * 30, Or);
        }

        // les pages HTML generees pour ce joueur et pour le tableau
        TexteCentre("PAGES: HTML/" + _nomJoueur.ToUpper() + ".HTML AND HIGHSCORES.HTML", 480, Gris, 2);
        TexteCentre("ENTER: PLAY AGAIN     ESC: MENU", 560, Color.White, 3);
    }
}