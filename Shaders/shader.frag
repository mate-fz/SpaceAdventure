#version 330 core
out vec4 FragColor;

in vec3 Normal;
in vec3 FragPos;
in vec2 TexCoords;

uniform sampler2D uTexture0;
uniform vec4 materialColor;
uniform vec3 lightPos;
uniform vec3 lightColor;

uniform float uBrightnessBoost;

void main()
{
    float ambientStrength = 0.3;
    vec3 ambient = ambientStrength * lightColor;

    vec3 norm = normalize(Normal);
    vec3 lightDir = normalize(lightPos - FragPos);
    float diff = max(dot(norm, lightDir), 0.0);
    vec3 diffuse = diff * lightColor;

    vec3 baseColor = materialColor.rgb;

    FragColor = vec4(baseColor * (ambient + diffuse + uBrightnessBoost), materialColor.a);
}