using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace UniScape;

// un objet de jeu qui peut se deplacer : il a une vitesse, une acceleration et une deceleration
// la collision utilise une zone (footprint) et non toute l'image
public class GameObject : Sprite {
    private float _vitesseMax;     // vitesse maximale en pixels par seconde
    private float _speedAcc;       // acceleration, entre 0 et 1
    private float _speedDec;       // deceleration, entre 0 et 1
    private Rectangle _zoneCollision; // zone de collision, relative au coin haut gauche
    private Vector2 _vitesse;      // vitesse actuelle en pixels par seconde

    protected Vector2 _direction; // direction

    // acceleration (entre 0 et 1) 
    public float _SpeedAcc { get => _speedAcc; set => _speedAcc = Math.Clamp(value, 0f, 1f); }

    // deceleration (entre 0 et 1)
    public float _SpeedDec { get => _speedDec; set => _speedDec = Math.Clamp(value, 0f, 1f); }

    // vitesse maximale en pixels par seconde
    public float _VitesseMax { get => _vitesseMax; set => _vitesseMax = Math.Max(0f, value); }

    // zone de collision
    public Rectangle _ZoneCollision { get => _zoneCollision; set => _zoneCollision = value; }

    // cree un objet de jeu avec son image, sa taille, son cadre et ses reglages de mouvement
    public GameObject(Texture2D texture, Vector2 position, int largeur, int hauteur, Rectangle cadre,
                      float vitesseMax, float acc, float dec)
        : base(texture, position, largeur, hauteur, cadre) {
        _VitesseMax = vitesseMax;
        _SpeedAcc = acc;
        _SpeedDec = dec;
        _zoneCollision = new Rectangle(0, 0, largeur, hauteur);
    }

    // centre de la zone de collision 
    public Vector2 Centre => new Vector2(_position.X + _zoneCollision.X + _zoneCollision.Width / 2f,
                                         _position.Y + _zoneCollision.Y + _zoneCollision.Height / 2f);

    // zone de collision de l'objet a sa position actuelle
    public Rectangle BoiteCollision => new Rectangle((int)_position.X + _zoneCollision.X,
                                                     (int)_position.Y + _zoneCollision.Y,
                                                     _zoneCollision.Width, _zoneCollision.Height);

    private const int LargeurEcran = 1280;
    private const int HauteurEcran = 720;

    //distance maximale (en pixels) pour glisser vers une porte quand on bute contre un coin
    private const int Glissement = 20;

    // vrai si la boite touche un des obstacles
    private static bool Bloque(Rectangle boite, List<Rectangle> obstacles) {
        foreach (Rectangle obstacle in obstacles) {
            if (boite.Intersects(obstacle))
                return true;
        }
        return false;
    }

    //vrai si la boite de collision reste entierement dans l'ecran 
    private static bool DansEcran(Rectangle boite) {
        return boite.X >= 0 && boite.Y >= 0 && boite.Right <= LargeurEcran && boite.Bottom <= HauteurEcran;
    }

    // vrai si la zone de collision, placee en (x, y), ne touche aucun obstacle et reste dans l'ecran
    private bool Libre(float x, float y, List<Rectangle> obstacles) {
        Rectangle boite = new Rectangle((int)x + _zoneCollision.X, (int)y + _zoneCollision.Y,
                                        _zoneCollision.Width, _zoneCollision.Height);
        if (!DansEcran(boite))
            return false;
        return !Bloque(boite, obstacles);
    }

    // calcule la vitesse 
    protected void Deplacer(float dt, List<Rectangle> obstacles, float facteur) {
        Vector2 cible = _direction * _vitesseMax * facteur;
        // acceleration si on veut bouger, deceleration sinon
        float taux = _direction == Vector2.Zero ? _speedDec : _speedAcc;
        _vitesse = Vector2.Lerp(_vitesse, cible, taux);

        // distance maximale parcourue pendant cette image
        float pas = _vitesseMax * facteur * dt;

        // axe X
        float nouveauX = _position.X + _vitesse.X * dt;
        if (Libre(nouveauX, _position.Y, obstacles)) {
            _position.X = nouveauX;
        }
        else {
            _vitesse.X = 0;
            // on avance seulement en X et on est bloque : on glisse en Y vers une ouverture proche
            if (_direction.Y == 0 && _direction.X != 0)
                Glisser(pas, obstacles, Math.Sign(_direction.X), 0);
        }

        // axe Y
        float nouveauY = _position.Y + _vitesse.Y * dt;
        if (Libre(_position.X, nouveauY, obstacles)) {
            _position.Y = nouveauY;
        }
        else {
            _vitesse.Y = 0;
            // on avance seulement en Y et on est bloque : on glisse en X vers une ouverture proche (une porte)
            if (_direction.X == 0 && _direction.Y != 0)
                Glisser(pas, obstacles, 0, Math.Sign(_direction.Y));
        }
    }

    //  aide pour passer les portes 
    private void Glisser(float pas, List<Rectangle> obstacles, int sensX, int sensY) {
        for (int d = 1; d <= Glissement; d++) {
            for (int cote = -1; cote <= 1; cote += 2) {
                // decalage de d pixels sur l'autre axe, d'un cote puis de l'autre
                float dx = sensX == 0 ? cote * d : 0;
                float dy = sensY == 0 ? cote * d : 0;
                // la place decalee est libre, et depuis elle on peut avancer d'un pixel
                if (Libre(_position.X + dx, _position.Y + dy, obstacles)
                    && Libre(_position.X + dx + sensX, _position.Y + dy + sensY, obstacles)) {
                    float bouge = Math.Min(pas, d);
                    float x = _position.X + (dx == 0 ? 0 : cote * bouge);
                    float y = _position.Y + (dy == 0 ? 0 : cote * bouge);
                    if (Libre(x, y, obstacles)) {
                        _position.X = x;
                        _position.Y = y;
                    }
                    return;
                }
            }
        }
    }
}