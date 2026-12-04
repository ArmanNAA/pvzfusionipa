Shader "Shader Graphs/SuperLight"
{
	Properties {
		[NoScaleOffset] _MainTex ("MainTex", 2D) = "white" {}
		[HDR] _Color ("Color", Vector) = (1,0.8151268,0.4481132,0)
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

			TEXTURE2D(_MainTex);
			SAMPLER(sampler_MainTex);

			CBUFFER_START(UnityPerMaterial)
			    float4 _Color;
			CBUFFER_END

			half4 EffectFragment(EffectVaryings input) : SV_Target
			{
				half4 beam = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, input.uv);
				float pulse = 0.89 + 0.11 * sin(_Time.y * 3.7);
				float coverage = beam.a * input.color.a;
				// The supplied light material has zero tint alpha. Alpha adds an extra pulse to the base emission.
				float emission = (1.0 + saturate(_Color.a) * 0.5) * pulse;
				return half4(beam.rgb * _Color.rgb * input.color.rgb * coverage * emission, coverage);
			}
			ENDHLSL
		}
	}
	Fallback Off
}
