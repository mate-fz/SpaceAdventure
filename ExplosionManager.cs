using Silk.NET.OpenGL;
using System.Numerics;
using System.Collections.Generic;

namespace SpaceAdventure
{
    public class ExplosionManager : IDisposable
    {
        private class ExplosionInstance
        {
            public Vector3 Position;
            public float Timer;
            public bool IsActive = true;
        }

        private GL gl;
        private uint texture;
        private Shader? shader;
        private uint vao, vbo;

        private List<ExplosionInstance> activeExplosions = new();

        public ExplosionManager(GL gl, string texturePath)
        {
            this.gl = gl;
            shader = new Shader(gl, "Shaders/explosion.vert", "Shaders/explosion.frag");
            texture = Texture.Load(gl, texturePath);

            float[] vertices = {
                -1f, -1f, 0f,  0f, 0f,
                 1f, -1f, 0f,  1f, 0f,
                 1f,  1f, 0f,  1f, 1f,
                 1f,  1f, 0f,  1f, 1f,
                -1f,  1f, 0f,  0f, 1f,
                -1f, -1f, 0f,  0f, 0f
            };

            vao = gl.GenVertexArray();
            vbo = gl.GenBuffer();
            gl.BindVertexArray(vao);
            gl.BindBuffer(BufferTargetARB.ArrayBuffer, vbo);
            unsafe {
                fixed (float* v = vertices)
                    gl.BufferData(BufferTargetARB.ArrayBuffer, (nuint)(vertices.Length * sizeof(float)), v, BufferUsageARB.StaticDraw);  

                gl.EnableVertexAttribArray(0);
                gl.VertexAttribPointer(0, 3, VertexAttribPointerType.Float, false, 5 * sizeof(float), (void*)0);
                gl.EnableVertexAttribArray(1);
                gl.VertexAttribPointer(1, 2, VertexAttribPointerType.Float, false, 5 * sizeof(float), (void*)(3 * sizeof(float)));          
            }
        }

        public void Trigger(Vector3 pos)
        {
            activeExplosions.Add(new ExplosionInstance { Position = pos, Timer = 0 });
        }
        public unsafe void Draw(float deltaTime, Matrix4x4 view, Matrix4x4 projection)
        {
            if (activeExplosions.Count == 0)
                return;

            shader?.Use();
            gl.ActiveTexture(TextureUnit.Texture0);
            gl.BindTexture(TextureTarget.Texture2D, texture);
            gl.UniformMatrix4(shader!.GetUniformLocation("view"), 1, false, (float*)&view);
            gl.UniformMatrix4(shader.GetUniformLocation("projection"), 1, false, (float*)&projection);

            for (int i = activeExplosions.Count - 1; i >= 0; i--)
            {
                var exp = activeExplosions[i];
                exp.Timer += deltaTime * 30f;
                int currentFrame = (int)exp.Timer;

                if (currentFrame >= 48)
                {
                    activeExplosions.RemoveAt(i);
                    continue;
                }

                int col = currentFrame % 8;
                int row = 5 - (currentFrame / 8);

                gl.Uniform2(shader.GetUniformLocation("uUVScale"), 1f / 8f, 1f / 6f);
                gl.Uniform2(shader.GetUniformLocation("uUVOffset"), col * (1f / 8f), row * (1f / 6f));

                if (Matrix4x4.Invert(view, out Matrix4x4 invView))
                {
                    invView.M41 = exp.Position.X;
                    invView.M42 = exp.Position.Y;
                    invView.M43 = exp.Position.Z;
                    invView.M44 = 1.0f;

                    Matrix4x4 model = Matrix4x4.CreateScale(5f) * invView;
                    gl.UniformMatrix4(shader.GetUniformLocation("model"), 1, false, (float*)&model);

                    gl.BindVertexArray(vao);
                    gl.DrawArrays(PrimitiveType.Triangles, 0, 6);
                }
            }
        }

        public void Dispose()
        {
            gl.DeleteTexture(texture);
            shader?.Dispose();
        }
    }
}