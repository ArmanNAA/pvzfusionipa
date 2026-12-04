Shader "Shader Graphs/Shield"
{
	Properties {
		_Density ("Density", Vector) = (16,16,0,0)
		_width ("width", Range(0, 1)) = 0.9
		[NoScaleOffset] _MainTex ("MainTex", 2D) = "white" {}
		[HDR] _Color ("Color", Vector) = (0,0,0,0)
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
			    float4 _Density;
			    float _width;
			    float4 _Color;
			CBUFFER_END

			half4 EffectFragment(EffectVaryings input) : SV_Target
			{
				half4 mask = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, input.uv);
				float2 cells = input.uv * max(abs(_Density.xy), 1.0) + _Density.zw;
				float2 edgeDistance = abs(frac(cells) - 0.5);
				float cellEdge = max(edgeDistance.x, edgeDistance.y);
				float interior = saturate(_width) * 0.5;
				float antialias = clamp(fwidth(cellEdge), 0.001, 0.1);
				float grid = smoothstep(interior - antialias, interior + antialias, cellEdge);
				float scan = pow(saturate(0.5 + 0.5 * sin(input.uv.y * 19.0 - _Time.y * 3.0)), 5.0);
				float energy = (0.2 + 0.8 * grid) * (0.65 + 0.35 * scan);
				float coverage = mask.a * input.color.a * saturate(_Color.a) * (0.20 + 0.65 * grid);
				return half4(_Color.rgb * mask.rgb * input.color.rgb * energy, coverage);
			}
			ENDHLSL
		}
	}
	Fallback Off
}
