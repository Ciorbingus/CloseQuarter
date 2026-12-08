#version 330 core

layout(location = 0) in vec3 aPos;
layout(location = 1) in vec2 aTexCoord;
layout(location = 2) in vec3 aNormal;
layout(location = 3) in ivec4 aBoneIds;
layout(location = 4) in vec4 aBoneWeights;

uniform mat4 uModel;
uniform mat4 uView;
uniform mat4 uProjection;
uniform mat4 uLightSpaceMatrix;
uniform mat4 uBones[128];

out vec3 FragPos;
out vec2 TexCoord;
out vec3 Normal;
out vec4 FragPosLightSpace;

void main()
{
    mat4 skinMatrix = mat4(1.0);
    float weightSum = aBoneWeights.x + aBoneWeights.y + aBoneWeights.z + aBoneWeights.w;

    if (weightSum > 0.0001)
    {
        skinMatrix =
            aBoneWeights.x * uBones[aBoneIds.x] +
            aBoneWeights.y * uBones[aBoneIds.y] +
            aBoneWeights.z * uBones[aBoneIds.z] +
            aBoneWeights.w * uBones[aBoneIds.w];
    }

    vec4 skinnedPos = skinMatrix * vec4(aPos, 1.0);
    vec3 skinnedNormal = mat3(skinMatrix) * aNormal;

    vec4 worldPos = uModel * skinnedPos;
    FragPos = worldPos.xyz;
    TexCoord = aTexCoord;

    Normal = normalize(mat3(transpose(inverse(uModel))) * skinnedNormal);
    FragPosLightSpace = uLightSpaceMatrix * worldPos;

    gl_Position = uProjection * uView * worldPos;
}