using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Microsoft.Xna.Framework.Input;

namespace UniScape;

// le joueur (l'etudiant)
public class Player : GameObject {

    // cree le joueur ; largeurCase = largeur d'un cadre de la feuille de sprites
    public Player(Texture2D feuille, Vector2 position, int largeurCase, int hauteur, float vitesse, float acc, float dec)
        : base(feuille, position, largeurCase, hauteur, new Rectangle(0, 0, largeurCase, hauteur), vitesse, acc, dec) {
    }

    // lit le clavier (fleches ou Z Q S D), bouge le joueur avec les collisions
    // dt : temps ecoule (secondes) ; obstacles : zones solides ; facteur : 1 normal, 1.5 avec le cafe
    public void MettreAJour(float dt, List<Rectangle> obstacles, float facteur) {
        KeyboardState clavier = Keyboard.GetState();

        // on calcule la direction voulue : chaque axe vaut -1, 0 ou 1
        float x = 0f;
        float y = 0f;
        if (clavier.IsKeyDown(Keys.Left) || clavier.IsKeyDown(Keys.Q)) x -= 1f;
        if (clavier.IsKeyDown(Keys.Right) || clavier.IsKeyDown(Keys.D)) x += 1f;
        if (clavier.IsKeyDown(Keys.Up) || clavier.IsKeyDown(Keys.Z)) y -= 1f;
        if (clavier.IsKeyDown(Keys.Down) || clavier.IsKeyDown(Keys.S)) y += 1f;

        _direction = new Vector2(x, y);
        // pour que la diagonale ne soit pas plus rapide
        if (_direction != Vector2.Zero)
            _direction.Normalize();

        // on choisit le cadre selon la direction (on garde le dernier cadre si on ne bouge pas)
        if (Math.Abs(x) > Math.Abs(y))
            ChoisirCadre(x < 0 ? 1 : 2);
        else if (y != 0)
            ChoisirCadre(y > 0 ? 0 : 3);

        Deplacer(dt, obstacles, facteur);
    }

    // choisit le cadre de depart selon la direction du fichier etage (down, left, right, up)
    public void DefinirDirection(string direction) {
        switch (direction) {
            case "left": ChoisirCadre(1); break;
            case "right": ChoisirCadre(2); break;
            case "up": ChoisirCadre(3); break;
            default: ChoisirCadre(0); break;
        }
    }

    // affiche le cadre de la feuille de sprites (0 a 3)
    private void ChoisirCadre(int numero) {
        _Cadre = new Rectangle(numero * _Cadre.Width, 0, _Cadre.Width, _Cadre.Height);
    }
}