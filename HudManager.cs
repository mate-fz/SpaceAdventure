using System.Numerics;
using Silk.NET.OpenGL;

namespace SpaceAdventure
{
    public class HudManager : IDisposable
    {
        private GL gl;
        private Shader uiShader;
        private uint vao, vbo;

        public HudManager(GL gl)
        {
            this.gl = gl;
            uiShader = new Shader(gl, "Shaders/ui.vert", "Shaders/ui.frag");

            float[] vertices = {
                // X,   Y,    U, V
                0.0f, 0.0f, 0f, 0f, // bottom left
                1.0f, 0.0f, 1f, 0f, // bottom right
                1.0f, 1.0f, 1f, 1f, // top right
                
                1.0f, 1.0f, 1f, 1f, // top right
                0.0f, 1.0f, 0f, 1f, // top left
                0.0f, 0.0f, 0f, 0f  // bottom left
            };

            vao = gl.GenVertexArray();
            vbo = gl.GenBuffer();
            gl.BindVertexArray(vao);
            gl.BindBuffer(BufferTargetARB.ArrayBuffer, vbo);
            unsafe {
                fixed (float* v = vertices)
                    gl.BufferData(BufferTargetARB.ArrayBuffer, (nuint)(vertices.Length * sizeof(float)), v, BufferUsageARB.StaticDraw);

                gl.EnableVertexAttribArray(0);
                gl.VertexAttribPointer(0, 2, VertexAttribPointerType.Float, false, 4 * sizeof(float), (void*)0);
                
                gl.EnableVertexAttribArray(1);
                gl.VertexAttribPointer(1, 2, VertexAttribPointerType.Float, false, 4 * sizeof(float), (void*)(2 * sizeof(float)));
            }
        }

        private unsafe void DrawCenteredTexture(uint textureId, float width, float height, int screenWidth, int screenHeight)
        {
            gl.Disable(EnableCap.DepthTest);
            gl.Enable(EnableCap.Blend);
            gl.BlendFunc(BlendingFactor.SrcAlpha, BlendingFactor.OneMinusSrcAlpha);

            uiShader.Use();
            Matrix4x4 projection = Matrix4x4.CreateOrthographicOffCenter(0, screenWidth, 0, screenHeight, -1, 1);
            gl.UniformMatrix4(uiShader.GetUniformLocation("projection"), 1, false, (float*)&projection);

            // center of screen
            float posX = (screenWidth - width) / 2f;
            float posY = (screenHeight - height) / 2f;

            Matrix4x4 model = Matrix4x4.CreateScale(width, height, 1f) * Matrix4x4.CreateTranslation(posX, posY, 0f);
            gl.UniformMatrix4(uiShader.GetUniformLocation("model"), 1, false, (float*)&model);

            gl.Uniform4(uiShader.GetUniformLocation("uColor"), new Vector4(1, 1, 1, 0));
            gl.ActiveTexture(TextureUnit.Texture0);
            gl.BindTexture(TextureTarget.Texture2D, textureId);

            gl.BindVertexArray(vao);
            gl.DrawArrays(PrimitiveType.Triangles, 0, 6);

            gl.Disable(EnableCap.Blend);
            gl.Enable(EnableCap.DepthTest);
        }


        public unsafe void DrawHeatBar(float heat, bool isOverheated, int screenWidth, int screenHeight)
        {
            // always on top
            gl.Disable(EnableCap.DepthTest);
            uiShader.Use();

            Matrix4x4 projection = Matrix4x4.CreateOrthographicOffCenter(0, screenWidth, 0, screenHeight, -1, 1);
            gl.UniformMatrix4(uiShader.GetUniformLocation("projection"), 1, false, (float*)&projection);

            // settings
            float maxWidth = 250f;
            float barHeight = 30f;
            float marginX = 30f;
            float marginY = 70f;

            Vector4 barColor = isOverheated ? new Vector4(1f, 0f, 0f, 1) : new Vector4(1f, 1f - heat, 0f, 1f);
    
            float currentWidth = maxWidth * heat;

            DrawRect(new Vector2(marginX, marginY), new Vector2(currentWidth, barHeight), barColor);

            gl.Enable(EnableCap.DepthTest);
        }

        public unsafe void DrawFuelBar(float fuelPercentage, int screenWidth, int screenHeight)
        {
            gl.Disable(EnableCap.DepthTest);
            uiShader.Use();

            Matrix4x4 projection = Matrix4x4.CreateOrthographicOffCenter(0, screenWidth, 0, screenHeight, -1, 1);
            gl.UniformMatrix4(uiShader.GetUniformLocation("projection"), 1, false, (float*)&projection);

            float maxWidth = 250f;
            float barHeight = 30f;
            float marginX = 30f;
            float marginY = 30f;

            Vector4 fuelColor = new Vector4(1f, 0.2f, 0.2f, 1f);

            float currentWidth = maxWidth * fuelPercentage;

            DrawRect(new Vector2(marginX, marginY), new Vector2(currentWidth, barHeight), fuelColor);

            gl.Enable(EnableCap.DepthTest);
        }

        private unsafe void DrawRect(Vector2 pos, Vector2 size, Vector4 color)
        {
            Matrix4x4 model = Matrix4x4.CreateScale(size.X, size.Y, 1f) * Matrix4x4.CreateTranslation(pos.X, pos.Y, 0f);
            gl.UniformMatrix4(uiShader.GetUniformLocation("model"), 1, false, (float*)&model);
            gl.Uniform4(uiShader.GetUniformLocation("uColor"), color);
            
            gl.BindVertexArray(vao);
            gl.DrawArrays(PrimitiveType.Triangles, 0, 6);
        }

        public unsafe void DrawGameOver(uint loseTextureId, int screenWidth, int screenHeight)
        {
            DrawCenteredTexture(loseTextureId, 1920f, 1080f, screenWidth, screenHeight);
        }

        public unsafe void DrawWin(uint winTextureId, int screenWidth, int screenHeight)
        {
            DrawCenteredTexture(winTextureId, 1920f, 1080f, screenWidth, screenHeight);
        }

        public void DrawNumber(int value, float digitWidth, float digitHeight, float x, float y, uint[] textures, int screenWidth, int screenHeight)
        {
            string scoreStr = value.ToString();

            float currentX = x;

            foreach (char c in scoreStr)
            {
                int digit = c - '0';

                DrawDigit(textures[digit], currentX, y, digitWidth, digitHeight, screenWidth, screenHeight);

                currentX += digitWidth + 2f;
            }
        }

        private unsafe void DrawDigit(uint texID, float x, float y, float w, float h, int screenWidth, int screenHeight)
        {
            gl.Disable(EnableCap.DepthTest);
            gl.Enable(EnableCap.Blend);
            gl.BlendFunc(BlendingFactor.SrcAlpha, BlendingFactor.OneMinusSrcAlpha);
            
            uiShader.Use();
            Matrix4x4 projection = Matrix4x4.CreateOrthographicOffCenter(0, screenWidth, 0, screenHeight, -1, 1);
            gl.UniformMatrix4(uiShader.GetUniformLocation("projection"), 1, false, (float*)&projection);

            Matrix4x4 model = Matrix4x4.CreateScale(w, h, 1f) * Matrix4x4.CreateTranslation(x, y, 0f);
            gl.UniformMatrix4(uiShader.GetUniformLocation("model"), 1, false, (float*)&model);

            gl.Uniform4(uiShader.GetUniformLocation("uColor"), new Vector4(1, 1, 1, 0));
            gl.ActiveTexture(TextureUnit.Texture0);
            gl.BindTexture(TextureTarget.Texture2D, texID);

            gl.BindVertexArray(vao);
            gl.DrawArrays(PrimitiveType.Triangles, 0, 6);
        }

        public void Dispose()
        {
            uiShader.Dispose();
            gl.DeleteVertexArray(vao);
            gl.DeleteBuffer(vbo);
        }
    }
}