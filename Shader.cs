using System;
using System.IO;
using Silk.NET.OpenGL;

namespace SpaceAdventure
{
    public class Shader : IDisposable
    {
        private uint handle;
        private GL gl;

        public Shader(GL gl, string vertexPath, string fragmentPath)
        {
            this.gl = gl;

            string vertexSource = File.ReadAllText(vertexPath);
            string fragmentSource = File.ReadAllText(fragmentPath);

            // vertex compile
            uint vertexShader = gl.CreateShader(ShaderType.VertexShader);
            gl.ShaderSource(vertexShader, vertexSource);
            gl.CompileShader(vertexShader);
            CheckCompileErrors(vertexShader, "VERTEX");

            // fragment compile
            uint fragmentShader = gl.CreateShader(ShaderType.FragmentShader);
            gl.ShaderSource(fragmentShader, fragmentSource);
            gl.CompileShader(fragmentShader);
            CheckCompileErrors(fragmentShader, "FRAGMENT");

            // creating shader program and linking
            handle = gl.CreateProgram();
            gl.AttachShader(handle, vertexShader);
            gl.AttachShader(handle, fragmentShader);
            gl.LinkProgram(handle);
            CheckCompileErrors(handle, "PROGRAM");

            gl.DeleteShader(vertexShader);
            gl.DeleteShader(fragmentShader);
        }

        public void Use()
        {
            gl.UseProgram(handle);
        }

        public int GetUniformLocation(string name)
        {
            return gl.GetUniformLocation(handle, name);
        }

        private void CheckCompileErrors(uint shader, string type)
        {
            if (type != "PROGRAM")
            {
                gl.GetShader(shader, ShaderParameterName.CompileStatus, out int success);
                if (success == 0)
                {
                    string infoLog = gl.GetShaderInfoLog(shader);
                    Console.WriteLine($"ERROR::SHADER_COMPILATION_ERROR of type: {type}\n{infoLog}\n");
                }
            }
            else
            {
                gl.GetProgram(shader, ProgramPropertyARB.LinkStatus, out int success);
                if (success == 0)
                {
                    string infoLog = gl.GetProgramInfoLog(shader);
                    Console.WriteLine($"ERROR::PROGRAM_LINKING_ERROR of type: {type}\n{infoLog}\n");
                }
            }
        }

        public void Dispose()
        {
            gl.DeleteProgram(handle);
        }
    }
}