using System;
using Silk.NET.Windowing;
using Silk.NET.Maths;
using System.Numerics;
using Silk.NET.OpenGL;

namespace SpaceAdventure
{
    class Program
    {
        private static IWindow? window;
        private static GL? gl;
        private static Shader? shader;

        private static uint vao;
        private static uint vbo;

        private static readonly float[] vertices = {
            -0.5f, -0.5f, -0.5f,  0.5f, -0.5f, -0.5f,  0.5f,  0.5f, -0.5f,
            0.5f,  0.5f, -0.5f, -0.5f,  0.5f, -0.5f, -0.5f, -0.5f, -0.5f,
            -0.5f, -0.5f,  0.5f,  0.5f, -0.5f,  0.5f,  0.5f,  0.5f,  0.5f,
            0.5f,  0.5f,  0.5f, -0.5f,  0.5f,  0.5f, -0.5f, -0.5f,  0.5f,
            -0.5f,  0.5f,  0.5f, -0.5f,  0.5f, -0.5f, -0.5f, -0.5f, -0.5f,
            -0.5f, -0.5f, -0.5f, -0.5f, -0.5f,  0.5f, -0.5f,  0.5f,  0.5f,
            0.5f,  0.5f,  0.5f,  0.5f,  0.5f, -0.5f,  0.5f, -0.5f, -0.5f,
            0.5f, -0.5f, -0.5f,  0.5f, -0.5f,  0.5f,  0.5f,  0.5f,  0.5f,
            -0.5f, -0.5f, -0.5f,  0.5f, -0.5f, -0.5f,  0.5f, -0.5f,  0.5f,
            0.5f, -0.5f,  0.5f, -0.5f, -0.5f,  0.5f, -0.5f, -0.5f, -0.5f,
            -0.5f,  0.5f, -0.5f,  0.5f,  0.5f, -0.5f,  0.5f,  0.5f,  0.5f,
            0.5f,  0.5f,  0.5f, -0.5f,  0.5f,  0.5f, -0.5f,  0.5f, -0.5f,
        };

        static void Main(string[] args)
        {
            var options = WindowOptions.Default;
            options.Size = new Vector2D<int>(1200, 720);
            options.Title = "Space Adventure";

            window = Window.Create(options);

            window.Load += OnLoad;
            window.Update += OnUpdate;
            window.Render += OnRender;
            window.Closing += OnClose;

            window.Run();
        }

        // initialization
        private static unsafe void OnLoad()
        {
           gl = GL.GetApi(window);

           gl.ClearColor(0.05f, 0.05f, 0.15f, 1f); 

           gl.Enable(EnableCap.DepthTest);

           shader = new Shader(gl, "Shaders/shader.vert", "Shaders/shader.frag");

            vao = gl.GenVertexArray();
            gl.BindVertexArray(vao);

            vbo = gl.GenBuffer();
            gl.BindBuffer(BufferTargetARB.ArrayBuffer, vbo);

            fixed (void* v = vertices)
            {
                gl.BufferData(BufferTargetARB.ArrayBuffer, (nuint)(vertices.Length * sizeof(float)), v, BufferUsageARB.StaticDraw);
            }

            gl.VertexAttribPointer(0, 3, VertexAttribPointerType.Float, false, 3 * sizeof(float), null);
            gl.EnableVertexAttribArray(0);
        }

        // logic
        private static void OnUpdate(double deltaTime)
        {
            
        }

        // draw
        private static unsafe void OnRender(double deltaTime)
        {
            gl?.Clear((uint)ClearBufferMask.ColorBufferBit | (uint)ClearBufferMask.DepthBufferBit);
            shader?.Use();
            gl?.BindVertexArray(vao);

            var model = Matrix4x4.CreateRotationY((float)window!.Time) * Matrix4x4.CreateRotationX((float)window!.Time * 0.5f);
    
            // camera location
            var view = Matrix4x4.CreateTranslation(0.0f, 0.0f, -3.0f);
            
            // projection
            var projection = Matrix4x4.CreatePerspectiveFieldOfView(MathF.PI / 4f, 1200f / 720f, 0.1f, 100f);

            gl?.UniformMatrix4(shader!.GetUniformLocation("model"), 1, false, (float*)&model);
            gl?.UniformMatrix4(shader!.GetUniformLocation("view"), 1, false, (float*)&view);
            gl?.UniformMatrix4(shader!.GetUniformLocation("projection"), 1, false, (float*)&projection);

            gl?.DrawArrays(PrimitiveType.Triangles, 0, 36);
        }

        // clean
        private static void OnClose()
        {
            gl?.DeleteBuffer(vbo);
            gl?.DeleteVertexArray(vao);
            shader?.Dispose();
            gl?.Dispose();
        }
    }
}