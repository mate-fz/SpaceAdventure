using System;
using Silk.NET.Windowing;
using Silk.NET.Maths;
using System.Numerics;
using Silk.NET.OpenGL;
using Silk.NET.Input;

namespace SpaceAdventure
{
    class Program
    {
        private static IWindow? window;
        private static GL? gl;
        private static Shader? shader;

        private static IInputContext? input;

        private static uint skyboxTexture;
        private static Shader? skyboxShader;
        private static uint skyboxVao;
        private static uint skyboxVbo;

        private static Vector3 cameraPosition = new Vector3(0.0f, 0.0f, 3.0f);
        private static Vector3 cameraFront = new Vector3(0.0f, 0.0f, -1.0f);
        private static Vector3 cameraUp = Vector3.UnitY;

        private static float yaw = 90f;
        private static float pitch = 0f;
        private static Vector2 lastMousePos;
        private static bool firstMove = true;

        private static Matrix4x4 projection;
        private static Model? spaceship;

        private static Vector3 shipPosition = new Vector3(0, 0, 0);
        private static float cameraDistance = 2.0f;

        // horizontal direction
        private static float shipYaw = 0f;
        // turning animation
        private static float shipRoll = 0f;
        // target angle
        private static float targetRoll = 0f;
        // vertical direction
        private static float shipPitch = 0f;

        private static readonly float[] skyboxVertices = {
            -1.0f,  1.0f, -1.0f, -1.0f, -1.0f, -1.0f,  1.0f, -1.0f, -1.0f,
            1.0f, -1.0f, -1.0f,  1.0f,  1.0f, -1.0f, -1.0f,  1.0f, -1.0f,
            -1.0f, -1.0f,  1.0f, -1.0f, -1.0f, -1.0f, -1.0f,  1.0f, -1.0f,
            -1.0f,  1.0f, -1.0f, -1.0f,  1.0f,  1.0f, -1.0f, -1.0f,  1.0f,
            1.0f, -1.0f, -1.0f,  1.0f, -1.0f,  1.0f,  1.0f,  1.0f,  1.0f,
            1.0f,  1.0f,  1.0f,  1.0f,  1.0f, -1.0f,  1.0f, -1.0f, -1.0f,
            -1.0f, -1.0f,  1.0f, -1.0f,  1.0f,  1.0f,  1.0f,  1.0f,  1.0f,
            1.0f,  1.0f,  1.0f,  1.0f, -1.0f,  1.0f, -1.0f, -1.0f,  1.0f,
            -1.0f,  1.0f, -1.0f,  1.0f,  1.0f, -1.0f,  1.0f,  1.0f,  1.0f,
            1.0f,  1.0f,  1.0f, -1.0f,  1.0f,  1.0f, -1.0f,  1.0f, -1.0f,
            -1.0f, -1.0f, -1.0f, -1.0f, -1.0f,  1.0f,  1.0f, -1.0f, -1.0f,
            1.0f, -1.0f, -1.0f, -1.0f, -1.0f,  1.0f,  1.0f, -1.0f,  1.0f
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
            window.FramebufferResize += OnFramebufferResize;

            window.Run();
        }

        // initialization
        private static unsafe void OnLoad()
        {
            gl = GL.GetApi(window);

            input = window!.CreateInput();
    
            // mouse
            var mouse = input.Mice[0];
            mouse.Cursor.CursorMode = CursorMode.Raw;
            mouse.MouseMove += OnMouseMove;

            foreach (var keyboard in input.Keyboards)
            {
                keyboard.KeyDown += OnKeyDown;
            }

            gl.Enable(EnableCap.DepthTest);

            shader = new Shader(gl, "Shaders/shader.vert", "Shaders/shader.frag");

            // skybox
            string[] faces = {
                "Assets/skybox/right.png",
                "Assets/skybox/left.png",
                "Assets/skybox/top.png",
                "Assets/skybox/bottom.png",
                "Assets/skybox/front.png",
                "Assets/skybox/back.png"
            };

            skyboxTexture = Texture.LoadCubemap(gl, faces);

            skyboxShader = new Shader(gl!, "Shaders/skybox.vert", "Shaders/skybox.frag");

            skyboxVao = gl!.GenVertexArray();
            gl.BindVertexArray(skyboxVao);

            skyboxVbo = gl.GenBuffer();
            gl.BindBuffer(BufferTargetARB.ArrayBuffer, skyboxVbo);

            fixed (void* v = skyboxVertices)
            {
                gl.BufferData(BufferTargetARB.ArrayBuffer, (nuint)(skyboxVertices.Length * sizeof(float)), v, BufferUsageARB.StaticDraw);
            }

            gl.VertexAttribPointer(0, 3, VertexAttribPointerType.Float, false, 3 * sizeof(float), (void*)0);
            gl.EnableVertexAttribArray(0);

            spaceship = new Model(gl, "Assets/models/spaceship.glb");

            OnFramebufferResize(window!.FramebufferSize);
        }

        // logic
        private static void OnUpdate(double deltaTime)
        {
            // input
            var keyboard = input!.Keyboards[0];
            float turnSpeed = 1.5f * (float)deltaTime;
            float rollSpeed = 2.0f * (float)deltaTime;
            float maxRoll = 0.5f;

            bool turning = false;

            // horizontal
            if (keyboard.IsKeyPressed(Key.A))
            {
                shipYaw += turnSpeed;
                targetRoll = maxRoll;
                turning = true;
            }
            if (keyboard.IsKeyPressed(Key.D))
            {
                shipYaw -= turnSpeed;
                targetRoll = -maxRoll;
                turning = true;
            }

            // vertical
            if (keyboard.IsKeyPressed(Key.W))
            {
                shipPitch += turnSpeed;
            }
            if (keyboard.IsKeyPressed(Key.S))
            {
                shipPitch -= turnSpeed;
            }

            if (!turning)
            {
                targetRoll = 0f;
            }

            shipRoll += (targetRoll - shipRoll) * Math.Clamp(rollSpeed, 0, 1);
        }

        // draw
        private static unsafe void OnRender(double deltaTime)
        {
            gl?.Clear((uint)ClearBufferMask.ColorBufferBit | (uint)ClearBufferMask.DepthBufferBit);

            float yawRad = yaw * MathF.PI / 180f;
            float pitchRad = pitch * MathF.PI / 180f;

            cameraPosition.X = shipPosition.X + cameraDistance * MathF.Cos(pitchRad) * MathF.Cos(yawRad);
            cameraPosition.Y = shipPosition.Y + cameraDistance * MathF.Sin(pitchRad);
            cameraPosition.Z = shipPosition.Z + cameraDistance * MathF.Cos(pitchRad) * MathF.Sin(yawRad);

            shader?.Use();

            gl!.Uniform3(shader!.GetUniformLocation("lightPos"), 20.0f, 20.0f, 20.0f);
            gl!.Uniform3(shader.GetUniformLocation("lightColor"), 1.0f, 1.0f, 1.0f);

            float lookAtOffset = 0.5f;
            Vector3 targetPoint = shipPosition + new Vector3(0, lookAtOffset, 0);

            // camera location (always on target)
            var view = Matrix4x4.CreateLookAt(cameraPosition, targetPoint, cameraUp);

            var modelMatrix = Matrix4x4.CreateScale(0.5f) * Matrix4x4.CreateRotationZ(shipRoll) * Matrix4x4.CreateRotationX(shipPitch) * Matrix4x4.CreateRotationY(shipYaw) * Matrix4x4.CreateTranslation(shipPosition);

            gl?.UniformMatrix4(shader!.GetUniformLocation("model"), 1, false, (float*)&modelMatrix);
            gl?.UniformMatrix4(shader!.GetUniformLocation("view"), 1, false, (float*)&view);
            fixed (Matrix4x4* p = &projection)
            {
                gl?.UniformMatrix4(shader!.GetUniformLocation("projection"), 1, false, (float*)p);
            }

            spaceship?.Draw(shader);

            // drawing skybox
            gl!.DepthFunc(DepthFunction.Lequal);
            skyboxShader!.Use();

            var skyboxView = Matrix4x4.CreateLookAt(Vector3.Zero, cameraFront, cameraUp); 

            gl.UniformMatrix4(skyboxShader.GetUniformLocation("view"), 1, false, (float*)&skyboxView);
            fixed (Matrix4x4* p = &projection)
            {
                gl.UniformMatrix4(skyboxShader.GetUniformLocation("projection"), 1, false, (float*)p);
            }

            gl.BindVertexArray(skyboxVao);
            gl.ActiveTexture(TextureUnit.Texture0);
            gl.BindTexture(TextureTarget.TextureCubeMap, skyboxTexture);
            gl.Uniform1(skyboxShader.GetUniformLocation("skybox"), 0);

            gl.DrawArrays(PrimitiveType.Triangles, 0, 36);
            gl.DepthFunc(DepthFunction.Less);
        }

        // resize window
        private static void OnFramebufferResize(Vector2D<int> size)
        {
            gl?.Viewport(0, 0, (uint)size.X, (uint)size.Y);

            float aspectRatio = (float)size.X / (float)size.Y;
            projection = Matrix4x4.CreatePerspectiveFieldOfView(MathF.PI / 4f, aspectRatio, 0.1f, 100f);
        }

        // clean
        private static void OnClose()
        {
            gl?.DeleteBuffer(skyboxVbo);
            gl?.DeleteVertexArray(skyboxVao);
            gl?.DeleteTexture(skyboxTexture);

            shader?.Dispose();
            skyboxShader?.Dispose();

            spaceship?.Dispose();

            gl?.Dispose();
        }

        private static void OnKeyDown(IKeyboard keyboard, Key key, int keyCode)
        {
            if (key == Key.Escape)
            {
                window!.Close();
            }
        }

        private static void OnMouseMove(IMouse mouse, Vector2 position)
        {
            // initial position
            if (firstMove)
            {
                lastMousePos = position;
                firstMove = false;
            }

            float xOffset = position.X - lastMousePos.X;
            float yOffset = position.Y - lastMousePos.Y;
            lastMousePos = position;
            
            float sensitivity = 0.03f;
            xOffset *= sensitivity;
            yOffset *= sensitivity;

            yaw += xOffset;
            pitch += yOffset;

            // limit
            if (pitch > 30.0f)
                pitch = 30.0f;
            if (pitch < -10.0f)
                pitch = -10.0f;

            // direction vector
            float yawRad = yaw * MathF.PI / 180f;
            float pitchRad = pitch * MathF.PI / 180f;

            Vector3 front;
            front.X = MathF.Cos(yawRad) * MathF.Cos(pitchRad);
            front.Y = MathF.Sin(pitchRad);
            front.Z = MathF.Sin(yawRad) * MathF.Cos(pitchRad);

            cameraFront = Vector3.Normalize(front);
        }
    }
}