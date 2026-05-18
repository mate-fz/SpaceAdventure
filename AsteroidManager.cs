using System;
using System.Collections.Generic;
using System.Numerics;
using System.Runtime.ExceptionServices;
using Silk.NET.OpenGL;

namespace SpaceAdventure
{
    public class AsteroidManager : IDisposable
    {
        public struct AsteroidData
        {
            public Vector3 Position;
            public Quaternion Rotation;
            public float Scale;
            public float RotationSpeed;
            public Vector3 RotationAxis;
            public int ModelIndex;
            public int Health;
        }

        private List<AsteroidData> asteroids = new();
        private List<Model> models = new();
        private GL gl;

        public AsteroidManager(GL gl, string[] modelPaths, int count, float range)
        {
            this.gl = gl;
            foreach (var path in modelPaths)
            {
                models.Add(new Model(gl, path));
            }
            Generate(count, range);
        }

        private void Generate(int count, float range)
        {
            float minDistance = 7.0f;
            int maxAttempts = 10;

            Random rand = new Random();
            for (int i = 0; i < count; i++)
            {
                Vector3 newPos = Vector3.Zero;
                bool positionValid = false;
                int attempts = 0;

                while (!positionValid && attempts < maxAttempts)
                {
                    newPos = new Vector3(
                        (float)rand.NextDouble() * range * 2 - range,
                        (float)rand.NextDouble() * range * 2 - range,
                        (float)rand.NextDouble() * range * 2 - range
                    );

                    positionValid = true;
                    attempts++;

                    foreach (var existing in asteroids)
                    {
                        if (Vector3.Distance(newPos, existing.Position) < minDistance)
                        {
                            positionValid = false;
                            break;
                        }
                    }

                    // dont spawn into an asteroid
                    if (Vector3.Distance(newPos, Vector3.Zero) < 10.0f)
                    {
                        positionValid = false;
                    }
                }

                if (positionValid)
                {
                    asteroids.Add(new AsteroidData
                    {
                        Position = newPos,
                        Rotation = Quaternion.CreateFromYawPitchRoll(
                            (float)rand.NextDouble() * MathF.PI,
                            (float)rand.NextDouble() * MathF.PI,
                            (float)rand.NextDouble() * MathF.PI
                        ),
                        Scale = (float)rand.NextDouble() * 5.0f + 1.0f,
                        RotationSpeed = (float)rand.NextDouble() * 1.2f,
                        RotationAxis = Vector3.Normalize(new Vector3(
                            (float)rand.NextDouble() * 2.0f - 1.0f, 
                            (float)rand.NextDouble() * 2.0f - 1.0f, 
                            (float)rand.NextDouble() * 2.0f - 1.0f)),
                        ModelIndex = rand.Next(0, models.Count),
                        Health = 10
                    });
                }
            }
        }

        public void Update(double deltaTime)
        {
            for (int i = 0; i < asteroids.Count; i++)
            {
                var a = asteroids[i];
                a.Rotation *= Quaternion.CreateFromAxisAngle(a.RotationAxis, a.RotationSpeed * (float)deltaTime);
                asteroids[i] = a;
            }
        }

        public unsafe void Draw(Shader shader)
        {
            int modelLoc = shader.GetUniformLocation("model");
            
            foreach (var asteroid in asteroids)
            {
                Matrix4x4 modelMatrix = Matrix4x4.CreateScale(asteroid.Scale) * Matrix4x4.CreateFromQuaternion(asteroid.Rotation) * Matrix4x4.CreateTranslation(asteroid.Position);

                gl.UniformMatrix4(modelLoc, 1, false, (float*)&modelMatrix);
                
                models[asteroid.ModelIndex].Draw(shader);
            }
        }

        public bool CheckCollisionWithBullet(Vector3 bulletPos, float radius, out bool wasDestroyed)
        {
            wasDestroyed = false;
            for (int i = asteroids.Count - 1; i >= 0; i--)
            {
                float collisionDistance = (asteroids[i].Scale * 0.8f) + radius;

                if (Vector3.Distance(bulletPos, asteroids[i].Position) < collisionDistance)
                {
                    var a = asteroids[i];
                    a.Health -= 1;

                    if (a.Health <= 0)
                    {
                        asteroids.RemoveAt(i);
                        wasDestroyed = true;
                    }
                    else
                    {
                        asteroids[i] = a;
                    }
                    
                    return true;
                }
            }
            return false;
        }

        public bool CheckCollisionWithShip(Vector3 shipPos, float shipRadius)
        {
            foreach (var asteroid in asteroids)
            {
                float collisionDistance = (asteroid.Scale * 0.8f) + shipRadius;

                if (Vector3.Distance(shipPos, asteroid.Position) < collisionDistance)
                {
                    return true;
                }
            }
            return false;
        }

        public int Count()
        {
            return asteroids.Count;
        }

        public void Dispose()
        {
            foreach (var model in models)
            {
                model.Dispose();
            }
        }
    }
}