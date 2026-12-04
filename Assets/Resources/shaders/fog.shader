Shader "Shader Graphs/Fog"
{
	Properties {
		[NoScaleOffset] _MainTex ("MainTex", 2D) = "white" {}
		[NoScaleOffset] _SampleTexture2D_d5518bb61b344eabaee5e737a296a724_Texture_1_Texture2D ("Texture2D", 2D) = "white" {}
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
            TEXTURE2D(_SampleTexture2D_d5518bb61b344eabaee5e737a296a724_Texture_1_Texture2D);
            SAMPLER(sampler_SampleTexture2D_d5518bb61b344eabaee5e737a296a724_Texture_1_Texture2D);

            half4 EffectFragment(M10Varyings input) : SV_Target
            {
                float time = _Time.y;
                float2 nearUV = frac(input.uv * 1.12 + float2(0.037, 0.010) * time);
                float2 farUV = frac(input.uv * 1.48 + float2(-0.019, 0.015) * time);
                half4 base = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, input.uv);
                half4 nearFog = SAMPLE_TEXTURE2D(_SampleTexture2D_d5518bb61b344eabaee5e737a296a724_Texture_1_Texture2D, sampler_SampleTexture2D_d5518bb61b344eabaee5e737a296a724_Texture_1_Texture2D, nearUV);
                half4 farFog = SAMPLE_TEXTURE2D(_SampleTexture2D_d5518bb61b344eabaee5e737a296a724_Texture_1_Texture2D, sampler_SampleTexture2D_d5518bb61b344eabaee5e737a296a724_Texture_1_Texture2D, farUV);
                half nearDensity = dot(nearFog.rgb, half3(0.299h, 0.587h, 0.114h)) * nearFog.a;
                half farDensity = dot(farFog.rgb, half3(0.299h, 0.587h, 0.114h)) * farFog.a;
                half density = saturate(nearDensity * 0.54h + farDensity * 0.36h + nearDensity * farDensity * 0.1h);

                float2 bounds = min(input.uv, 1.0 - input.uv);
                half perimeter = smoothstep(0.0, 0.095, min(bounds.x, bounds.y));
                half3 mist = lerp(half3(0.27h, 0.33h, 0.42h), half3(0.76h, 0.84h, 0.9h), density);
                return half4(mist * base.rgb, base.a * perimeter * density * 0.78h) * input.color;
            }
            ENDHLSL
        }
    }
    Fallback Off
}
