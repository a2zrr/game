using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace UniScape
{
    // Draws a view cone cut by the walls. SpriteBatch can only draw rectangles, so here we
    // build the cone out of triangles, one between each pair of rays, and paint the cone
    // image on them. The image keeps its look, it just stops where the walls are.
    public class ConeRenderer
    {
        private readonly GraphicsDevice _device;
        private readonly BasicEffect _effect;
        private readonly VertexPositionTexture[] _vertices = new VertexPositionTexture[VisionCone.Rays * 3];

        public ConeRenderer(GraphicsDevice device)
        {
            _device = device;
            _effect = new BasicEffect(device)
            {
                TextureEnabled = true,
                // Screen pixels with Y going down, same as SpriteBatch
                Projection = Matrix.CreateOrthographicOffCenter(0, Constants.ScreenWidth, Constants.ScreenHeight, 0, 0, 1),
            };
        }

        // Has to be called outside SpriteBatch.Begin / End.
        // alert goes from 0 to 1 and turns the light from its own colour to red.
        public void Draw(Texture2D cone, Vector2 tip, float angle, IReadOnlyList<Rectangle> walls, float alert = 0)
        {
            Vector2[] outline = VisionCone.Outline(tip, angle, cone.Width, walls);

            // The image points right with its tip in the middle of the left edge.
            // forward and side are the image's X and Y axes once it's turned by angle.
            var forward = new Vector2(MathF.Cos(angle), MathF.Sin(angle));
            var side = new Vector2(-forward.Y, forward.X);

            for (int i = 0; i < VisionCone.Rays; i++)
            {
                _vertices[i * 3] = Vertex(tip, tip, forward, side, cone);
                _vertices[i * 3 + 1] = Vertex(outline[i], tip, forward, side, cone);
                _vertices[i * 3 + 2] = Vertex(outline[i + 1], tip, forward, side, cone);
            }

            // Same settings as our SpriteBatch: premultiplied alpha, smooth sampling
            _device.BlendState = BlendState.AlphaBlend;
            _device.DepthStencilState = DepthStencilState.None;
            _device.RasterizerState = RasterizerState.CullNone;
            _device.SamplerStates[0] = SamplerState.LinearClamp;

            _effect.Texture = cone;

            // The texture colour is multiplied by this one. Cutting green and blue makes it red.
            float fade = 1 - 0.75f * MathHelper.Clamp(alert, 0, 1);
            _effect.DiffuseColor = new Vector3(1, fade, fade);
            foreach (EffectPass pass in _effect.CurrentTechnique.Passes)
            {
                pass.Apply();
                _device.DrawUserPrimitives(PrimitiveType.TriangleList, _vertices, 0, VisionCone.Rays);
            }
        }

        // Texture coordinates of a point: how far it is along the cone and to the side,
        // divided by the image size. Outside the image the clamp gives the transparent border.
        private static VertexPositionTexture Vertex(Vector2 point, Vector2 tip, Vector2 forward, Vector2 side, Texture2D cone)
        {
            Vector2 local = point - tip;
            float u = Vector2.Dot(local, forward) / cone.Width;
            float v = (Vector2.Dot(local, side) + cone.Height / 2f) / cone.Height;
            return new VertexPositionTexture(new Vector3(point, 0), new Vector2(u, v));
        }
    }
}
