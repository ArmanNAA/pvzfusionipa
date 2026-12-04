Shader "Shader Graphs/Yellow"
{
	Properties {
		[NoScaleOffset] _MainTex ("MainTex", 2D) = "white" {}
		_Brightness ("Brightness", Range(1, 4)) = 1
		_Transparent ("Transparent", Range(0, 1)) = 1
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

			#include "M10Unlit.hlsl"

			TEXTURE2D(_MainTex);
			SAMPLER(sampler_MainTex);

			CBUFFER_START(UnityPerMaterial)
			    float _Brightness;
			    float _Transparent;
			CBUFFER_END

			half4 EffectFragment(EffectVaryings input) : SV_Target
			{
				half4 sprite = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, input.uv);
				float luminance = EffectLuminance(sprite.rgb);
				float3 tint = lerp(float3(0.48, 0.23, 0.015), float3(1.0, 0.94, 0.32), luminance);
				return half4(tint * input.color.rgb * max(0.0, _Brightness),
				             sprite.a * input.color.a * saturate(_Transparent));
			}
			ENDHLSL
		}
	}
	Fallback Off
}
