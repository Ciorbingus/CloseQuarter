#version 330 core

layout(location = 0) in vec3 aPos;
layout(location = 3) in ivec4 aBoneIds;
layout(location = 4) in vec4 aBoneWeights;

uniform mat4 uModel;
uniform mat4 uLightSpaceMatrix;
uniform mat4 uBones[128];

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

    gl_Position = uLightSpaceMatrix * uModel * skinMatrix * vec4(aPos, 1.0);
}