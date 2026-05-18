#version 330 core
out vec4 FragColor;

in vec2 TexCoords;

uniform sampler2D uTexture;
uniform vec2 uUVOffset;
uniform vec2 uUVScale;

void main() {
    vec2 animatedUV = TexCoords * uUVScale + uUVOffset;
    vec4 texColor = texture(uTexture, animatedUV);

    if (texColor.r < 0.1 && texColor.g < 0.1 && texColor.b < 0.1)
    {
        discard;
    }

    FragColor = texColor * 1.5;
}