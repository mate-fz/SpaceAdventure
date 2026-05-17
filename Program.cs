using System;
using Silk.NET.Windowing;
using Silk.NET.Maths;
using System.Numerics;
using Silk.NET.OpenGL;
using Silk.NET.Input;
using System.Xml;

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

        private static Vector3 cameraPosition;
        private static Vector3 cameraUp = Vector3.UnitY;
        private static bool isCameraLocked = true;

        private static Vector2 lastMousePos;
        private static bool firstMove = true;

        private static Matrix4x4 projection;
        private static Model? spaceship;

        private static Vector3 shipPosition = new Vector3(0, 0, 0);
        private static float cameraDistance = 2.0f;

        // ship coord system
        private static Quaternion shipOrientation = Quaternion.Identity;

        private static float shipSpeed = 7.0f;

        private static AsteroidManager? asteroidManager;

        private static ProjectileManager? projectileManager;

        private static float shootCooldown = 0f;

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

            options.WindowState = WindowState.Fullscreen;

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

            string[] asteroidFiles = {
                "Assets/models/asteroid_grey.glb",
                "Assets/models/asteroid_yellow.glb"
            };
            asteroidManager = new AsteroidManager(gl, asteroidFiles, 50, 50);

            projectileManager = new ProjectileManager(gl, "Assets/models/bullet.glb");

            OnFramebufferResize(window!.FramebufferSize);
        }

        // logic
        private static void OnUpdate(double deltaTime)
        {
            // input
            var keyboard = input!.Keyboards[0];
            float rollSpeed = 2.0f * (float)deltaTime;

            // horizontal
            if (keyboard.IsKeyPressed(Key.A))
            {
                shipOrientation *= Quaternion.CreateFromAxisAngle(Vector3.UnitZ, rollSpeed);
            }
            if (keyboard.IsKeyPressed(Key.D))
            {
                shipOrientation *= Quaternion.CreateFromAxisAngle(Vector3.UnitZ, -rollSpeed);
            }
            shipOrientation = Quaternion.Normalize(shipOrientation);

            Vector3 shipForward = Vector3.Transform(-Vector3.UnitZ, shipOrientation);

            shipPosition += shipForward * shipSpeed * (float)deltaTime;

            var mouse = input!.Mice[0];

            if (shootCooldown > 0)
            {
                shootCooldown -= (float)deltaTime;
            }

            if (mouse.IsButtonPressed(MouseButton.Left) && shootCooldown <= 0)
            {
                projectileManager?.Fire(shipPosition, shipOrientation);
                shootCooldown = 0.2f;
            }

            projectileManager?.Update((float)deltaTime, asteroidManager!);
            asteroidManager?.Update((float)deltaTime);
        }

        // draw
        private static unsafe void OnRender(double deltaTime)
        {
            gl?.Clear((uint)ClearBufferMask.ColorBufferBit | (uint)ClearBufferMask.DepthBufferBit);

            Matrix4x4 shipRotation = Matrix4x4.CreateFromQuaternion(shipOrientation);

            // camera lock
            if (isCameraLocked)
            {
                Vector3 localCameraOffset = new Vector3(0.0f, 1.0f, cameraDistance);
                Vector3 worldCameraOffset = Vector3.Transform(localCameraOffset, shipRotation);
                cameraPosition = shipPosition + worldCameraOffset;
                cameraUp = Vector3.Transform(Vector3.UnitY, shipRotation);
            }
            else
            {
                cameraUp = Vector3.UnitY;
            }

            shader?.Use();

            // light
            gl!.Uniform3(shader!.GetUniformLocation("lightPos"), 20.0f, 20.0f, 20.0f);
            gl!.Uniform3(shader.GetUniformLocation("lightColor"), 1.0f, 1.0f, 1.0f);


            Vector3 targetPoint = shipPosition + Vector3.Transform(new Vector3(0, 0.5f, 0), shipRotation);
            var view = Matrix4x4.CreateLookAt(cameraPosition, targetPoint, cameraUp);
            var modelMatrix = Matrix4x4.CreateScale(0.5f) * shipRotation * Matrix4x4.CreateTranslation(shipPosition);

            gl?.UniformMatrix4(shader!.GetUniformLocation("model"), 1, false, (float*)&modelMatrix);
            gl?.UniformMatrix4(shader!.GetUniformLocation("view"), 1, false, (float*)&view);
            fixed (Matrix4x4* p = &projection)
            {
                gl?.UniformMatrix4(shader!.GetUniformLocation("projection"), 1, false, (float*)p);
            }

            spaceship?.Draw(shader);

            asteroidManager?.Draw(shader);

            projectileManager?.Draw(shader);

            // drawing skybox
            gl!.DepthFunc(DepthFunction.Lequal);
            skyboxShader!.Use();

            Matrix4x4 skyboxView = view;
            skyboxView.M41 = 0;
            skyboxView.M42 = 0;
            skyboxView.M43 = 0;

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

            asteroidManager?.Dispose();

            gl?.Dispose();
        }

        private static void OnKeyDown(IKeyboard keyboard, Key key, int keyCode)
        {
            if (key == Key.Escape)
            {
                window!.Close();
            }

            if (key == Key.C)
            {
                isCameraLocked = !isCameraLocked;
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
            
            float sensitivity = 0.0003f;

            float pitchDelta = -yOffset * sensitivity;
            float yawDelta = -xOffset * sensitivity;

            Quaternion pitchRot = Quaternion.CreateFromAxisAngle(Vector3.UnitX, pitchDelta);
            Quaternion yawRot = Quaternion.CreateFromAxisAngle(Vector3.UnitY, yawDelta);

            shipOrientation = shipOrientation * pitchRot * yawRot;
            shipOrientation = Quaternion.Normalize(shipOrientation);
        }
    }
}