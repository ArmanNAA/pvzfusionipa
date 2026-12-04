Shader "Shader Graphs/MixTex"
{
	Properties {
		[NoScaleOffset] _Upper ("Upper", 2D) = "white" {}
		[NoScaleOffset] _Lower ("Lower", 2D) = "white" {}
		_CrossLength ("CrossLength", Range(0.1, 0.5)) = 0.1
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

            TEXTURE2D(_Upper);
            SAMPLER(sampler_Upper);
            TEXTURE2D(_Lower);
            SAMPLER(sampler_Lower);

            CBUFFER_START(UnityPerMaterial)
                float _CrossLength;
            CBUFFER_END

            half4 EffectFragment(M10Varyings input) : SV_Target
            {
                half4 lower = SAMPLE_TEXTURE2D(_Lower, sampler_Lower, input.uv);
                half4 upper = SAMPLE_TEXTURE2D(_Upper, sampler_Upper, input.uv);
                float width = max(0.001, _CrossLength) * 0.5;
                float center = 0.5 + sin(_Time.y * 0.23) * min(width * 0.15, 0.014);
                float transition = smoothstep(center - width, center + width, input.uv.y);
                // Interpolate with alpha weights so the transition cannot introduce a dark fringe.
                half opacity = lerp(lower.a, upper.a, transition);
                half3 color = lerp(lower.rgb * lower.a, upper.rgb * upper.a, transition) / max(opacity, 0.001h);
                return half4(color, opacity) * input.color;
            }
            ENDHLSL
        }
    }
    Fallback Off
}
