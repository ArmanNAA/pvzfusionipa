Shader "Hidden/PVZ/DuoPlantOpacity"
{
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" }
        Cull Off
        ZWrite Off
        ZTest Always
        Blend SrcAlpha OneMinusSrcAlpha
        ColorMask RGB

        Pass
        {
            Name "DuoPlantOpacity"

            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            TEXTURE2D(_DuoBackground); SAMPLER(sampler_DuoBackground);
            CBUFFER_START(UnityPerMaterial)
                float4 _DuoRect;
            CBUFFER_END

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float2 uv : TEXCOORD0;
            };

            Varyings Vert(uint vertexId : SV_VertexID)
            {
                const float2 corners[6] =
                {
                    float2(0, 0), float2(0, 1), float2(1, 0),
                    float2(1, 0), float2(0, 1), float2(1, 1)
                };
                Varyings output;
                output.uv = lerp(_DuoRect.xy, _DuoRect.zw, corners[vertexId]);
                output.positionCS = float4(output.uv * 2.0 - 1.0, UNITY_NEAR_CLIP_VALUE, 1.0);
                #if UNITY_UV_STARTS_AT_TOP
                output.uv.y = 1.0 - output.uv.y;
                #endif
                return output;
            }

            half4 Frag(Varyings input) : SV_Target
            {
                return half4(SAMPLE_TEXTURE2D(_DuoBackground, sampler_DuoBackground, input.uv).rgb, 0.3);
            }
            ENDHLSL
        }
    }
}
