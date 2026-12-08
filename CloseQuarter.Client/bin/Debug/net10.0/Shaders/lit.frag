#version 330 core
out vec4 FragColor;

in vec2 TexCoord;
in vec3 FragPos;
in vec3 Normal;
in vec4 FragPosLightSpace;

struct DirLight {
    vec3 direction;
    vec3 color;
    float ambient;
};

struct PointLight {
    vec3 position;
    vec3 color;
    float constant;
    float linear;
    float quadratic;
};

#define MAX_POINT_LIGHTS 8

uniform sampler2D uTexture;
uniform sampler2D uShadowMap;

uniform DirLight uDirLight;
uniform PointLight uPointLights[MAX_POINT_LIGHTS];
uniform int uPointLightCount;

uniform vec3 uViewPos;
uniform vec3 uColorTint;

float CalculateShadow(vec4 fragPosLightSpace, vec3 normal, vec3 lightDir)
{
    vec3 projCoords = fragPosLightSpace.xyz / fragPosLightSpace.w;
    projCoords = projCoords * 0.5 + 0.5;

    if (projCoords.z > 1.0)
        return 0.0;

    float currentDepth = projCoords.z;
    float bias = max(0.004 * (1.0 - dot(normal, lightDir)), 0.0008);

    float shadow = 0.0;
    vec2 texelSize = 1.0 / textureSize(uShadowMap, 0);
    for (int x = -1; x <= 1; ++x)
    {
        for (int y = -1; y <= 1; ++y)
        {
            float pcfDepth = texture(uShadowMap, projCoords.xy + vec2(x, y) * texelSize).r;
            shadow += currentDepth - bias > pcfDepth ? 1.0 : 0.0;
        }
    }
    return shadow / 9.0;
}

vec3 CalcDirLight(DirLight light, vec3 normal, vec3 viewDir, vec3 baseColor, float shadow)
{
    vec3 lightDir = normalize(light.direction);

    vec3 ambient = light.ambient * light.color;
    float diff = max(dot(normal, lightDir), 0.0);
    vec3 diffuse = diff * light.color;

    vec3 halfwayDir = normalize(lightDir + viewDir);
    float spec = pow(max(dot(normal, halfwayDir), 0.0), 32.0);
    vec3 specular = 0.15 * spec * light.color;

    return (ambient + (1.0 - shadow) * (diffuse + specular)) * baseColor;
}

vec3 CalcPointLight(PointLight light, vec3 normal, vec3 fragPos, vec3 viewDir, vec3 baseColor)
{
    vec3 lightVec = light.position - fragPos;
    float distance = length(lightVec);
    vec3 lightDir = lightVec / max(distance, 0.0001);

    float attenuation = 1.0 / (light.constant + light.linear * distance + light.quadratic * (distance * distance));

    float diff = max(dot(normal, lightDir), 0.0);
    vec3 diffuse = diff * light.color;

    vec3 halfwayDir = normalize(lightDir + viewDir);
    float spec = pow(max(dot(normal, halfwayDir), 0.0), 32.0);
    vec3 specular = 0.25 * spec * light.color;

    return (diffuse + specular) * attenuation * baseColor;
}

void main()
{
    vec4 texColor = texture(uTexture, TexCoord);
    if (texColor.a < 0.1)
        discard;

    vec3 baseColor = texColor.rgb * uColorTint;
    vec3 normal = normalize(Normal);
    vec3 viewDir = normalize(uViewPos - FragPos);

    float shadow = CalculateShadow(FragPosLightSpace, normal, normalize(uDirLight.direction));
    vec3 result = CalcDirLight(uDirLight, normal, viewDir, baseColor, shadow);

    for (int i = 0; i < uPointLightCount; i++)
    {
        result += CalcPointLight(uPointLights[i], normal, FragPos, viewDir, baseColor);
    }

    FragColor = vec4(result, texColor.a);
}