Shader "Shader Graphs/Coners"
{
    Properties
    {
        _MainTex ("MainTex", 2D) = "white" {}
		_CircleCenter ("CircleCenter", Vector) = (0,0,0,0)
		_CircleRadius ("CircleRadius", Range(0, 1)) = 1
		[NoScaleOffset] _Texture2D ("Texture2D", 2D) = "white" {}
		_CircleCenter2 ("CircleCenter2", Vector) = (1,1,0,0)
		[NoScaleOffset] _Dirt ("Dirt", 2D) = "white" {}
		[HideInInspector] [NoScaleOffset] unity_Lightmaps ("unity_Lightmaps", 2DArray) = "" {}
		[HideInInspector] [NoScaleOffset] unity_LightmapsInd ("unity_LightmapsInd", 2DArray) = "" {}
		[HideInInspector] [NoScaleOffset] unity_ShadowMasks ("unity_ShadowMasks", 2DArray) = "" {}
        [HideInInspector] _Color ("Tint", Color) = (1,1,1,1)
    }
    SubShader
    {
        Tags
        {
            "RenderType" = "Transparent"
            "Queue" = "Transparent"
            "RenderPipeline" = "UniversalPipeline"
            "CanUseSpriteAtlas" = "False"
        }
        Cull Off
        ZWrite Off
        Blend One OneMinusSrcAlpha

        HLSLINCLUDE
        #define M12_DUAL_DIAGONAL
        #include "M12DualGridBlend.hlsl"
        ENDHLSL

        Pass
        {
            Name "Universal2D"
            Tags { "LightMode" = "Universal2D" }
            HLSLPROGRAM
            #pragma target 3.0
            #pragma vertex DualGridVertex
            #pragma fragment DualGridFragment
            ENDHLSL
        }

        Pass
        {
            Name "SRPDefaultUnlit"
            Tags { "LightMode" = "SRPDefaultUnlit" }
            HLSLPROGRAM
            #pragma target 3.0
            #pragma vertex DualGridVertex
            #pragma fragment DualGridFragment
            ENDHLSL
        }
    }
    Fallback Off
}
