using System.Collections.Generic;
using Microsoft.Xna.Framework.Graphics;

namespace UniScape
{
    // Loads each PNG once and hands out the same texture after that.
    // Both floors and the game share one cache, so desk.png is only loaded one time.
    public class TextureCache
    {
        private readonly GraphicsDevice _device;
        private readonly Dictionary<string, Texture2D> _textures = new Dictionary<string, Texture2D>();

        public TextureCache(GraphicsDevice device)
        {
            _device = device;
        }

        // asset is the name from assets.xml, the file is the name plus .png
        public Texture2D Get(string asset)
        {
            if (!_textures.TryGetValue(asset, out Texture2D texture))
            {
                texture = TextureLoader.Load(_device, asset + ".png");
                _textures[asset] = texture;
            }
            return texture;
        }
    }
}
