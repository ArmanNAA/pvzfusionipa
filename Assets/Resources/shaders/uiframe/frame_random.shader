Shader "Shader Graphs/Frame_random"
{
	Properties {
		[NoScaleOffset] _MainTex ("MainTex", 2D) = "white" {}
		_Color ("Color", Vector) = (1,1,1,0)
		_Color2 ("Color2", Vector) = (0.1452474,0.3207547,0,0)
		_Offset ("Offset", Vector) = (-0.015,0.015,0,0)
		_Speed ("Speed", Float) = 0.2
		_Pow ("Pow", Float) = 3
		_UnscaleTime ("UnscaleTime", Float) = 0
		[NoScaleOffset] _SampleTexture2D_477f63ff6758460384899099f9a44d28_Texture_1_Texture2D ("Texture2D", 2D) = "white" {}
		[NoScaleOffset] _SampleTexture2D_1da60cf586754bdaaae753bb166007c7_Texture_1_Texture2D ("Texture2D", 2D) = "white" {}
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
            TEXTURE2D(_SampleTexture2D_477f63ff6758460384899099f9a44d28_Texture_1_Texture2D);
            SAMPLER(sampler_SampleTexture2D_477f63ff6758460384899099f9a44d28_Texture_1_Texture2D);
            TEXTURE2D(_SampleTexture2D_1da60cf586754bdaaae753bb166007c7_Texture_1_Texture2D);
            SAMPLER(sampler_SampleTexture2D_1da60cf586754bdaaae753bb166007c7_Texture_1_Texture2D);

            CBUFFER_START(UnityPerMaterial)
                half4 _Color;
                half4 _Color2;
                float4 _Offset;
                float _Speed;
                float _Pow;
                float _UnscaleTime;
            CBUFFER_END

            half4 EffectFragment(M10Varyings input) : SV_Target
            {
                float time = _Time.y * _Speed + _UnscaleTime;
                float2 weaveA = frac(input.uv * 1.24 + _Offset.xy + float2(1, 0.37) * time);
                float2 weaveB = frac(input.uv * 1.81 + _Offset.zw - _Offset.yx + float2(-0.42, 0.85) * time);
                half4 frame = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, input.uv);
                half4 ribbon = SAMPLE_TEXTURE2D(_SampleTexture2D_477f63ff6758460384899099f9a44d28_Texture_1_Texture2D, sampler_SampleTexture2D_477f63ff6758460384899099f9a44d28_Texture_1_Texture2D, weaveA);
                half4 grains = SAMPLE_TEXTURE2D(_SampleTexture2D_1da60cf586754bdaaae753bb166007c7_Texture_1_Texture2D, sampler_SampleTexture2D_1da60cf586754bdaaae753bb166007c7_Texture_1_Texture2D, weaveB);
                float pattern = saturate(ribbon.r * ribbon.a * 0.64 + grains.r * grains.a * 0.36);
                float glint = pow(pattern, max(0.15, _Pow));
                half4 tint = lerp(_Color2, _Color, glint);
                frame.rgb *= lerp(half3(0.45h, 0.45h, 0.45h), tint.rgb, 0.75 + saturate(tint.a) * 0.25);
                frame.rgb += tint.rgb * glint * glint * 0.32h;
                return frame * input.color;
            }
            ENDHLSL
        }
    }
    Fallback Off
}
