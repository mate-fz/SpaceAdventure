using System;
using System.Numerics;
using Silk.NET.Input;
using Silk.NET.OpenGL;

namespace SpaceAdventure
{
    public class SpaceShip : IDisposable
    {
        public Vector3 Position { get; private set; } = Vector3.Zero;
        public Quaternion Orientation { get; private set; } = Quaternion.Identity;
        public float Speed { get; set; } = 10.0f;

        // firearm
        public float WeaponHeat { get; private set; } = 0f;
        public bool IsOverheated { get; private set; } = false;
        private float shootCooldown = 0f;
        private const float HeatPerShot = 0.13f;
        private const float CoolingRate = 0.35f;
        private const float ShootInterval = 0.2f;

        private Model model;
        private GL gl;

        public SpaceShip(GL gl, string modelPath)
        {
            this.gl = gl;
            this.model = new Model(gl, modelPath);
        }

        public void Update(float dt, IMouse mouse, IKeyboard keyboard, ProjectileManager projectileManager, AsteroidManager asteroidManager)
        {
            // movement
            float rollSpeed = 2.0f * dt;
            if (keyboard.IsKeyPressed(Key.A))
            {
                Orientation *= Quaternion.CreateFromAxisAngle(Vector3.UnitZ, rollSpeed);
            }
            if (keyboard.IsKeyPressed(Key.D))
            {
                Orientation *= Quaternion.CreateFromAxisAngle(Vector3.UnitZ, -rollSpeed);
            }
            Orientation = Quaternion.Normalize(Orientation);

            Vector3 shipForward = Vector3.Transform(-Vector3.UnitZ, Orientation);

            Position += shipForward * Speed * dt;

            // weapon cooling
            if (WeaponHeat > 0)
            {
                WeaponHeat -= CoolingRate * dt;
                if (WeaponHeat < 0) 
                    WeaponHeat = 0;
            }

            if (IsOverheated && WeaponHeat <= 0)
                IsOverheated = false;

            // fire
            if (shootCooldown > 0)
                shootCooldown -= dt;

            if (mouse.IsButtonPressed(MouseButton.Left) && shootCooldown <= 0 && !IsOverheated)
            {
                projectileManager.Fire(Position, Orientation);
                shootCooldown = ShootInterval;
                WeaponHeat += HeatPerShot;

                if (WeaponHeat >= 1.0f)
                {
                    WeaponHeat = 1.0f;
                    IsOverheated = true;
                }
            }
        }

        public void ApplyMouseLook(float xOffset, float yOffset, float sensitivity)
        {
            Quaternion pitch = Quaternion.CreateFromAxisAngle(Vector3.UnitX, -yOffset * sensitivity);
            Quaternion yaw = Quaternion.CreateFromAxisAngle(Vector3.UnitY, -xOffset * sensitivity);

            Orientation = Orientation * pitch * yaw;
            Orientation = Quaternion.Normalize(Orientation);
        }

        public unsafe void Draw(Shader shader)
        {
            Matrix4x4 modelMatrix = Matrix4x4.CreateScale(0.5f) * Matrix4x4.CreateFromQuaternion(Orientation) * Matrix4x4.CreateTranslation(Position);

            gl.UniformMatrix4(shader.GetUniformLocation("model"), 1, false, (float*)&modelMatrix);
            model.Draw(shader);
        }

        public void Reset()
        {
            Position = Vector3.Zero;
            Orientation = Quaternion.Identity;
            Speed = 10.0f;
            WeaponHeat = 0f;
            IsOverheated = false;
        }

        public void Dispose()
        {
            model?.Dispose();
        }
    }
}