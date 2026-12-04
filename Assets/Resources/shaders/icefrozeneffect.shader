Shader "Custom/IceFrozenEffect"
{
	Properties {
		_MainTex ("Sprite Texture", 2D) = "white" {}
		_Color ("Tint Color", Vector) = (0.7,0.9,1,0.85)
		_IceColor ("Ice Color", Vector) = (0.55,0.8,1,0.7)
		[Header(Frost Effect)] [Space(5)] _FrostAmount ("Frost Amount", Range(0, 1)) = 0.5
		_FrostScale ("Frost Scale", Range(1, 20)) = 8
		_FrostSpeed ("Frost Speed", Range(0, 3)) = 0.5
		[Header(Gloss Shine)] [Space(5)] _GlossIntensity ("Gloss Intensity", Range(0, 2)) = 0.8
		_GlossPower ("Gloss Power", Range(1, 20)) = 6
		_SparkleSpeed ("Sparkle Speed", Range(0, 8)) = 3
		_SparkleIntensity ("Sparkle Intensity", Range(0, 1)) = 0.5
		[Header(Rim Light)] [Space(5)] _RimColor ("Rim Color", Vector) = (0.8,0.95,1,1)
		_RimPower ("Rim Power", Range(1, 10)) = 3
		_RimIntensity ("Rim Intensity", Range(0, 2)) = 1.2
		[Header(Ice Layers)] [Space(5)] _Layer1Intensity ("Layer 1 Intensity", Range(0, 1)) = 0.3
		_Layer2Intensity ("Layer 2 Intensity", Range(0, 1)) = 0.2
		_LayerSpeed ("Layer Speed", Range(0, 2)) = 0.3
		[Header(Refraction)] [Space(5)] _RefractionAmount ("Refraction Amount", Range(0, 0.1)) = 0.02
		[Header(Hit Flash)] [Space(5)] _Brightness ("Brightness", Range(1, 4)) = 1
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

            #include "Assets/Resources/shaders/M10IceSurface.hlsl"

            half4 EffectFragment(M10Varyings input) : SV_Target
            {
                return M10IceSurface(input, 0.9, 0.85);
            }
            ENDHLSL
        }
    }
    Fallback Off
}
