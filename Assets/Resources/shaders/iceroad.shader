Shader "Shader Graphs/IceRoad"
{
	Properties {
		[NoScaleOffset] _SampleTexture2D_f660c623a22947bcb2bd88dd3080e8fb_Texture_1_Texture2D ("Texture2D", 2D) = "white" {}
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

            TEXTURE2D(_SampleTexture2D_f660c623a22947bcb2bd88dd3080e8fb_Texture_1_Texture2D);
            SAMPLER(sampler_SampleTexture2D_f660c623a22947bcb2bd88dd3080e8fb_Texture_1_Texture2D);

            half4 EffectFragment(M10Varyings input) : SV_Target
            {
                half4 ice = SAMPLE_TEXTURE2D(_SampleTexture2D_f660c623a22947bcb2bd88dd3080e8fb_Texture_1_Texture2D, sampler_SampleTexture2D_f660c623a22947bcb2bd88dd3080e8fb_Texture_1_Texture2D, input.uv);
                float band = frac(input.uv.x * 1.65 + input.uv.y * 0.32 - _Time.y * 0.32);
                float gleam = smoothstep(0.73, 0.92, band) * (1.0 - smoothstep(0.92, 0.99, band));
                float laneInterior = sin(PI * saturate(input.uv.y));
                ice.rgb += half3(0.45, 0.74, 0.95) * gleam * laneInterior * 0.24;
                return ice * input.color;
            }
            ENDHLSL
        }
    }
    Fallback Off
}
