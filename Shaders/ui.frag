#version 330 core
in vec2 TexCoords;
out vec4 FragColor;

uniform sampler2D uTexture;
uniform vec4 uColor;

void main()
{
    if (uColor.a == 0.0)
    {
        FragColor = texture(uTexture, TexCoords);
        if (FragColor.a < 0.1) discard; 
    }
    else
    {
        FragColor = uColor;
    }
}