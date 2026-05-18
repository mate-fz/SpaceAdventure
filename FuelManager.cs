using System;
using System.Collections.Generic;
using System.Numerics;
using Silk.NET.OpenGL;

namespace SpaceAdventure
{
    public class FuelManager : IDisposable
    {
        private struct FuelData
        {
            public Vector3 Position;
            public Quaternion Rotation;
            public float RotationSpeed;
            public Vector3 RotationAxis;
        }

        private List<FuelData> fuels = new();
        private Model fuelModel;
        private GL gl;

        public FuelManager(GL gl, string modelPath, int count, float range)
        {
            this.gl = gl;
            fuelModel = new Model(gl, modelPath);
            Generate(count, range);
        }

        private void Generate(int count, float range)
        {
            Random rand = new Random();
            for (int i = 0; i < count; i++)
            {
                fuels.Add(new FuelData
                {
                    Position = new Vector3(
                        (float)rand.NextDouble() * range * 2 - range,
                        (float)rand.NextDouble() * range * 2 - range,
                        (float)rand.NextDouble() * range * 2 - range
                    ),
                    Rotation = Quaternion.Identity,
                    RotationAxis = Vector3.Normalize(new Vector3(
                        (float)rand.NextDouble() * 2.0f - 1.0f, 
                        (float)rand.NextDouble() * 2.0f - 1.0f, 
                        (float)rand.NextDouble() * 2.0f - 1.0f)),
                    RotationSpeed = (float)rand.NextDouble() * 1.5f,
                });
            }   
        }

        public void Update(double deltaTime)
        {
            for (int i = 0; i < fuels.Count; i++)
            {
                var f = fuels[i];
                f.Rotation *= Quaternion.CreateFromAxisAngle(f.RotationAxis, f.RotationSpeed * (float)deltaTime);
                fuels[i] = f;
            }
        }

        public bool CheckPickup(Vector3 shipPos, float pickupRadius)
        {
            for (int i = fuels.Count - 1; i >= 0; i--)
            {
                if (Vector3.Distance(shipPos, fuels[i].Position) < pickupRadius)
                {
                    fuels.RemoveAt(i);
                    return true;
                }
            }
            return false;
        }

        public unsafe void Draw(Shader shader)
        {
            int modelLoc = shader.GetUniformLocation("model");
            int boostLoc = shader.GetUniformLocation("uBrightnessBoost");

            // glowing boost on fuel model
            gl.Uniform1(boostLoc, 3.0f);
            
            foreach (var fuel in fuels)
            {
                Matrix4x4 modelMatrix = Matrix4x4.CreateScale(40.0f) * Matrix4x4.CreateFromQuaternion(fuel.Rotation) * Matrix4x4.CreateTranslation(fuel.Position);

                gl.UniformMatrix4(modelLoc, 1, false, (float*)&modelMatrix);
                fuelModel.Draw(shader);
            }
            gl.Uniform1(boostLoc, 0.0f);
        }

        public void Dispose()
        {
            fuelModel.Dispose();
        }
    }
}