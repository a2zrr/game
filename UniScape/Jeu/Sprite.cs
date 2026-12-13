using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace UniScape;

// un objet graphique affiche a l'ecran 
// point de depart : la classe Sprite fournie dans le pdf
public class Sprite {
    private Texture2D _texture;
    protected Vector2 _position;   // position du coin haut gauche du sprite (en pixels)
    private int _size = 100;
    private static readonly int _sizeMin = 10;
    private Color _color = Color.White;

    private int _hauteur;          // hauteur a l'ecran 
    private Rectangle _cadre;      // zone de la texture a afficher 

    // la texture du sprite
    public Texture2D _Texture { get => _texture; init => _texture = value; }

    // largeur du sprite a l'ecran
    public int _Size { get => _size; set => _size = value >= _sizeMin ? value : _sizeMin; }

    // hauteur du sprite
    public int _Hauteur { get => _hauteur; set => _hauteur = value >= _sizeMin ? value : _sizeMin; }

    // zone de la texture a afficher
    public Rectangle _Cadre { get => _cadre; set => _cadre = value; }

    // position du coin haut gauche
    public Vector2 _Position { get => _position; set => _position = value; }

    // rectangle a l'ecran
    public Rectangle _Rect { get => new Rectangle((int)_position.X, (int)_position.Y, _size, _hauteur); }

    // sprite carre : toute la texture est affichee
    public Sprite(Texture2D texture, Vector2 position, int size) {
        _Texture = texture;
        _position = position;
        _Size = size;
        _Hauteur = size;
        _Cadre = new Rectangle(0, 0, texture.Width, texture.Height);
    }

    // sprite rectangulaire qui n'affiche qu'une partie de la texture
    public Sprite(Texture2D texture, Vector2 position, int largeur, int hauteur, Rectangle cadre)
        : this(texture, position, largeur) {
        _Hauteur = hauteur;
        _Cadre = cadre;
    }

    // affiche le sprite dans le spriteBatch
    public void Draw(SpriteBatch spriteBatch) {
        // on dessine la zone _Cadre a la taille _Size x _Hauteur, depuis le coin haut gauche
        Vector2 echelle = new Vector2(_size / (float)_cadre.Width, _hauteur / (float)_cadre.Height);
        spriteBatch.Draw(_texture, _position, _cadre, _color, 0f, Vector2.Zero, echelle, SpriteEffects.None, 0f);
    }
}