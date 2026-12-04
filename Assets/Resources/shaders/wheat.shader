Shader "Shader Graphs/Wheat"
{
	Properties {
		[NoScaleOffset] _MainTex ("MainTex", 2D) = "white" {}
		_Brightness ("Brightness", Range(1, 4)) = 1
		_Color ("Color", Vector) = (0.9764706,0.8196079,0.5882353,1)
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
            #pragma vertex EffectVertex
            #pragma fragment EffectFragment
            #pragma multi_compile_instancing
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Assets/Resources/shaders/M10TexturedEffect.hlsl"

            TEXTURE2D(_MainTex);
            SAMPLER(sampler_MainTex);

            CBUFFER_START(UnityPerMaterial)
                half4 _Color;
                float _Brightness;
            CBUFFER_END

            M10Varyings EffectVertex(M10Attributes input)
            {
                float height = saturate(input.uv.y);
                float sway = sin(_Time.y * 1.95 + input.positionOS.x * 2.2);
                float3 positionOS = input.positionOS;
                positionOS.x += sway * height * height * 0.035;
                return M10PlaceVertex(input, positionOS);
            }


            half4 EffectFragment(M10Varyings input) : SV_Target
            {
                half4 wheat = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, input.uv);
                float scan = frac(input.uv.x * 0.83 + input.uv.y * 0.16 - _Time.y * 0.22);
                float gold = smoothstep(0.63, 0.86, scan) * (1.0 - smoothstep(0.86, 0.99, scan));
                wheat.rgb *= _Color.rgb * _Brightness;
                wheat.rgb += half3(0.38h, 0.22h, 0.055h) * gold * saturate(input.uv.y) * _Brightness;
                wheat.a *= _Color.a;
                return wheat * input.color;
            }
            ENDHLSL
        }
    }
    Fallback Off
}
