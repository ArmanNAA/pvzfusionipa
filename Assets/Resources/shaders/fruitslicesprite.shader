Shader "GodFruitNinja/SlicedSprite"
{
    Properties
    {
        [PerRendererData] _MainTex ("Sprite Texture", 2D) = "white" {}
        _Color ("Tint", Color) = (1,1,1,1)
        [HideInInspector] _RendererColor ("RendererColor", Color) = (1,1,1,1)
        [HideInInspector] _Flip ("Flip", Vector) = (1,1,1,1)
        [PerRendererData] _AlphaTex ("External Alpha", 2D) = "white" {}
        [PerRendererData] _EnableExternalAlpha ("Enable External Alpha", Float) = 0
        _CutNormal ("Cut Normal", Vector) = (0,1,0,0)
        _CutCenter ("Cut Center", Vector) = (0,0,0,0)
        _CutSide ("Cut Side", Float) = 1
    }

    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Transparent" "Queue"="Transparent"
               "CanUseSpriteAtlas"="True" "DisableBatching"="True" "IgnoreProjector"="True" }
        Cull Off
        ZWrite Off
        Blend One OneMinusSrcAlpha

        Pass
        {
            Name "SlicedSprite"
            Tags { "LightMode"="SRPDefaultUnlit" }

            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile _ ETC1_EXTERNAL_ALPHA
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            TEXTURE2D(_MainTex); SAMPLER(sampler_MainTex);
            TEXTURE2D(_AlphaTex); SAMPLER(sampler_AlphaTex);

            CBUFFER_START(UnityPerMaterial)
                half4 _Color;
                half4 _RendererColor;
                float4 _Flip;
                float4 _CutNormal;
                float4 _CutCenter;
                float _CutSide;
                half _EnableExternalAlpha;
            CBUFFER_END

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float2 uv : TEXCOORD0;
                float cutDistance : TEXCOORD1;
                half4 tint : COLOR;
            };

            Varyings Vert(float4 positionOS : POSITION, float2 uv : TEXCOORD0, half4 color : COLOR)
            {
                Varyings output;
                output.positionCS = TransformObjectToHClip(float3(positionOS.xy * _Flip.xy, positionOS.z));
                output.uv = uv;
                output.cutDistance = dot(positionOS.xy - _CutCenter.xy, _CutNormal.xy) * _CutSide;
                output.tint = color * _Color * _RendererColor;
                return output;
            }

            half4 Frag(Varyings input) : SV_Target
            {
                clip(input.cutDistance);
                half4 color = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, input.uv);
                #if ETC1_EXTERNAL_ALPHA
                color.a = lerp(color.a, SAMPLE_TEXTURE2D(_AlphaTex, sampler_AlphaTex, input.uv).r,
                    _EnableExternalAlpha);
                #endif
                color *= input.tint;
                color.rgb *= color.a;
                return color;
            }
            ENDHLSL
        }
    }
}
