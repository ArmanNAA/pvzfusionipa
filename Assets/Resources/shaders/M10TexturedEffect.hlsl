#ifndef M10_TEXTURED_EFFECT_INCLUDED
#define M10_TEXTURED_EFFECT_INCLUDED

#include "Packages/com.unity.render-pipelines.universal/Shaders/2D/Include/Core2D.hlsl"

struct M10Attributes
{
    float3 positionOS : POSITION;
    half4 color : COLOR;
    float2 uv : TEXCOORD0;
    UNITY_VERTEX_INPUT_INSTANCE_ID
};

struct M10Varyings
{
    float4 positionCS : SV_POSITION;
    half4 color : COLOR;
    float2 uv : TEXCOORD0;
    float2 localPosition : TEXCOORD1;
    UNITY_VERTEX_OUTPUT_STEREO
};

M10Varyings M10PlaceVertex(M10Attributes input, float3 positionOS)
{
    M10Varyings output = (M10Varyings)0;
    UNITY_SETUP_INSTANCE_ID(input);
    UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(output);
    output.color = input.color;
    #if defined(UNITY_INSTANCING_ENABLED)
        positionOS = UnityFlipSprite(positionOS, unity_SpriteFlip);
        output.color *= unity_SpriteColor;
    #endif
    output.positionCS = TransformObjectToHClip(positionOS);
    output.localPosition = positionOS.xy;
    output.uv = input.uv;
    return output;
}

M10Varyings M10Vertex(M10Attributes input)
{
    return M10PlaceVertex(input, input.positionOS);
}

#endif
