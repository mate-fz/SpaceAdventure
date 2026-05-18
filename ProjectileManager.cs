using System;
using System.Collections.Generic;
using System.Numerics;
using Silk.NET.OpenGL;

namespace SpaceAdventure
{
    public class ProjectileManager : IDisposable
    {
        private struct Projectile
        {
            public Vector3 Position;
            public Vector3 Velocity;
            public Quaternion Rotation;
            public float LifeTime;
        }

        private List<Projectile> projectiles = new();
        private Model bulletModel;
        private GL gl;
        private float speed = 40.0f;

        public ProjectileManager(GL gl, string modelPath)
        {
            this.gl = gl;
            bulletModel = new Model(gl, modelPath);
        }

        public void Fire(Vector3 shipPos, Quaternion shipOrientation)
        {
            // ahead
            Vector3 direction = Vector3.Transform(-Vector3.UnitZ, shipOrientation);

            Vector3 leftLocalOffset = new Vector3(-0.23f, -0.05f, -0.15f);
            Vector3 rightLocalOffset = new Vector3(0.23f, -0.05f, -0.15f);

            Vector3 leftWorldPos = shipPos + Vector3.Transform(leftLocalOffset, shipOrientation);
            Vector3 rightWorldPos = shipPos + Vector3.Transform(rightLocalOffset, shipOrientation);

            projectiles.Add(new Projectile
            {
                Position = leftWorldPos,
                Velocity = direction * speed,
                Rotation = shipOrientation,
                LifeTime = 3.0f // 3 sec
            });

            projectiles.Add(new Projectile
            {
                Position = rightWorldPos,
                Velocity = direction * speed,
                Rotation = shipOrientation,
                LifeTime = 3.0f // 3 sec
            });
        }

        public void Update(float deltaTime, AsteroidManager asteroidManager, ExplosionManager explosionManager)
        {
            for (int i = projectiles.Count - 1; i >= 0; i--)
            {
                var p = projectiles[i];
                p.Position += p.Velocity * deltaTime;
                p.LifeTime -= deltaTime;

                if (asteroidManager.CheckCollisionWithBullet(p.Position, 0.5f, out bool destroyed))
                {
                    if (destroyed)
                    {
                        explosionManager.Trigger(p.Position);
                    }
                    
                    projectiles.RemoveAt(i);
                    continue;
                }

                if (p.LifeTime <= 0)
                {
                    projectiles.RemoveAt(i);
                }
                else
                {
                    projectiles[i] = p;
                }
            }
        }

        public unsafe void Draw(Shader shader)
        {
            int modelLoc = shader.GetUniformLocation("model");
            foreach (var p in projectiles)
            {
                Matrix4x4 modelMatrix = Matrix4x4.CreateScale(0.025f) * Matrix4x4.CreateRotationY(MathF.PI) * Matrix4x4.CreateFromQuaternion(p.Rotation) * Matrix4x4.CreateTranslation(p.Position);

                gl.UniformMatrix4(modelLoc, 1, false, (float*)&modelMatrix);
                bulletModel.Draw(shader);
            }
        }

        public void Dispose()
        {
            bulletModel.Dispose();
        }
    }
}