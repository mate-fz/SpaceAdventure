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
        private enum CameraMode
        {
            Free,
            ThirdPerson,
            FirstPerson
        }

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
        private static CameraMode currentCameraMode = CameraMode.ThirdPerson;
        private static float cameraDistance = 2.0f;

        private static Vector2 lastMousePos;
        private static bool firstMove = true;
        private static Matrix4x4 projection;
        
        // models
        private static SpaceShip? spaceShip;
        private static AsteroidManager? asteroidManager;
        private static int asteroidCount = 100;
        private static int fuelCount = 75;
        private static float range = 75f;

        private static FuelManager? fuelManager;
        private static ProjectileManager? projectileManager;

        private static HudManager? hudManager;

        private static float currentFuel = 100f;
        private static float maxFuel = 100f;
        private static float fuelConsumptionRate = 4f;

        private static bool isGameOver = false;
        private static bool isWin = false;
        private static uint winTexture;
        private static uint loseCrashTexture;
        private static uint loseFuelTexture;
        // 0 - no death, 1 - crash, 2 - fuel
        private static int gameOverReason = 0;

        private static ExplosionManager? explosionManager;

        private static uint[] digitTextures = new uint[10];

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

            spaceShip = new SpaceShip(gl!, "Assets/models/spaceship.glb");
            string[] asteroidFiles = {
                "Assets/models/asteroid_grey.glb",
                "Assets/models/asteroid_yellow.glb"
            };
            asteroidManager = new AsteroidManager(gl, asteroidFiles, asteroidCount, range);
            projectileManager = new ProjectileManager(gl, "Assets/models/bullet.glb");
            fuelManager = new FuelManager(gl, "Assets/models/fuel.glb", fuelCount, range);
            hudManager = new HudManager(gl);
            winTexture = Texture.Load(gl!, "Assets/textures/win.png");
            loseCrashTexture = Texture.Load(gl!, "Assets/textures/lose_crash.png");
            loseFuelTexture = Texture.Load(gl!, "Assets/textures/lose_fuel.png");
            explosionManager = new ExplosionManager(gl!, "Assets/textures/explosion.png");
            for (int i = 0; i < 10; i++)
            {
                digitTextures[i] = Texture.Load(gl!, $"Assets/textures/digits/{i}.png");
            }

            OnFramebufferResize(window!.FramebufferSize);
        }

        // logic
        private static void OnUpdate(double deltaTime)
        {
            if (isGameOver || isWin)
                return;

            float dt = (float)deltaTime;

            spaceShip?.Update(dt, input!.Mice[0], input!.Keyboards[0], projectileManager!, asteroidManager!);

            projectileManager?.Update((float)deltaTime, asteroidManager!, explosionManager!);

            asteroidManager?.Update((float)deltaTime);

            fuelManager?.Update((float)deltaTime);

            if (asteroidManager != null && spaceShip != null)
            {
                if (asteroidManager.CheckCollisionWithShip(spaceShip.Position, 1.0f))
                {
                    TriggerGameOver(spaceShip.Position, 1);
                }
            }

            // fuel consumption
            if (currentFuel > 0)
            {
                currentFuel -= fuelConsumptionRate * (float)deltaTime;
            }
            else
            {
                currentFuel = 0;
                TriggerGameOver(spaceShip!.Position, 2);
            }

            // fuel pickup
            if (fuelManager != null && spaceShip != null)
            {
                if (fuelManager.CheckPickup(spaceShip.Position, 1.5f))
                {
                    currentFuel = MathF.Min(maxFuel, currentFuel + 35f);
                }
            }

            if (asteroidManager != null && asteroidManager.Count() == 0)
            {
                isWin = true;
                spaceShip!.Speed = 0;
            }
        }

        // draw
        private static unsafe void OnRender(double deltaTime)
        {
            gl?.Clear((uint)ClearBufferMask.ColorBufferBit | (uint)ClearBufferMask.DepthBufferBit);

            if (spaceShip == null)
            {
                return;
            }

            Vector3 targetPoint = Vector3.Zero;

            // camera lock
            switch (currentCameraMode)
            {
                case CameraMode.ThirdPerson:
                    Vector3 tpOffset = new Vector3(0.0f, 1.0f, cameraDistance);
                    cameraPosition = spaceShip.Position + Vector3.Transform(tpOffset, spaceShip.Orientation);
                    cameraUp = Vector3.Transform(Vector3.UnitY, spaceShip.Orientation);
                    targetPoint = spaceShip.Position + Vector3.Transform(new Vector3(0, 0.5f, 0), spaceShip.Orientation);
                    break;

                case CameraMode.FirstPerson:
                    Vector3 fpOffset = new Vector3(0f, 0.2f, -0.32f); 
                    cameraPosition = spaceShip.Position + Vector3.Transform(fpOffset, spaceShip.Orientation);
                    cameraUp = Vector3.Transform(Vector3.UnitY, spaceShip.Orientation);
                    targetPoint = cameraPosition + Vector3.Transform(-Vector3.UnitZ, spaceShip.Orientation);
                    break;

                case CameraMode.Free:
                    cameraUp = Vector3.UnitY;
                    targetPoint = spaceShip.Position; 
                    break;
            }

            shader?.Use();

            // light
            gl!.Uniform3(shader!.GetUniformLocation("lightPos"), 20.0f, 20.0f, 20.0f);
            gl!.Uniform3(shader.GetUniformLocation("lightColor"), 1.0f, 1.0f, 1.0f);

            var view = Matrix4x4.CreateLookAt(cameraPosition, targetPoint, cameraUp);

            gl?.UniformMatrix4(shader!.GetUniformLocation("view"), 1, false, (float*)&view);
            fixed (Matrix4x4* p = &projection)
            {
                gl?.UniformMatrix4(shader!.GetUniformLocation("projection"), 1, false, (float*)p);
            }

            if (!isGameOver)
            {
                spaceShip?.Draw(shader);
            }
            asteroidManager?.Draw(shader);
            fuelManager?.Draw(shader);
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

            explosionManager?.Draw((float)deltaTime, view, projection);


            // UI
            int remaining = asteroidManager?.Count() ?? 0;

            float dWidth = 20f;
            float dHeight = 30f;
            float posX = window!.FramebufferSize.X - 50f;
            float posY = window!.FramebufferSize.Y - 50f;

            hudManager?.DrawNumber(remaining, dWidth, dHeight, posX, posY, digitTextures, window!.FramebufferSize.X, window!.FramebufferSize.Y);

            if (isWin)
            {
                hudManager?.DrawWin(winTexture, window!.FramebufferSize.X, window!.FramebufferSize.Y);
            }
            else if (isGameOver)
            {
                uint textureToDraw = (gameOverReason == 1) ? loseCrashTexture : loseFuelTexture;
    
                hudManager?.DrawGameOver(textureToDraw, window!.FramebufferSize.X, window!.FramebufferSize.Y);
            }
            else
            {
                hudManager?.DrawHeatBar(spaceShip!.WeaponHeat, spaceShip.IsOverheated, window!.FramebufferSize.X, window!.FramebufferSize.Y);
                hudManager?.DrawFuelBar(currentFuel / maxFuel, window!.FramebufferSize.X, window!.FramebufferSize.Y);
            }
        }

        // resize window
        private static void OnFramebufferResize(Vector2D<int> size)
        {
            gl?.Viewport(0, 0, (uint)size.X, (uint)size.Y);

            float aspectRatio = (float)size.X / (float)size.Y;
            projection = Matrix4x4.CreatePerspectiveFieldOfView(MathF.PI / 4f, aspectRatio, 0.1f, 1000f);
        }

        // clean
        private static void OnClose()
        {
            gl?.DeleteBuffer(skyboxVbo);
            gl?.DeleteVertexArray(skyboxVao);
            gl?.DeleteTexture(skyboxTexture);

            shader?.Dispose();
            skyboxShader?.Dispose();

            spaceShip?.Dispose();

            asteroidManager?.Dispose();

            fuelManager?.Dispose();

            projectileManager?.Dispose();

            hudManager?.Dispose();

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
                currentCameraMode = currentCameraMode == CameraMode.Free ? CameraMode.ThirdPerson : CameraMode.Free;
            }

            if (key == Key.V)
            {
                if (currentCameraMode == CameraMode.ThirdPerson)
                {
                    currentCameraMode = CameraMode.FirstPerson;
                }
                else if (currentCameraMode == CameraMode.FirstPerson)
                {
                    currentCameraMode = CameraMode.Free;
                }
                else
                {
                    currentCameraMode = CameraMode.ThirdPerson;
                }
            }

            if (key == Key.R && (isGameOver || isWin))
            {
                ResetGame();
            }
        }

        private static void OnMouseMove(IMouse mouse, Vector2 position)
        {
            if (isGameOver || isWin)
                return;

            // initial position
            if (firstMove)
            {
                lastMousePos = position;
                firstMove = false;
            }

            float xOffset = position.X - lastMousePos.X;
            float yOffset = position.Y - lastMousePos.Y;
            lastMousePos = position;
            
            spaceShip?.ApplyMouseLook(xOffset, yOffset, 0.0003f);
        }

        private static void TriggerGameOver(Vector3 pos, int reason)
        {
            if (!isGameOver)
            {
                isGameOver = true;
                gameOverReason = reason;
                spaceShip!.Speed = 0;
                explosionManager?.Trigger(pos);
            }
        }

        private static void ResetGame()
        {
            isGameOver = false;
            isWin = false;
            currentFuel = 100f;
            currentCameraMode = CameraMode.ThirdPerson;
                
            spaceShip?.Reset();

            string[] asteroidFiles = { "Assets/models/asteroid_grey.glb", "Assets/models/asteroid_yellow.glb" };
            asteroidManager = new AsteroidManager(gl!, asteroidFiles, asteroidCount, range);
            fuelManager = new FuelManager(gl!, "Assets/models/fuel.glb", fuelCount, range);
        }
    }
}