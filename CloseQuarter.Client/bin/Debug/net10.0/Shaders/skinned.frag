#version 330 core

struct DirLight
{
    vec3 direction;
    vec3 color;
    float ambient;
};

struct PointLight
{
    vec3 position;
    vec3 color;
    float constant;
    float linear;
    float quadratic;
};

#define MAX_POINT_LIGHTS 8

in vec3 FragPos;
in vec2 TexCoord;
in vec3 Normal;
in vec4 FragPosLightSpace;

out vec4 FragColor;

uniform sampler2D uTexture;
uniform sampler2D uShadowMap;
uniform vec3 uColorTint;
uniform vec3 uViewPos;

uniform DirLight uDirLight;
uniform PointLight uPointLights[MAX_POINT_LIGHTS];
uniform int uPointLightCount;

float CalculateShadow(vec4 fragPosLightSpace, vec3 normal, vec3 lightDir)
{
    vec3 projCoords = fragPosLightSpace.xyz / fragPosLightSpace.w;
    projCoords = projCoords * 0.5 + 0.5;

    if (projCoords.z > 1.0)
        return 0.0;

    float closestDepth = texture(uShadowMap, projCoords.xy).r;
    float currentDepth = projCoords.z;

    float bias = max(0.004 * (1.0 - dot(normal, lightDir)), 0.0005);
    float shadow = 0.0;
    vec2 texelSize = 1.0 / textureSize(uShadowMap, 0);

    for (int x = -1; x <= 1; ++x)
    {
        for (int y = -1; y <= 1; ++y)
        {
            float pcfDepth = texture(uShadowMap, projCoords.xy + vec2(x, y) * texelSize).r;
            shadow += (currentDepth - bias > pcfDepth) ? 1.0 : 0.0;
        }
    }

    return shadow / 9.0;
}

void main()
{
    vec4 texColor = texture(uTexture, TexCoord);
    vec3 albedo = texColor.rgb * uColorTint;

    vec3 norm = normalize(Normal);
    vec3 viewDir = normalize(uViewPos - FragPos);

    vec3 lightDir = normalize(uDirLight.direction);
    float diff = max(dot(norm, lightDir), 0.0);
    float shadow = CalculateShadow(FragPosLightSpace, norm, lightDir);

    vec3 ambient = uDirLight.ambient * albedo;
    vec3 diffuse = (1.0 - shadow) * diff * uDirLight.color * albedo;

    vec3 result = ambient + diffuse;

    int count = min(uPointLightCount, MAX_POINT_LIGHTS);
    for (int i = 0; i < count; ++i)
    {
        vec3 toLight = uPointLights[i].position - FragPos;
        float dist = length(toLight);
        vec3 pDir = dist > 0.0001 ? (toLight / dist) : vec3(0.0, 1.0, 0.0);

        float pDiff = max(dot(norm, pDir), 0.0);
        float attenuation = 1.0 / (uPointLights[i].constant +
                                   uPointLights[i].linear * dist +
                                   uPointLights[i].quadratic * (dist * dist));

        result += pDiff * uPointLights[i].color * albedo * attenuation;
    }

    FragColor = vec4(result, texColor.a);
}