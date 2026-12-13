using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace UniScape;

// police pixel 5 x 7 dessinee avec le petit carre blanc (pas de fichier de police)
// chaque lettre fait 5 cases de large et 7 de haut, 1 case vide entre deux lettres
public class PolicePixel {
    private const int Largeur = 5;   // cases par lettre
    private const int Hauteur = 7;   // cases par lettre
    private const int Espace = 1;    // case vide entre deux lettres

    private readonly Texture2D _pixel;
    private static readonly Dictionary<char, string[]> _lettres = Construire();

    // cree la police
    public PolicePixel(Texture2D pixel) {
        _pixel = pixel;
    }

    // largeur en pixels d'un texte 
    public int LargeurTexte(string texte, int echelle) {
        if (texte.Length == 0)
            return 0;
        return (texte.Length * (Largeur + Espace) - Espace) * echelle;
    }

    // ecrit un texte avec son coin haut gauche en (x, y)
    public void Ecrire(SpriteBatch sb, string texte, int x, int y, Color couleur, int echelle) {
        // l'ombre noire est decalee d'une case vers le bas et la droite
        Dessiner(sb, texte.ToUpper(), x + echelle, y + echelle, new Color(0, 0, 0, 230), echelle);
        Dessiner(sb, texte.ToUpper(), x, y, couleur, echelle);
    }

    // ecrit un texte centre horizontalement sur x = 640 , son haut a la hauteur y
    public void EcrireCentre(SpriteBatch sb, string texte, int y, Color couleur, int echelle) {
        int x = 640 - LargeurTexte(texte, echelle) / 2;
        Ecrire(sb, texte, x, y, couleur, echelle);
    }

    // dessine chaque lettre case par case ; deux cases pleines voisines sur une ligne ne font qu'un rectangle
    private void Dessiner(SpriteBatch sb, string texte, int x, int y, Color couleur, int echelle) {
        for (int i = 0; i < texte.Length; i++) {
            if (!_lettres.TryGetValue(texte[i], out string[] lignes))
                continue;   // caractere inconnu : on saute la place
            int x0 = x + i * (Largeur + Espace) * echelle;
            for (int l = 0; l < Hauteur; l++) {
                int c = 0;
                while (c < Largeur) {
                    if (lignes[l][c] != '#') {
                        c++;
                        continue;
                    }
                    int debut = c;
                    while (c < Largeur && lignes[l][c] == '#')
                        c++;
                    sb.Draw(_pixel, new Rectangle(x0 + debut * echelle, y + l * echelle, (c - debut) * echelle, echelle), couleur);
                }
            }
        }
    }

    // table des lettres : '#' = case pleine, '.' = case vide 
    // Looks like an AI solution , yes it is
    private static Dictionary<char, string[]> Construire() {
        return new Dictionary<char, string[]> {
            ['A'] = new[] { ".###.", "#...#", "#...#", "#####", "#...#", "#...#", "#...#" },
            ['B'] = new[] { "####.", "#...#", "#...#", "####.", "#...#", "#...#", "####." },
            ['C'] = new[] { ".###.", "#...#", "#....", "#....", "#....", "#...#", ".###." },
            ['D'] = new[] { "####.", "#...#", "#...#", "#...#", "#...#", "#...#", "####." },
            ['E'] = new[] { "#####", "#....", "#....", "####.", "#....", "#....", "#####" },
            ['F'] = new[] { "#####", "#....", "#....", "####.", "#....", "#....", "#...." },
            ['G'] = new[] { ".###.", "#...#", "#....", "#.###", "#...#", "#...#", ".####" },
            ['H'] = new[] { "#...#", "#...#", "#...#", "#####", "#...#", "#...#", "#...#" },
            ['I'] = new[] { ".###.", "..#..", "..#..", "..#..", "..#..", "..#..", ".###." },
            ['J'] = new[] { "..###", "...#.", "...#.", "...#.", "...#.", "#..#.", ".##.." },
            ['K'] = new[] { "#...#", "#..#.", "#.#..", "##...", "#.#..", "#..#.", "#...#" },
            ['L'] = new[] { "#....", "#....", "#....", "#....", "#....", "#....", "#####" },
            ['M'] = new[] { "#...#", "##.##", "#.#.#", "#.#.#", "#...#", "#...#", "#...#" },
            ['N'] = new[] { "#...#", "##..#", "#.#.#", "#..##", "#...#", "#...#", "#...#" },
            ['O'] = new[] { ".###.", "#...#", "#...#", "#...#", "#...#", "#...#", ".###." },
            ['P'] = new[] { "####.", "#...#", "#...#", "####.", "#....", "#....", "#...." },
            ['Q'] = new[] { ".###.", "#...#", "#...#", "#...#", "#.#.#", "#..#.", ".##.#" },
            ['R'] = new[] { "####.", "#...#", "#...#", "####.", "#.#..", "#..#.", "#...#" },
            ['S'] = new[] { ".####", "#....", "#....", ".###.", "....#", "....#", "####." },
            ['T'] = new[] { "#####", "..#..", "..#..", "..#..", "..#..", "..#..", "..#.." },
            ['U'] = new[] { "#...#", "#...#", "#...#", "#...#", "#...#", "#...#", ".###." },
            ['V'] = new[] { "#...#", "#...#", "#...#", "#...#", "#...#", ".#.#.", "..#.." },
            ['W'] = new[] { "#...#", "#...#", "#...#", "#.#.#", "#.#.#", "##.##", "#...#" },
            ['X'] = new[] { "#...#", "#...#", ".#.#.", "..#..", ".#.#.", "#...#", "#...#" },
            ['Y'] = new[] { "#...#", "#...#", ".#.#.", "..#..", "..#..", "..#..", "..#.." },
            ['Z'] = new[] { "#####", "....#", "...#.", "..#..", ".#...", "#....", "#####" },
            ['0'] = new[] { ".###.", "#...#", "#..##", "#.#.#", "##..#", "#...#", ".###." },
            ['1'] = new[] { "..#..", ".##..", "..#..", "..#..", "..#..", "..#..", ".###." },
            ['2'] = new[] { ".###.", "#...#", "....#", "...#.", "..#..", ".#...", "#####" },
            ['3'] = new[] { "#####", "...#.", "..#..", "...#.", "....#", "#...#", ".###." },
            ['4'] = new[] { "...#.", "..##.", ".#.#.", "#..#.", "#####", "...#.", "...#." },
            ['5'] = new[] { "#####", "#....", "####.", "....#", "....#", "#...#", ".###." },
            ['6'] = new[] { "..##.", ".#...", "#....", "####.", "#...#", "#...#", ".###." },
            ['7'] = new[] { "#####", "....#", "...#.", "..#..", ".#...", ".#...", ".#..." },
            ['8'] = new[] { ".###.", "#...#", "#...#", ".###.", "#...#", "#...#", ".###." },
            ['9'] = new[] { ".###.", "#...#", "#...#", ".####", "....#", "...#.", ".##.." },
            ['.'] = new[] { ".....", ".....", ".....", ".....", ".....", ".##..", ".##.." },
            [','] = new[] { ".....", ".....", ".....", ".....", ".##..", "..#..", ".#..." },
            [':'] = new[] { ".....", ".##..", ".##..", ".....", ".##..", ".##..", "....." },
            ['!'] = new[] { "..#..", "..#..", "..#..", "..#..", "..#..", ".....", "..#.." },
            ['?'] = new[] { ".###.", "#...#", "...#.", "..#..", "..#..", ".....", "..#.." },
            ['-'] = new[] { ".....", ".....", ".....", "#####", ".....", ".....", "....." },
            ['_'] = new[] { ".....", ".....", ".....", ".....", ".....", ".....", "#####" },
            ['\''] = new[] { "..#..", "..#..", ".....", ".....", ".....", ".....", "....." },
            ['/'] = new[] { "....#", "....#", "...#.", "..#..", ".#...", "#....", "#...." },
            ['('] = new[] { "...#.", "..#..", ".#...", ".#...", ".#...", "..#..", "...#." },
            [')'] = new[] { ".#...", "..#..", "...#.", "...#.", "...#.", "..#..", ".#..." },
            [' '] = new[] { ".....", ".....", ".....", ".....", ".....", ".....", "....." },
        };
    }
}