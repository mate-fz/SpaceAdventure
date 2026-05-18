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

            float[] vertices =
            {
                0f, 0f,     1f, 0f,     1f, 1f,
                1f, 1f,     0f, 1f,     0f, 0f
            };

            vao = gl.GenVertexArray();
            vbo = gl.GenBuffer();
            gl.BindVertexArray(vao);
            gl.BindBuffer(BufferTargetARB.ArrayBuffer, vbo);
            unsafe {
                fixed (float* v = vertices)
                    gl.BufferData(BufferTargetARB.ArrayBuffer, (nuint)(vertices.Length * sizeof(float)), v, BufferUsageARB.StaticDraw);
            }
            gl.EnableVertexAttribArray(0);
            unsafe {
                gl.VertexAttribPointer(0, 2, VertexAttribPointerType.Float, false, 2 * sizeof(float), (void*)0);
            }
        }

        public unsafe void DrawHeatBar(float heat, bool isOverheated, int screenWidth, int screenHeight)
        {
            // always on top
            gl.Disable(EnableCap.DepthTest);
            uiShader.Use();

            Matrix4x4 projection = Matrix4x4.CreateOrthographicOffCenter(0, screenWidth, 0, screenHeight, -1, 1);
            gl.UniformMatrix4(uiShader.GetUniformLocation("projection"), 1, false, (float*)&projection);

            // settings
            float maxWidth = 40f;
            float barHeight = 3f;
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

            float maxWidth = 40f;
            float barHeight = 3f;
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

        public unsafe void DrawGameOver(int screenWidth, int screenHeight)
        {
            
        }

        public unsafe void DrawWin(int screenWidth, int screenHeight)
        {
            
        }

        public void Dispose()
        {
            uiShader.Dispose();
            gl.DeleteVertexArray(vao);
            gl.DeleteBuffer(vbo);
        }
    }
}