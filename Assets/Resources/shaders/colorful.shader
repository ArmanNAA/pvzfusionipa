Shader "Shader Graphs/Colorful"
{
	Properties {
		[NoScaleOffset] _MainTex ("MainTex", 2D) = "white" {}
		_Brightness ("Brightness", Range(1, 4)) = 1
		_Color ("Color", Vector) = (1,1,1,1)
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
			    float4 _Color;
			CBUFFER_END

			half4 EffectFragment(EffectVaryings input) : SV_Target
			{
				half4 sprite = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, input.uv);
				float phase = _Time.y * 0.18 + input.uv.x * 0.46 + input.uv.y * 0.30;
				float3 hue = lerp(float3(0.25, 0.25, 0.25), EffectRainbow(phase), 0.75);
				float luminance = EffectLuminance(sprite.rgb);
				float3 shaded = lerp(sprite.rgb, hue * luminance * 1.45, 0.76);
				return half4(shaded * _Color.rgb * input.color.rgb * max(0.0, _Brightness),
				             sprite.a * _Color.a * input.color.a);
			}
			ENDHLSL
		}
	}
	Fallback Off
}
