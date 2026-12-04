Shader "Shader Graphs/GrayFilter"
{
	Properties {
		[NoScaleOffset] _MainTex ("MainTex", 2D) = "white" {}
		_Color ("Color", Vector) = (0.6698113,0.6698113,0.6698113,1)
		_Light ("Light", Range(1, 2)) = 1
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
			    float4 _Color;
			    float _Light;
			CBUFFER_END

			half4 EffectFragment(EffectVaryings input) : SV_Target
			{
				half4 source = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, input.uv);
				float luminance = EffectLuminance(source.rgb);
				float3 gray = luminance * _Color.rgb * max(0.0, _Light);
				return half4(gray * input.color.rgb, source.a * input.color.a * saturate(_Color.a));
			}
			ENDHLSL
		}
	}
	Fallback Off
}
