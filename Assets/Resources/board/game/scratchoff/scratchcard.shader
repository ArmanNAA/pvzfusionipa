Shader "Shader Graphs/ScratchCard"
{
	Properties {
		[NoScaleOffset] _PresentTex ("PresentTex", 2D) = "white" {}
		[NoScaleOffset] _MaskTex ("MaskTex", 2D) = "white" {}
        [HideInInspector] _MaskUsesRawUV ("Use cell UV for runtime mask", Float) = 0
        [HideInInspector] _PresentUVRect ("Present UV rect", Vector) = (1,1,0,0)
		_Color ("Color", Vector) = (0.4622642,0.4622642,0.4622642,0)
		[NoScaleOffset] _MainTex ("MainTex", 2D) = "white" {}
		_Tiling ("Tiling", Vector) = (1,1,0,0)
		_Offset ("Offset", Vector) = (0,0,0,0)
		[HideInInspector] [NoScaleOffset] unity_Lightmaps ("unity_Lightmaps", 2DArray) = "" {}
		[HideInInspector] [NoScaleOffset] unity_LightmapsInd ("unity_LightmapsInd", 2DArray) = "" {}
		[HideInInspector] [NoScaleOffset] unity_ShadowMasks ("unity_ShadowMasks", 2DArray) = "" {}
	}

    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "Queue"="Transparent" "RenderType"="Transparent" "CanUseSpriteAtlas"="True" }
        Cull Off
        ZWrite Off
        Blend SrcAlpha OneMinusSrcAlpha, One OneMinusSrcAlpha
        ZTest [unity_GUIZTestMode]

        Pass
        {
            Name "Effect"

            HLSLPROGRAM
            #pragma target 3.0
            #pragma vertex M10Vertex
            #pragma fragment EffectFragment
            #pragma multi_compile_instancing
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Assets/Resources/shaders/M10TexturedEffect.hlsl"

            TEXTURE2D(_MainTex);
            SAMPLER(sampler_MainTex);
            TEXTURE2D(_PresentTex);
            SAMPLER(sampler_PresentTex);
            TEXTURE2D(_MaskTex);
            SAMPLER(sampler_MaskTex);

            CBUFFER_START(UnityPerMaterial)
                half4 _Color;
                float4 _Tiling;
                float4 _Offset;
                float4 _PresentUVRect;
                float _MaskUsesRawUV;
            CBUFFER_END

            half4 EffectFragment(M10Varyings input) : SV_Target
            {
                float2 surfaceUV = input.uv * _Tiling.xy + _Offset.xy;
                half4 coating = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, surfaceUV);
                float2 presentUV = input.uv * _PresentUVRect.xy + _PresentUVRect.zw;
                float2 maskUV = lerp(surfaceUV, input.uv, _MaskUsesRawUV);
                half4 present = SAMPLE_TEXTURE2D(_PresentTex, sampler_PresentTex, presentUV);
                half4 mask = SAMPLE_TEXTURE2D(_MaskTex, sampler_MaskTex, maskUV);
                // The mask begins white. Erased pixels reveal the underlying present.
                half covered = saturate(mask.r * mask.a);
                half opacity = lerp(present.a, coating.a, covered);
                half3 coatColor = lerp(coating.rgb, _Color.rgb * coating.rgb, lerp(0.75h, 1.0h, saturate(_Color.a)));
                half3 color = lerp(present.rgb * present.a, coatColor * coating.a, covered) / max(opacity, 0.001h);
                clip(opacity * input.color.a - 0.001h);
                return half4(color, opacity) * input.color;
            }
            ENDHLSL
        }
    }
    Fallback Off
}
