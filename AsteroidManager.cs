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
            Random rand = new Random();
            for (int i = 0; i < count; i++)
            {
                asteroids.Add(new AsteroidData
                {
                    Position = new Vector3(
                        (float)rand.NextDouble() * range * 2 - range,
                        (float)rand.NextDouble() * range * 2 - range,
                        (float)rand.NextDouble() * range * 2 - range
                    ),
                    Rotation = Quaternion.CreateFromYawPitchRoll(
                        (float)rand.NextDouble() * MathF.PI,
                        (float)rand.NextDouble() * MathF.PI,
                        (float)rand.NextDouble() * MathF.PI
                    ),
                    Scale = (float)rand.NextDouble() * 5.0f + 1.0f,
                    RotationSpeed = (float)rand.NextDouble() * 0.5f,
                    RotationAxis = Vector3.Normalize(new Vector3(
                        (float)rand.NextDouble(), 
                        (float)rand.NextDouble(), 
                        (float)rand.NextDouble())),

                    ModelIndex = rand.Next(0, models.Count)
                });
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

        public void Dispose()
        {
            foreach (var model in models)
            {
                model.Dispose();
            }
        }
    }
}