using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace UniScape;

// le type d'une creature
public enum TypeCreature {
    Gardien,
    Camera
}

// une creature qui bouge toute seule (garde ou camera) , avec un cone de vue (la lampe ou la camera)
// le joueur est vu s il est dans le cone , a moins de portee , et s'il n'y a pas de mur entre les deux
public class Creature : GameObject {
    private readonly TypeCreature _type;
    private readonly Texture2D _coneTexture;
    private readonly Vector2 _decalageOeil;   // position des yeux par rapport au coin haut gauche

    private float _portee;          // distance maximale de vue (pixels)
    private float _angleVue;        // angle total du cone (degres)
    private float _tempsSuspicion;  // temps dans le cone avant d'etre attrape (millisecondes)
    private float _distanceContact; // distance qui attrape tout de suite (pixels)

    private float _tempsVu;         // temps passe dans le cone sans interruption (millisecondes)
    private bool _enAlerte;         // vrai quand le joueur est vu : on affiche "!"
    private Vector2 _oeil;          // point d'ou part le cone (position des yeux)
    private Vector2 _regard;        // direction ou il regarde (vecteur unitaire)

    private Vector2 _pointA;        // patrouille du garde : point de depart
    private Vector2 _pointB;        // patrouille du garde : point d'arrivee
    private bool _versB = true;     // vrai si le garde va vers le point B

    private float _angleCentre;     // camera : angle au centre du balayage (radians)
    private float _amplitude;       // camera : demi-angle du balayage (radians)
    private float _temps;           // temps total, pour le balayage de la camera

    // type de la creature (garde ou camera)
    public TypeCreature _Type => _type;

    // vrai quand le joueur vient d'etre attrape (on affiche le "!")
    public bool _EnAlerte => _enAlerte;

    // cree une creature
    public Creature(TypeCreature type, Texture2D corps, Vector2 position, int largeur, int hauteur, Rectangle cadre,
                    float vitesse, Texture2D cone, Vector2 decalageOeil)
        : base(corps, position, largeur, hauteur, cadre, vitesse, 0.2f, 0.2f) {
        _type = type;
        _coneTexture = cone;
        _decalageOeil = decalageOeil;
        _oeil = position + decalageOeil;
        _regard = new Vector2(1, 0);
    }

    // regle la vue : portee (pixels), angle total (degres), temps avant d'etre attrape (ms), contact (pixels)
    public void DefinirVision(int portee, double angleDegres, int tempsSuspicionMs, int distanceContact) {
        _portee = portee;
        _angleVue = (float)angleDegres;
        _tempsSuspicion = tempsSuspicionMs;
        _distanceContact = distanceContact;
    }

    // le garde marche entre sa position et le point d'arrivee (en allers-retours)
    public void DefinirPatrouille(Vector2 arrivee) {
        _pointA = _position;
        _pointB = arrivee;
        // le garde regarde dans le sens de sa marche des le depart
        Vector2 ecart = _pointB - _pointA;
        if (ecart != Vector2.Zero) {
            _direction = Vector2.Normalize(ecart);
            _regard = _direction;
            ChoisirCadreDirection();
        }
    }

    // la camera balaie un angle autour de son angle central (en radians)
    public void DefinirBalayage(float angleCentre, float amplitude) {
        _angleCentre = angleCentre;
        _amplitude = amplitude;
    }

    // fait bouger la creature, puis regarde si le joueur est vu
    // renvoie vrai si le joueur est attrape 
    // dt : temps ecoule ; obstacles : zones solides
    // murs : zones qui bloquent la vue ; centreJoueur : centre du joueur
    public bool MettreAJour(float dt, List<Rectangle> obstacles, List<Rectangle> murs, Vector2 centreJoueur) {
        _temps += dt;

        if (_type == TypeCreature.Gardien) {
            // le garde va vers le point de patrouille actuel
            Vector2 cible = _versB ? _pointB : _pointA;
            Vector2 ecart = cible - _position;
            if (ecart.Length() < 3f) {
                _versB = !_versB;
                cible = _versB ? _pointB : _pointA;
                ecart = cible - _position;
            }
            if (ecart != Vector2.Zero)
                _direction = Vector2.Normalize(ecart);
            _regard = _direction;
            ChoisirCadreDirection();
            Deplacer(dt, obstacles, 1f);
        }
        else {
            // la camera oscille lentement autour de son angle central
            float angle = _angleCentre + MathF.Sin(_temps * 0.9f) * _amplitude;
            _regard = new Vector2(MathF.Cos(angle), MathF.Sin(angle));
        }

        _oeil = _position + _decalageOeil;

        // detection : le temps dans le cone augmente , et repart de zero des qu'on sort du cone
        bool vu = Voit(centreJoueur, murs);
        if (vu)
            _tempsVu += dt * 1000f;
        else
            _tempsVu = 0f;
        // le "!" apparait quand le joueur est attrape (temps de suspicion ecoule ou contact d'un garde)
        bool contact = _type == TypeCreature.Gardien && Vector2.Distance(Centre, centreJoueur) < _distanceContact;
        bool attrape = contact || _tempsVu >= _tempsSuspicion;
        _enAlerte = attrape;
        return attrape;
    }

    // vrai si le point est dans le cone de vue et qu'aucun mur ne bloque la vue
    private bool Voit(Vector2 cible, List<Rectangle> murs) {
        Vector2 vers = cible - _oeil;
        float distance = vers.Length();
        if (distance > _portee)
            return false;
        if (distance < 0.5f)
            return true;

        // angle entre la direction du regard et la cible
        float cosinus = Math.Clamp(Vector2.Dot(_regard, vers / distance), -1f, 1f);
        float angle = MathHelper.ToDegrees(MathF.Acos(cosinus));
        if (angle > _angleVue / 2f)
            return false;

        return !MurEntre(_oeil, cible, murs);
    }

    // verifie tous les 8 pixels s'il y a un mur entre a et b
    // le mur ou se trouve le depart (la camera accrochee au mur) ne bloque pas la vue
    private static bool MurEntre(Vector2 a, Vector2 b, List<Rectangle> murs) {
        Point depart = new Point((int)a.X, (int)a.Y);
        int pas = (int)(Vector2.Distance(a, b) / 8f) + 1;
        for (int i = 1; i < pas; i++) {
            Vector2 point = Vector2.Lerp(a, b, i / (float)pas);
            Point p = new Point((int)point.X, (int)point.Y);
            foreach (Rectangle mur in murs) {
                if (mur.Contains(depart))
                    continue;   // on ignore le mur qui contient le depart
                if (mur.Contains(p))
                    return true;
            }
        }
        return false;
    }

    // choisit le cadre du garde selon la direction : 0 bas, 1 gauche, 2 droite, 3 haut
    private void ChoisirCadreDirection() {
        int numero;
        if (Math.Abs(_direction.X) > Math.Abs(_direction.Y))
            numero = _direction.X < 0 ? 1 : 2;
        else
            numero = _direction.Y > 0 ? 0 : 3;
        _Cadre = new Rectangle(numero * _Cadre.Width, 0, _Cadre.Width, _Cadre.Height);
    }

    // dessine le cone de vue 
    public void DessinerCone(SpriteBatch spriteBatch) {
        // le cone pointe vers la droite dans l'image : on le tourne vers le regard
        // l'origine est le bout gauche , au milieu de la hauteur
        float echelle = _portee / _coneTexture.Width;
        float angle = MathF.Atan2(_regard.Y, _regard.X);
        Vector2 origine = new Vector2(0, _coneTexture.Height / 2f);
        spriteBatch.Draw(_coneTexture, _oeil, null, Color.White, angle, origine, echelle, SpriteEffects.None, 0f);
    }
}