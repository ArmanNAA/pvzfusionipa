Shader "Shader Graphs/Frame_iridescent"
{
	Properties {
		[NoScaleOffset] _MainTex ("MainTex", 2D) = "white" {}
		_UnscaleTime ("UnscaleTime", Range(0, 1)) = 0.5
		[NoScaleOffset] _SampleTexture2D_a46147999012481b8ffd513a12878270_Texture_1_Texture2D ("Texture2D", 2D) = "white" {}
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
            TEXTURE2D(_SampleTexture2D_a46147999012481b8ffd513a12878270_Texture_1_Texture2D);
            SAMPLER(sampler_SampleTexture2D_a46147999012481b8ffd513a12878270_Texture_1_Texture2D);

            CBUFFER_START(UnityPerMaterial)
                float _UnscaleTime;
            CBUFFER_END

            half4 EffectFragment(M10Varyings input) : SV_Target
            {
                half4 frame = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, input.uv);
                float phase = frac(input.uv.x * 0.87 + input.uv.y * 0.64 + _UnscaleTime + _Time.y * 0.18);
                half4 spectrum = SAMPLE_TEXTURE2D(_SampleTexture2D_a46147999012481b8ffd513a12878270_Texture_1_Texture2D, sampler_SampleTexture2D_a46147999012481b8ffd513a12878270_Texture_1_Texture2D, frac(input.uv + float2(phase * 0.63, 0)));
                half3 hue = 0.57h + 0.43h * cos(TWO_PI * (phase + float3(0.0, 0.333, 0.667)));
                float sweep = 0.5 + 0.5 * sin(TWO_PI * (phase + input.uv.y * 0.31));
                half3 glow = lerp(hue, hue * spectrum.rgb, spectrum.a * 0.58h);
                frame.rgb *= 0.60h + glow * 0.79h;
                frame.rgb += glow * pow(saturate(sweep), 9.0) * 0.22h;
                return frame * input.color;
            }
            ENDHLSL
        }
    }
    Fallback Off
}
