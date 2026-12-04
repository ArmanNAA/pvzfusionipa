Shader "Shader Graphs/Water2"
{
	Properties {
		_Color ("Color", Vector) = (0,0.9254651,1,0)
		[NoScaleOffset] _MainTex ("MainTex", 2D) = "white" {}
		_Speed ("Speed", Float) = 0.05
		[NoScaleOffset] _SampleTexture2D_f56f8132b281426a993030a8cfd123dc_Texture_1_Texture2D ("Texture2D", 2D) = "white" {}
		[NoScaleOffset] _SampleTexture2D_1b055ddb945c4138b7edc0a3ed5291f0_Texture_1_Texture2D ("Texture2D", 2D) = "white" {}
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

            TEXTURE2D(_MainTex);
            SAMPLER(sampler_MainTex);
            TEXTURE2D(_SampleTexture2D_f56f8132b281426a993030a8cfd123dc_Texture_1_Texture2D);
            SAMPLER(sampler_SampleTexture2D_f56f8132b281426a993030a8cfd123dc_Texture_1_Texture2D);
            TEXTURE2D(_SampleTexture2D_1b055ddb945c4138b7edc0a3ed5291f0_Texture_1_Texture2D);
            SAMPLER(sampler_SampleTexture2D_1b055ddb945c4138b7edc0a3ed5291f0_Texture_1_Texture2D);

            CBUFFER_START(UnityPerMaterial)
                half4 _Color;
                float _Speed;
            CBUFFER_END

            half4 EffectFragment(M10Varyings input) : SV_Target
            {
                float drift = _Time.y * _Speed;
                float2 uv = input.uv;
                float2 flowA = frac(uv * 1.7 + drift * float2(1.0, 0.32));
                float2 flowB = frac(uv * 2.3 - drift * float2(0.42, 0.8));
                half4 rippleA = SAMPLE_TEXTURE2D(_SampleTexture2D_f56f8132b281426a993030a8cfd123dc_Texture_1_Texture2D, sampler_SampleTexture2D_f56f8132b281426a993030a8cfd123dc_Texture_1_Texture2D, flowA);
                half4 rippleB = SAMPLE_TEXTURE2D(_SampleTexture2D_1b055ddb945c4138b7edc0a3ed5291f0_Texture_1_Texture2D, sampler_SampleTexture2D_1b055ddb945c4138b7edc0a3ed5291f0_Texture_1_Texture2D, flowB);
                float wave = sin(uv.y * 19.0 + drift * 28.0) * cos(uv.x * 13.0 - drift * 33.0);
                float2 bend = float2(rippleA.r - rippleB.r + wave * 0.3, rippleA.g + rippleB.g - 1.0) * 0.013;

                half4 original = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, uv);
                half4 displaced = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, uv + bend);
                half3 base = lerp(original.rgb, displaced.rgb, displaced.a);
                half intensity = lerp(0.28h, 0.74h, saturate(_Color.a));
                half3 tint = base * lerp(half3(1, 1, 1), _Color.rgb, intensity);
                float crest = saturate((rippleA.r + rippleB.r) * 0.35 + wave * 0.18);
                tint += half3(0.42h, 0.77h, 0.92h) * pow(crest, 4.0) * 0.42;
                return half4(tint, original.a) * input.color;
            }
            ENDHLSL
        }
    }
    Fallback Off
}
