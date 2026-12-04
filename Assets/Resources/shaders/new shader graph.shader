Shader "Shader Graphs/New Shader Graph"
{
	Properties {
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

			#include "M10Unlit.hlsl"

			CBUFFER_START(UnityPerMaterial)
			    float _Float;
			CBUFFER_END

			half4 EffectFragment(EffectVaryings input) : SV_Target
			{
				// A tunable luminous field for meshes whose material has no texture inputs.
				float strength = saturate(abs(_Float));
				float2 centered = input.uv - 0.5;
				float radius = length(centered);
				float edge = 1.0 - smoothstep(0.12, 0.5, radius);
				float ring = 0.70 + 0.30 * sin(radius * 22.0 - _Time.y * 2.5 + _Float);
				float3 accent = lerp(float3(0.30, 0.84, 1.0), float3(1.0, 0.55, 0.22), step(0.0, _Float));
				float coverage = edge * ring * strength * input.color.a;
				return half4(input.color.rgb * accent, coverage);
			}
			ENDHLSL
		}
	}
	Fallback Off
}
