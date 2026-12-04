Shader "Shader Graphs/StarOcean"
{
	Properties {
		[NoScaleOffset] _MainTex ("MainTex", 2D) = "white" {}
		_Speed ("Speed", Float) = 0.01
		_NoiseScale ("NoiseScale", Float) = 10
		[HDR] _Color ("Color", Vector) = (1,1,1,0)
		[HideInInspector] [NoScaleOffset] unity_Lightmaps ("unity_Lightmaps", 2DArray) = "" {}
		[HideInInspector] [NoScaleOffset] unity_LightmapsInd ("unity_LightmapsInd", 2DArray) = "" {}
		[HideInInspector] [NoScaleOffset] unity_ShadowMasks ("unity_ShadowMasks", 2DArray) = "" {}
	}

	SubShader
	{
		Tags { "RenderPipeline" = "UniversalPipeline" "Queue" = "Transparent" "RenderType" = "Transparent" "IgnoreProjector" = "True" }
		Cull Off
		ZWrite Off
		Blend SrcAlpha OneMinusSrcAlpha, One OneMinusSrcAlpha

		Pass
		{
			Name "UnlitEffect"
			Tags { "LightMode" = "SRPDefaultUnlit" }
			HLSLPROGRAM
			#pragma target 3.0
			#pragma vertex EffectVertex
			#pragma fragment EffectFragment

			#include "../M10Unlit.hlsl"

			TEXTURE2D(_MainTex);
			SAMPLER(sampler_MainTex);

			CBUFFER_START(UnityPerMaterial)
			    float _Speed;
			    float _NoiseScale;
			    float4 _Color;
			CBUFFER_END

			half4 EffectFragment(EffectVaryings input) : SV_Target
			{
				half4 mask = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, input.uv);
				float drift = _Time.y * _Speed;
				float2 space = input.uv * max(abs(_NoiseScale), 0.5) + float2(drift, -drift * 0.72);
				float nebula = EffectNoise(space) * 0.7 + EffectNoise(space * 2.17 + 12.0) * 0.3;
				float2 cells = space * 1.45;
				float3 starColor = lerp(float3(0.20, 0.39, 0.85), float3(0.74, 0.83, 1.0), nebula);
				float seed = EffectHash(floor(cells));
				float sparkle = (1.0 - smoothstep(0.025, 0.155, length(frac(cells) - 0.5))) * step(0.82, seed);
				sparkle *= 0.55 + 0.45 * sin(_Time.y * 4.0 + seed * 6.28319);
				float intensity = 0.30 + 0.65 * nebula + sparkle * (1.5 + saturate(_Color.a));
				return half4(mask.rgb * _Color.rgb * input.color.rgb * starColor * intensity,
				             mask.a * input.color.a);
			}
			ENDHLSL
		}
	}
	Fallback Off
}
