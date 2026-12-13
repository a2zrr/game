using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace UniScape;

// le type d'un objet a ramasser
public enum TypeItem {
    Cle,
    Cafe
}

// un objet que le joueur ramasse en passant dessus
public class Item : Sprite {
    private readonly TypeItem _type;

    // vrai une fois que le joueur l'a ramasse
    public bool _Pris { get; set; }

    // type de l'objet
    public TypeItem _Type => _type;

    // cree un objet a ramasser
    public Item(TypeItem type, Texture2D texture, Vector2 position, int largeur, int hauteur)
        : base(texture, position, largeur, hauteur, new Rectangle(0, 0, texture.Width, texture.Height)) {
        _type = type;
    }
}