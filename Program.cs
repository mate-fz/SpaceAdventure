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

        private static GL? Gl;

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
        private static void OnLoad()
        {
           Gl = GL.GetApi(window);

           Gl.ClearColor(0.05f, 0.05f, 0.15f, 1f); 
        }

        // logic
        private static void OnUpdate(double deltaTime)
        {
            
        }

        // draw
        private static void OnRender(double deltaTime)
        {
            Gl?.Clear((uint)ClearBufferMask.ColorBufferBit);
        }

        // clean
        private static void OnClose()
        {
            Gl?.Dispose();
        }
    }
}