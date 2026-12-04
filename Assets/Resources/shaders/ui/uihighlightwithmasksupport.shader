Shader "Custom/UI/UIHighlightWithMaskSupport"
{
	Properties {
		[PerRendererData] _MainTex ("Sprite Texture", 2D) = "white" {}
		_Color ("Tint", Vector) = (1,1,1,1)
		_HighlightColor ("Highlight Color", Vector) = (1,1,0,1)
		_HighlightIntensity ("Highlight Intensity", Range(0, 2)) = 0.5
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
                half4 _HighlightColor;
                float _HighlightIntensity;
            CBUFFER_END

            #include "Assets/Resources/shaders/M10UiClip.hlsl"

            half4 EffectFragment(M10Varyings input) : SV_Target
            {
                half4 color = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, TRANSFORM_TEX(input.uv, _MainTex)) * _Color * input.color;
                float scan = frac(input.uv.x - _Time.y * 0.28);
                float gleam = smoothstep(0.7, 0.91, scan) * (1.0 - smoothstep(0.91, 0.98, scan));
                half amount = _HighlightIntensity * _HighlightColor.a;
                color.rgb = lerp(color.rgb, max(color.rgb, _HighlightColor.rgb), saturate(amount * 0.62h));
                color.rgb += _HighlightColor.rgb * amount * (0.13 + gleam * 0.34);
                return M10ClipCanvas(color, input.localPosition);
            }
            ENDHLSL
        }
    }
    Fallback Off
}
