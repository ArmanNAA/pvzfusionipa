#ifndef PORT41_M12_DUAL_GRID_BLEND_INCLUDED
#define PORT41_M12_DUAL_GRID_BLEND_INCLUDED

#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

struct DualGridAttributes
{
    float4 positionOS : POSITION;
    float2 uv : TEXCOORD0;
    half4 color : COLOR;
};

struct DualGridVaryings
{
    float4 positionHCS : SV_POSITION;
    float2 uv : TEXCOORD0;
    half4 color : COLOR;
};

TEXTURE2D(_MainTex);
SAMPLER(sampler_MainTex);
TEXTURE2D(_Dirt);
SAMPLER(sampler_Dirt);
TEXTURE2D(_Texture2D);
SAMPLER(sampler_Texture2D);

CBUFFER_START(UnityPerMaterial)
    float4 _MainTex_ST;
    half4 _Color;
    #if defined(M12_DUAL_INNER) || defined(M12_DUAL_OUTER) || defined(M12_DUAL_DIAGONAL)
        float4 _CircleCenter;
        float _CircleRadius;
    #endif
    #if defined(M12_DUAL_DIAGONAL)
        float4 _CircleCenter2;
    #endif
    #if defined(M12_DUAL_X) || defined(M12_DUAL_Y)
        float _Line;
    #endif
    #if defined(M12_DUAL_X)
        float _Line_1;
    #endif
CBUFFER_END

DualGridVaryings DualGridVertex(DualGridAttributes input)
{
    DualGridVaryings output;
    output.positionHCS = TransformObjectToHClip(input.positionOS.xyz);
    output.uv = input.uv;
    output.color = input.color * _Color;
    return output;
}

float DualGridSignedEdge(float2 uv)
{
#if defined(M12_DUAL_INNER)
    return distance(uv, _CircleCenter.xy) - _CircleRadius;
#elif defined(M12_DUAL_OUTER)
    return _CircleRadius - distance(uv, _CircleCenter.xy);
#elif defined(M12_DUAL_DIAGONAL)
    return _CircleRadius - min(distance(uv, _CircleCenter.xy), distance(uv, _CircleCenter2.xy));
#elif defined(M12_DUAL_X)
    return lerp(_Line, _Line_1, uv.y) - uv.x;
#else
    return _Line - uv.y;
#endif
}

half4 DualGridFragment(DualGridVaryings input) : SV_Target
{
    float edge = DualGridSignedEdge(input.uv);
    float feather = max(fwidth(edge), 1e-4);
    half upperCoverage = smoothstep(-feather, feather, edge);
#if defined(M12_DUAL_INNER)
    upperCoverage = _CircleRadius <= 0.0 ? 1.0 : upperCoverage;
#elif defined(M12_DUAL_OUTER) || defined(M12_DUAL_DIAGONAL)
    upperCoverage = _CircleRadius <= 0.0 ? 0.0 : upperCoverage;
#endif
    half4 lower = SAMPLE_TEXTURE2D(_Dirt, sampler_Dirt, input.uv);
    half4 upper = SAMPLE_TEXTURE2D(_Texture2D, sampler_Texture2D, input.uv);
    lower.rgb *= lower.a;
    upper.rgb *= upper.a;
    half4 color = lerp(lower, upper, upperCoverage);
    half opacity = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, TRANSFORM_TEX(input.uv, _MainTex)).a * input.color.a;
    color.rgb *= input.color.rgb;
    return color * opacity;
}

#endif
