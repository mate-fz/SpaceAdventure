using Silk.NET.OpenGL;
using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using System.Numerics;

namespace SpaceAdventure
{
    public class Mesh : IDisposable
    {
        public List<Vertex> Vertices { get; private set; }
        public List<uint> Indices { get; private set; }

        public Vector4 DefaultColor { get; set; } = Vector4.One;

        private uint vao, vbo, ebo;
        private GL gl;

        public unsafe Mesh(GL gl, List<Vertex> vertices, List<uint> indices)
        {
            this.gl = gl;
            Vertices = vertices;
            Indices = indices;

            SetupMesh();
        }

        private unsafe void SetupMesh()
        {
            vao = gl.GenVertexArray();
            vbo = gl.GenBuffer();
            ebo = gl.GenBuffer();

            gl.BindVertexArray(vao);
            gl.BindBuffer(BufferTargetARB.ArrayBuffer, vbo);
            fixed (void* data = CollectionsMarshal.AsSpan(Vertices))
            {
                gl.BufferData(BufferTargetARB.ArrayBuffer, (nuint)(Vertices.Count * sizeof(Vertex)), data, BufferUsageARB.StaticDraw);
            }
            gl.BindBuffer(BufferTargetARB.ElementArrayBuffer, ebo);
            fixed (void* data = CollectionsMarshal.AsSpan(Indices))
            {
                gl.BufferData(BufferTargetARB.ElementArrayBuffer, (nuint)(Indices.Count * sizeof(uint)), data, BufferUsageARB.StaticDraw);
            }

            // position
            gl.EnableVertexAttribArray(0);
            gl.VertexAttribPointer(0, 3, VertexAttribPointerType.Float, false, (uint)sizeof(Vertex), (void*)0);
            
            // normal vector
            gl.EnableVertexAttribArray(1);
            gl.VertexAttribPointer(1, 3, VertexAttribPointerType.Float, false, (uint)sizeof(Vertex), (void*)Marshal.OffsetOf<Vertex>(nameof(Vertex.Normal)));
            
            // texture coords
            gl.EnableVertexAttribArray(2);
            gl.VertexAttribPointer(2, 2, VertexAttribPointerType.Float, false, (uint)sizeof(Vertex), (void*)Marshal.OffsetOf<Vertex>(nameof(Vertex.TexCoords)));

            gl.BindVertexArray(0);
        }
        
        public unsafe void Draw(Shader shader)
        {
            int colorLoc = shader.GetUniformLocation("materialColor");
            if (colorLoc != -1)
            {
                gl.Uniform4(colorLoc, DefaultColor);
            }
            
            int hasTexLoc = shader.GetUniformLocation("uHasTexture");
            gl.Uniform1(hasTexLoc, 0);

            gl.BindVertexArray(vao);
            gl.DrawElements(PrimitiveType.Triangles, (uint)Indices.Count, DrawElementsType.UnsignedInt, (void*)0);
        }
         
        
        public void Dispose()
        {
            gl.DeleteVertexArray(vao);
            gl.DeleteBuffer(vbo);
            gl.DeleteBuffer(ebo);
        }
    }
}