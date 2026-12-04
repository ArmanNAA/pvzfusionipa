Shader "PVZ/UI/TravelRogueCardWipe"
{
	Properties {
		[PerRendererData] _MainTex ("Sprite Texture", 2D) = "white" {}
		_Color ("Tint", Vector) = (1,1,1,1)
		_Reveal ("Reveal", Range(0, 1)) = 0
		_Feather ("Soft Edge", Range(0.01, 0.25)) = 0.08
		_StencilComp ("Stencil Comparison", Float) = 8
		_Stencil ("Stencil ID", Float) = 0
		_StencilOp ("Stencil Operation", Float) = 0
		_StencilWriteMask ("Stencil Write Mask", Float) = 255
		_StencilReadMask ("Stencil Read Mask", Float) = 255
		_ColorMask ("Color Mask", Float) = 15
	}

    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "Queue"="Transparent" "RenderType"="Transparent" "CanUseSpriteAtlas"="True" }
        Cull Off
        ZWrite Off
        Blend SrcAlpha OneMinusSrcAlpha, One OneMinusSrcAlpha
        ZTest [unity_GUIZTestMode]
        ColorMask [_ColorMask]
        Stencil
        {
            Ref [_Stencil]
            Comp [_StencilComp]
            Pass [_StencilOp]
            ReadMask [_StencilReadMask]
            WriteMask [_StencilWriteMask]
        }

        Pass
        {
            Name "Effect"

            HLSLPROGRAM
            #pragma target 3.0
            #pragma vertex M10Vertex
            #pragma fragment EffectFragment
            #pragma multi_compile_local _ UNITY_UI_CLIP_RECT
            #pragma multi_compile_local _ UNITY_UI_ALPHACLIP
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Assets/Resources/shaders/M10TexturedEffect.hlsl"

            TEXTURE2D(_MainTex);
            SAMPLER(sampler_MainTex);

            CBUFFER_START(UnityPerMaterial)
                float4 _MainTex_ST;
                half4 _Color;
                float4 _ClipRect;
                float _UIMaskSoftnessX;
                float _UIMaskSoftnessY;
                float _Reveal;
                float _Feather;
            CBUFFER_END

            #include "Assets/Resources/shaders/M10UiClip.hlsl"

            half4 EffectFragment(M10Varyings input) : SV_Target
            {
                half4 color = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, TRANSFORM_TEX(input.uv, _MainTex)) * input.color * _Color;
                float feather = max(0.001, _Feather);
                float distance = dot(input.uv, float2(0.68, 0.32));
                float reveal = saturate(_Reveal);
                float edge = lerp(-feather, 1.0 + feather, reveal);
                float visible = 1.0 - smoothstep(edge - feather, edge + feather, distance);
                float shine = saturate(1.0 - abs(distance - edge) / feather);
                shine *= smoothstep(0.0, 0.05, reveal) * (1.0 - smoothstep(0.95, 1.0, reveal));
                color.rgb += half3(0.29h, 0.24h, 0.15h) * shine * (0.86 + 0.14 * sin(_Time.y * 3.0 + input.uv.y * 7.0));
                color.a *= visible;
                return M10ClipCanvas(color, input.localPosition);
            }
            ENDHLSL
        }
    }
    Fallback Off
}
