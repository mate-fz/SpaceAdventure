using Silk.NET.Assimp;
using Silk.NET.OpenGL;
using System.Collections.Generic;
using System.Numerics;
using AssimpMesh = Silk.NET.Assimp.Mesh;

namespace SpaceAdventure
{
    public class Model : IDisposable
    {
        private GL gl;
        private Assimp assimp;
        private List<Mesh> meshes = new List<Mesh>();

        public Model(GL gl, string path)
        {
            this.gl = gl;
            this.assimp = Assimp.GetApi();

            LoadModel(path);
        }

        private unsafe void LoadModel(string path)
        {
            var scene = assimp.ImportFile(path, (uint)(PostProcessSteps.Triangulate | 
                                          PostProcessSteps.GenerateSmoothNormals | 
                                          PostProcessSteps.FlipUVs));

            if (scene == null || scene->MFlags == (uint)SceneFlags.Incomplete || scene->MRootNode == null)
            {
                throw new Exception("Assimp error: " + assimp.GetErrorStringS());
            }

            ProcessNode(scene->MRootNode, scene);
        }

        private unsafe void ProcessNode(Node* node, Scene* scene)
        {
            for (int i = 0; i < node->MNumMeshes; i++)
            {
                var mesh = scene->MMeshes[node->MMeshes[i]];
                meshes.Add(ProcessMesh(mesh, scene));   
            }

            for (int i = 0; i < node->MNumChildren; i++)
            {
                ProcessNode(node->MChildren[i], scene);
            }
        }

        private unsafe Mesh ProcessMesh(AssimpMesh* mesh, Scene* scene)
        {
            List<Vertex> vertices = new List<Vertex>();
            List<uint> indices = new List<uint>();

            for (int i = 0; i < mesh->MNumVertices; i++)
            {
                Vertex vertex = new Vertex();

                vertex.Position = new Vector3(mesh->MVertices[i].X, mesh->MVertices[i].Y, mesh->MVertices[i].Z);

                if (mesh->MNormals != null)
                    vertex.Normal = new Vector3(mesh->MNormals[i].X, mesh->MNormals[i].Y, mesh->MNormals[i].Z);

                if (mesh->MTextureCoords[0] != null)
                    vertex.TexCoords = new Vector2(mesh->MTextureCoords[0][i].X, mesh->MTextureCoords[0][i].Y);

                vertices.Add(vertex);
            }

            for (int i = 0; i < mesh->MNumFaces; i++)
            {
                var face = mesh->MFaces[i];
                for (int j = 0; j < face.MNumIndices; j++)
                {
                    indices.Add(face.MIndices[j]);
                }
            }

            var newMesh = new Mesh(gl, vertices, indices);

            if (mesh->MMaterialIndex >= 0)
            {
                Material* material = scene->MMaterials[mesh->MMaterialIndex];
                float[] colorData = new float[4] { 1, 1, 1, 1 };
                uint max = 4;

                if (assimp.GetMaterialFloatArray(material, "$clr.base", 0, 0, colorData, &max) != Return.Success)
                {
                    assimp.GetMaterialFloatArray(material, "$clr.diffuse", 0, 0, colorData, &max);
                }
                
                newMesh.DefaultColor = new Vector4(colorData[0], colorData[1], colorData[2], colorData[3]);
            }

            return newMesh;
        }

        public void Draw(Shader shader)
        {
            foreach (var mesh in meshes)
            {
                mesh.Draw(shader);
            }
        }
        
        public void Dispose()
        {
            foreach (var mesh in meshes)
            {
                mesh.Dispose();
            }
            assimp.Dispose();
        }
    }
}