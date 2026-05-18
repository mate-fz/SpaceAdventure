using Silk.NET.OpenGL;
using StbImageSharp;
using System.IO;

namespace SpaceAdventure
{
    public class Texture : IDisposable
    {
        private uint handle;

        private GL gl;

        public unsafe Texture(GL gl, string path)
        {
            this.gl = gl;

            StbImage.stbi_set_flip_vertically_on_load(1);

            handle = gl.GenTexture();
            gl.BindTexture(TextureTarget.Texture2D, handle);
            
            using (var stream = File.OpenRead(path))
            {
                ImageResult image = ImageResult.FromStream(stream, ColorComponents.RedGreenBlueAlpha);

                fixed (byte* ptr = image.Data)
                {
                    gl.TexImage2D(TextureTarget.Texture2D, 0, InternalFormat.Rgba, (uint)image.Width, (uint)image.Height, 0, PixelFormat.Rgba, PixelType.UnsignedByte, ptr);
                }
            }

            gl.TexParameter(TextureTarget.Texture2D, TextureParameterName.TextureWrapS, (int)GLEnum.Repeat);
            gl.TexParameter(TextureTarget.Texture2D, TextureParameterName.TextureWrapT, (int)GLEnum.Repeat);
            gl.TexParameter(TextureTarget.Texture2D, TextureParameterName.TextureMinFilter, (int)GLEnum.Linear);
            gl.TexParameter(TextureTarget.Texture2D, TextureParameterName.TextureMagFilter, (int)GLEnum.Linear);

            gl.GenerateMipmap(TextureTarget.Texture2D);
        }

        public void Bind(TextureUnit unit = TextureUnit.Texture0)
        {
            gl.ActiveTexture(unit);
            gl.BindTexture(TextureTarget.Texture2D, handle);
        }

        public static unsafe uint LoadCubemap(GL gl, string[] faces)
        {
            uint textureID = gl.GenTexture();
            gl.BindTexture(TextureTarget.TextureCubeMap, textureID);

            StbImage.stbi_set_flip_vertically_on_load(0);

            for (int i = 0; i < faces.Length; i++)
            {
                using (var stream = File.OpenRead(faces[i]))
                {
                    ImageResult image = ImageResult.FromStream(stream, ColorComponents.RedGreenBlueAlpha);
                    fixed (byte* ptr = image.Data)
                    {
                        var target = (TextureTarget)((int)TextureTarget.TextureCubeMapPositiveX + i);
            
                        gl.TexImage2D(target, 0, InternalFormat.Rgba, (uint)image.Width, (uint)image.Height, 0, PixelFormat.Rgba, PixelType.UnsignedByte, ptr);
                    }
                }
            }

            gl.TexParameter(TextureTarget.TextureCubeMap, TextureParameterName.TextureMinFilter, (int)GLEnum.Linear);
            gl.TexParameter(TextureTarget.TextureCubeMap, TextureParameterName.TextureMagFilter, (int)GLEnum.Linear);
            
            // no lines on edges
            gl.TexParameter(TextureTarget.TextureCubeMap, TextureParameterName.TextureWrapS, (int)GLEnum.ClampToEdge);
            gl.TexParameter(TextureTarget.TextureCubeMap, TextureParameterName.TextureWrapT, (int)GLEnum.ClampToEdge);
            gl.TexParameter(TextureTarget.TextureCubeMap, TextureParameterName.TextureWrapR, (int)GLEnum.ClampToEdge);

            return textureID;
        }

        public static unsafe uint Load(GL gl, string path)
        {
            uint handle = gl.GenTexture();
            gl.BindTexture(TextureTarget.Texture2D, handle);

            StbImage.stbi_set_flip_vertically_on_load(1);

            using (var stream = File.OpenRead(path))
            {
                ImageResult image = ImageResult.FromStream(stream, ColorComponents.RedGreenBlueAlpha);

                fixed (byte* ptr = image.Data)
                {
                    gl.TexImage2D(TextureTarget.Texture2D, 0, InternalFormat.Rgba, (uint)image.Width, (uint)image.Height, 0, PixelFormat.Rgba, PixelType.UnsignedByte, ptr);
                }
            }

            gl.TexParameter(TextureTarget.Texture2D, TextureParameterName.TextureWrapS, (int)GLEnum.Repeat);
            gl.TexParameter(TextureTarget.Texture2D, TextureParameterName.TextureWrapT, (int)GLEnum.Repeat);
            gl.TexParameter(TextureTarget.Texture2D, TextureParameterName.TextureMinFilter, (int)GLEnum.LinearMipmapLinear);
            gl.TexParameter(TextureTarget.Texture2D, TextureParameterName.TextureMagFilter, (int)GLEnum.Linear);

            gl.GenerateMipmap(TextureTarget.Texture2D);

            return handle;
        }

        public void Dispose()
        {
            gl.DeleteTexture(handle);
        }
    }
}