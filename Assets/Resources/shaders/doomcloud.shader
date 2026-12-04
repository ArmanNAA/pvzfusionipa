Shader "PVZ/DoomCloud"
{
    Properties
    {
        _BaseTex ("Base (Three Frames)", 2D) = "black" {}
        _CloudTex ("Cloud", 2D) = "black" {}
        _StemTex ("Stem", 2D) = "black" {}
        _DoomTex ("Doom", 2D) = "black" {}
        [HideInInspector] _MotionTex ("Vertex Motion And UV", 2D) = "black" {}
        [HideInInspector] _VertexColorTex ("Vertex Color", 2D) = "white" {}
        [HideInInspector] _FrameCount ("Frame Count", Float) = 121
        [HideInInspector] _SampleRate ("Sample Rate", Float) = 60
        [HideInInspector] _BakeMode ("Offscreen Composition", Float) = 0
        [HideInInspector] _BakeRect ("Composition Bounds", Vector) = (0,0,1,1)
        _Color ("Tint", Color) = (1,1,1,1)
        _EffectTime ("Preview Time", Float) = 0.5
        _Duration ("Duration", Float) = 2.3
        _CloudDelay ("White Fireball Lead-In", Float) = 0.25
        [HideInInspector] _FlashOpacity ("Fireball Opacity", Range(0,1)) = 1
        _DoomOpacity ("Doom Opacity", Range(0,1)) = 1
    }

    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Transparent" "Queue"="Transparent"
               "DisableBatching"="True" "IgnoreProjector"="True" "PreviewType"="Plane" }
        Cull Off
        ZWrite Off
        Blend One OneMinusSrcAlpha

        Pass
        {
            Name "DoomCloud"
            Tags { "LightMode"="SRPDefaultUnlit" }

            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            TEXTURE2D(_MotionTex); SAMPLER(sampler_MotionTex);
            TEXTURE2D(_VertexColorTex); SAMPLER(sampler_VertexColorTex);
            TEXTURE2D(_BaseTex); SAMPLER(sampler_BaseTex);
            TEXTURE2D(_CloudTex); SAMPLER(sampler_CloudTex);
            TEXTURE2D(_StemTex); SAMPLER(sampler_StemTex);
            TEXTURE2D(_DoomTex); SAMPLER(sampler_DoomTex);

            CBUFFER_START(UnityPerMaterial)
                float4 _MotionTex_TexelSize;
                float4 _BakeRect;
                half4 _Color;
                float _FrameCount;
                float _SampleRate;
                float _BakeMode;
                float _EffectTime;
                float _Duration;
                float _CloudDelay;
                half _FlashOpacity;
                half _DoomOpacity;
            CBUFFER_END

            struct Attributes
            {
                float2 animation : TEXCOORD1;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float2 uv : TEXCOORD0;
                nointerpolation float layer : TEXCOORD1;
                half4 tint : COLOR;
            };

            Varyings Vert(Attributes input)
            {
                float frame = clamp((_EffectTime - _CloudDelay) * _SampleRate, 0.0, _FrameCount - 1.0);
                float first = floor(frame);
                float next = min(first + 1, _FrameCount - 1);
                float2 sampleA = (float2(input.animation.x, first) + 0.5) * _MotionTex_TexelSize.xy;
                float2 sampleB = (float2(input.animation.x, next) + 0.5) * _MotionTex_TexelSize.xy;
                float4 motionA = SAMPLE_TEXTURE2D_LOD(_MotionTex, sampler_MotionTex, sampleA, 0);
                float2 motionB = SAMPLE_TEXTURE2D_LOD(_MotionTex, sampler_MotionTex, sampleB, 0).xy;
                float2 position = lerp(motionA.xy, motionB, frac(frame));

                Varyings output;
                if (_BakeMode > 0.5)
                {
                    float2 clip = (position - _BakeRect.xy) / _BakeRect.zw * 2.0 - 1.0;
                    #if UNITY_UV_STARTS_AT_TOP
                    clip.y = -clip.y;
                    #endif
                    output.positionCS = float4(clip, 0.0, 1.0);
                }
                else
                {
                    output.positionCS = TransformObjectToHClip(float3(position, 0.0));
                }
                output.uv = motionA.zw;
                output.layer = input.animation.y;
                half4 tintA = SAMPLE_TEXTURE2D_LOD(_VertexColorTex, sampler_VertexColorTex, sampleA, 0);
                half4 tintB = SAMPLE_TEXTURE2D_LOD(_VertexColorTex, sampler_VertexColorTex, sampleB, 0);
                output.tint = lerp(tintA, tintB, frac(frame)) * _Color;
                output.tint.a *= smoothstep(0.0, 0.025, _EffectTime);
                return output;
            }

            half4 Frag(Varyings input) : SV_Target
            {
                if (input.layer > 3.5)
                {
                    float growth = 1.0 - saturate(_EffectTime / 0.085);
                    float radius = lerp(0.045, 0.9, 1.0 - growth * growth * growth);
                    radius *= 1.0 + 0.1 * smoothstep(0.1, 0.3, _EffectTime);
                    float radial = length(input.uv * 2.0 - 1.0) / radius;
                    float core = 1.0 - smoothstep(0.39, 0.48, radial);
                    float halo = exp2(-7.0 * radial * radial) * (1.0 - smoothstep(0.8, 1.0, radial));
                    half flash = smoothstep(0.0, 0.012, _EffectTime)
                        * (1.0 - smoothstep(0.22, 0.43, _EffectTime)) * _FlashOpacity;
                    half3 light = 2.0 * core + halo * half3(1.15, 1.10, 1.02);
                    return half4(light * input.tint.rgb, saturate(core + halo * 0.4))
                        * (flash * input.tint.a);
                }

                half4 source;
                if (input.layer < 0.5)
                    source = SAMPLE_TEXTURE2D(_BaseTex, sampler_BaseTex, input.uv);
                else if (input.layer < 1.5)
                    source = SAMPLE_TEXTURE2D(_CloudTex, sampler_CloudTex, input.uv);
                else if (input.layer < 2.5)
                    source = SAMPLE_TEXTURE2D(_StemTex, sampler_StemTex, input.uv);
                else
                {
                    source = SAMPLE_TEXTURE2D(_DoomTex, sampler_DoomTex, input.uv);
                    source.a *= _DoomOpacity;
                }
                source *= input.tint;
                source.rgb *= source.a;
                return source;
            }
            ENDHLSL
        }
    }
}
