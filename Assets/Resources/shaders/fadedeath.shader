Shader "Shader Graphs/FadeDeath"
{
	Properties {
		[NoScaleOffset] _MainTex ("MainTex", 2D) = "white" {}
		_Fade ("Fade", Range(0, 1)) = 0.4
		_Scale ("Scale", Float) = 5
		_Color ("Color", Vector) = (0.2941177,0.2138484,0.145098,0)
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
			    float _Fade;
			    float _Scale;
			    float4 _Color;
			CBUFFER_END

			half4 EffectFragment(EffectVaryings input) : SV_Target
			{
				half4 sprite = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, input.uv);
				float scale = max(abs(_Scale), 0.01);
				float noise = EffectNoise(input.uv * scale);
				float fade = saturate(_Fade);
				float transition = max(fwidth(noise), 0.014);
				float surface = smoothstep(fade - transition, fade + transition, noise);
				float edge = (1.0 - smoothstep(transition, transition + 0.065, noise - fade)) * surface;
				edge *= smoothstep(0.0, 0.04, fade);
				float ember = 0.80 + 0.20 * sin(_Time.y * 5.0 + noise * 10.0);
				float3 shade = lerp(sprite.rgb, _Color.rgb * ember, edge * (0.6 + 0.4 * saturate(_Color.a)));
				float visibility = fade <= 0.0 ? 1.0 : (fade >= 1.0 ? 0.0 : surface);
				return half4(shade * input.color.rgb, sprite.a * input.color.a * visibility);
			}
			ENDHLSL
		}
	}
	Fallback Off
}
