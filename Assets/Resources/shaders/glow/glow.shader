Shader "Shader Graphs/Glow"
{
	Properties {
		[NoScaleOffset] _Texture2DAsset_e3cd6f79cf374adba1c002517428a6e7_Out_0_Texture2D ("Texture2D", 2D) = "white" {}
		[HideInInspector] [NoScaleOffset] unity_Lightmaps ("unity_Lightmaps", 2DArray) = "" {}
		[HideInInspector] [NoScaleOffset] unity_LightmapsInd ("unity_LightmapsInd", 2DArray) = "" {}
		[HideInInspector] [NoScaleOffset] unity_ShadowMasks ("unity_ShadowMasks", 2DArray) = "" {}
	}

	SubShader
	{
		Tags { "RenderPipeline" = "UniversalPipeline" "Queue" = "Transparent" "RenderType" = "Transparent" "IgnoreProjector" = "True" }
		Cull Off
		ZWrite Off
		Blend One One, Zero One

		Pass
		{
			Name "UnlitEffect"
			Tags { "LightMode" = "SRPDefaultUnlit" }
			HLSLPROGRAM
			#pragma target 3.0
			#pragma vertex EffectVertex
			#pragma fragment EffectFragment

			#include "../M10Unlit.hlsl"

			TEXTURE2D(_Texture2DAsset_e3cd6f79cf374adba1c002517428a6e7_Out_0_Texture2D);
			SAMPLER(sampler_Texture2DAsset_e3cd6f79cf374adba1c002517428a6e7_Out_0_Texture2D);

			half4 EffectFragment(EffectVaryings input) : SV_Target
			{
				half4 mask = SAMPLE_TEXTURE2D(_Texture2DAsset_e3cd6f79cf374adba1c002517428a6e7_Out_0_Texture2D, sampler_Texture2DAsset_e3cd6f79cf374adba1c002517428a6e7_Out_0_Texture2D, input.uv);
				float2 centered = input.uv - 0.5;
				float halo = 1.0 - smoothstep(0.02, 0.5, length(centered));
				float pulse = 0.87 + 0.13 * sin(_Time.y * 3.1);
				float coverage = mask.a * input.color.a * halo;
				return half4(mask.rgb * input.color.rgb * coverage * pulse, coverage);
			}
			ENDHLSL
		}
	}
	Fallback Off
}
