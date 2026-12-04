Shader "Shader Graphs/PortalFliter"
{
	Properties {
		[NoScaleOffset] _MainTex ("MainTex", 2D) = "white" {}
		_Float ("Float", Float) = 0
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
			    float _Float;
			CBUFFER_END

			half4 EffectFragment(EffectVaryings input) : SV_Target
			{
				float2 centered = input.uv - 0.5;
				float radius = length(centered);
				float edgeWeight = 1.0 - smoothstep(0.12, 0.54, radius);
				float strength = clamp(_Float, -1.0, 1.0);
				float angle = strength * edgeWeight * (1.9 + 0.35 * sin(_Time.y * 2.0 - radius * 18.0));
				float cosine = cos(angle);
				float sine = sin(angle);
				float2 warped = float2(cosine * centered.x - sine * centered.y,
				                        sine * centered.x + cosine * centered.y) + 0.5;
				float2 fringe = centered * (0.075 * strength * edgeWeight);
				half4 middle = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, saturate(warped));
				half red = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, saturate(warped + fringe)).r;
				half blue = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, saturate(warped - fringe)).b;
				return half4(red, middle.g, blue, middle.a) * input.color;
			}
			ENDHLSL
		}
	}
	Fallback Off
}
