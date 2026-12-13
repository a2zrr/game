using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace UniScape.Map
{
    // Draws the decor of one floor. Each image's size comes from the PNG itself.
    public class MapRenderer
    {
        private readonly TextureCache _textures;
        private readonly FloorMap _floor;
        private readonly List<Placement> _ground = new List<Placement>();
        private readonly List<Placement> _walls = new List<Placement>();
        private readonly List<Placement> _furniture;

        public MapRenderer(TextureCache textures, FloorMap floor)
        {
            _textures = textures;
            _floor = floor;

            foreach (Area area in floor.Ground)
            {
                _ground.AddRange(Expand(area));
            }
            foreach (Area area in floor.Walls)
            {
                _walls.AddRange(Expand(area));
            }

            // Nothing moves on the map so sorting the furniture once is enough
            _furniture = MapLayout.SortByBottom(floor.Furniture, asset => _textures.Get(asset).Height);
        }

        // Drawing order is ground, effects, walls, stuff on the walls, then the furniture
        // sorted by its bottom edge. Inside each layer we keep the floor.xml order.
        public void Draw(SpriteBatch spriteBatch)
        {
            DrawAll(spriteBatch, _ground);
            DrawAll(spriteBatch, _floor.Effects);
            DrawAll(spriteBatch, _walls);
            DrawAll(spriteBatch, _floor.WallObjects);
            DrawAll(spriteBatch, _furniture);
        }

        private void DrawAll(SpriteBatch spriteBatch, List<Placement> placements)
        {
            foreach (Placement p in placements)
            {
                spriteBatch.Draw(_textures.Get(p.Asset), new Vector2(p.X, p.Y), Color.White);
            }
        }

        private List<Placement> Expand(Area area)
        {
            Texture2D texture = _textures.Get(area.Asset);
            return MapLayout.Expand(area, texture.Width, texture.Height);
        }
    }
}
