#version 330 core
in vec2 frag_texCoords;
out vec4 out_color;

uniform sampler2D uTexture0;

void main()
{
    out_color = texture(uTexture0, frag_texCoords);
}