#ifndef PORT41_M10_UNLIT_INCLUDED
#define PORT41_M10_UNLIT_INCLUDED

#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

struct EffectAttributes
{
    float3 positionOS : POSITION;
    half4 color : COLOR;
    float2 uv : TEXCOORD0;
};

struct EffectVaryings
{
    float4 positionCS : SV_POSITION;
    half4 color : COLOR;
    float2 uv : TEXCOORD0;
};

EffectVaryings EffectVertex(EffectAttributes input)
{
    EffectVaryings output;
    output.positionCS = TransformObjectToHClip(input.positionOS);
    output.color = input.color;
    output.uv = input.uv;
    return output;
}

float EffectLuminance(float3 rgb)
{
    return dot(rgb, float3(0.2126, 0.7152, 0.0722));
}

float EffectHash(float2 coordinate)
{
    float3 p = frac(float3(coordinate.xyx) * 0.1031);
    p += dot(p, p.yzx + 33.33);
    return frac((p.x + p.y) * p.z);
}

float EffectNoise(float2 coordinate)
{
    float2 cell = floor(coordinate);
    float2 weight = frac(coordinate);
    weight = weight * weight * (3.0 - 2.0 * weight);
    float bottom = lerp(EffectHash(cell), EffectHash(cell + float2(1.0, 0.0)), weight.x);
    float top = lerp(EffectHash(cell + float2(0.0, 1.0)), EffectHash(cell + 1.0), weight.x);
    return lerp(bottom, top, weight.y);
}

float3 EffectRainbow(float phase)
{
    float3 hue = abs(frac(phase + float3(0.0, 0.666667, 0.333333)) * 6.0 - 3.0);
    return saturate(hue - 1.0);
}

#endif
