Shader "GardenTerrain/Animated Pool Surface"
{
	Properties {
		[PerRendererData] _MainTex ("Sprite Texture", 2D) = "white" {}
		[PerRendererData] _WaterMask ("Water Interior Mask", 2D) = "black" {}
		_WaterPattern ("Painted Water Ripples", 2D) = "gray" {}
		_WaterSpeed ("Water Speed", Range(0, 3)) = 1
		_WaterScale ("Water Pattern Scale", Range(0.05, 1)) = 0.28
		_WaterStrength ("Moving Water Blend", Range(0, 1)) = 0.88
		_RippleStrength ("Ripple Distortion", Range(0, 0.05)) = 0.016
		_ShimmerStrength ("Soft Glints", Range(0, 0.1)) = 0.024
		[HideInInspector] _PreviewTime ("Time Override (-1 = game time)", Float) = -1
		[HideInInspector] _Color ("Tint", Vector) = (1,1,1,1)
		[HideInInspector] _RendererColor ("RendererColor", Vector) = (1,1,1,1)
		[HideInInspector] _Flip ("Flip", Vector) = (1,1,1,1)
		[HideInInspector] PixelSnap ("Pixel snap", Float) = 0
		[HideInInspector] _AlphaTex ("External Alpha", 2D) = "white" {}
		[HideInInspector] _EnableExternalAlpha ("Enable External Alpha", Float) = 0
	}

    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "Queue"="Transparent" "RenderType"="Transparent" "CanUseSpriteAtlas"="True" }
        Cull Off
        ZWrite Off
        Blend SrcAlpha OneMinusSrcAlpha, One OneMinusSrcAlpha

        Pass
        {
            Name "Effect"

            HLSLPROGRAM
            #pragma target 3.0
            #pragma vertex EffectVertex
            #pragma fragment EffectFragment
            #pragma multi_compile_instancing
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.core/ShaderLibrary/GlobalSamplers.hlsl"
            #include "Assets/Resources/shaders/M10TexturedEffect.hlsl"

            TEXTURE2D(_MainTex);
            SAMPLER(sampler_MainTex);
            TEXTURE2D(_WaterMask);
            SAMPLER(sampler_WaterMask);
            TEXTURE2D(_WaterPattern);

            TEXTURE2D(_AlphaTex);
            SAMPLER(sampler_AlphaTex);

            CBUFFER_START(UnityPerMaterial)
                float4 _MainTex_ST;
                float4 _WaterMask_ST;
                float4 _WaterPattern_ST;
                float4 _AlphaTex_ST;
                half4 _Color;
                half4 _RendererColor;
                float4 _Flip;
                float _WaterSpeed;
                float _WaterScale;
                float _WaterStrength;
                float _RippleStrength;
                float _ShimmerStrength;
                float _PreviewTime;
                float PixelSnap;
                float _EnableExternalAlpha;
            CBUFFER_END

            struct PoolVaryings
            {
                float4 positionCS : SV_POSITION;
                half4 color : COLOR;
                float2 uv : TEXCOORD0;
                float2 worldPosition : TEXCOORD1;
                UNITY_VERTEX_OUTPUT_STEREO
            };

            PoolVaryings EffectVertex(M10Attributes input)
            {
                float3 positionOS = input.positionOS;
                #if !defined(UNITY_INSTANCING_ENABLED)
                    positionOS.xy *= _Flip.xy;
                #endif
                PoolVaryings output = (PoolVaryings)0;
                UNITY_SETUP_INSTANCE_ID(input);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(output);
                output.color = input.color * _Color * _RendererColor;
                #if defined(UNITY_INSTANCING_ENABLED)
                    positionOS = UnityFlipSprite(positionOS, unity_SpriteFlip);
                    output.color *= unity_SpriteColor;
                #endif
                output.positionCS = TransformObjectToHClip(positionOS);
                output.uv = input.uv;
                output.worldPosition = TransformObjectToWorld(positionOS).xy;
                if (PixelSnap > 0.5 && output.positionCS.w > 0.0001)
                {
                    float2 resolution = max(_ScaledScreenParams.xy, float2(1.0, 1.0));
                    float2 pixel = (output.positionCS.xy / output.positionCS.w * 0.5 + 0.5) * resolution;
                    output.positionCS.xy = ((floor(pixel + 0.5) / resolution) * 2.0 - 1.0) * output.positionCS.w;
                }
                return output;
            }


            half4 EffectFragment(PoolVaryings input) : SV_Target
            {
                float phase = (_PreviewTime >= 0.0 ? _PreviewTime : _Time.y) * _WaterSpeed;
                float2 uv = TRANSFORM_TEX(input.uv, _MainTex);
                float2 maskUV = TRANSFORM_TEX(input.uv, _WaterMask);
                half4 terrain = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, uv);
                half4 mask = SAMPLE_TEXTURE2D(_WaterMask, sampler_WaterMask, maskUV);
                // _MainTex and _WaterMask are packed sprite atlases. A distorted UV can
                // cross their small tile rectangles and sample unrelated terrain art.
                // Displace only the standalone ripple texture, in world coordinates so
                // its phase continues across render tiles and tilemap chunks.
                float2 p = input.worldPosition;
                float3 flow = float3(sin(p.y * 2.2 + phase * 1.65),
                                     cos(p.x * 3.1 - phase * 1.4),
                                     sin((p.x + p.y) * 3.3 - phase * 1.2));
                float water = saturate(mask.r * mask.a);
                float2 scaledWorld = p * 0.14;
                float2 basePattern = TRANSFORM_TEX(scaledWorld, _WaterPattern) / max(_WaterScale, 0.05);
                float2 distortion = flow.xy * _RippleStrength;
                half4 smallRipples = SAMPLE_TEXTURE2D(_WaterPattern, sampler_LinearRepeat,
                    basePattern + float2(0.11, 0.052) * phase + distortion);
                half4 largeRipples = SAMPLE_TEXTURE2D(_WaterPattern, sampler_LinearRepeat,
                    basePattern * 0.68 + float2(-0.054, 0.08) * phase - distortion);
                half3 pattern = (smallRipples.rgb - 0.5h) * 0.24h + (largeRipples.rgb - 0.5h) * 0.13h;
                float glint = pow(saturate(0.5 + flow.z * 0.5), 8.0) * _ShimmerStrength;
                half3 color = terrain.rgb + (pattern + glint) * water * _WaterStrength;
                half separateAlpha = SAMPLE_TEXTURE2D(_AlphaTex, sampler_AlphaTex, TRANSFORM_TEX(input.uv, _AlphaTex)).r;
                return half4(color, lerp(terrain.a, separateAlpha, saturate(_EnableExternalAlpha))) * input.color;
            }
            ENDHLSL
        }
    }
    Fallback Off
}
