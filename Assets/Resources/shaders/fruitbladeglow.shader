Shader "GodFruitNinja/BladeGlow"
{
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Transparent" "Queue"="Transparent"
               "IgnoreProjector"="True" }
        Cull Off
        ZWrite Off
        Blend SrcAlpha One

        Pass
        {
            Name "BladeGlow"
            Tags { "LightMode"="SRPDefaultUnlit" }

            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float stripWidth : TEXCOORD0;
                half4 tint : COLOR;
            };

            Varyings Vert(float4 positionOS : POSITION, float2 uv : TEXCOORD0, half4 color : COLOR)
            {
                Varyings output;
                output.positionCS = TransformObjectToHClip(positionOS.xyz);
                output.stripWidth = uv.y;
                output.tint = color;
                return output;
            }

            half4 Frag(Varyings input) : SV_Target
            {
                half center = saturate(1.0 - abs(input.stripWidth * 2.0 - 1.0));
                half3 color = lerp(input.tint.rgb, half3(1.0, 1.0, 1.0), pow(center, 7.0));
                return half4(color, input.tint.a * pow(center, 0.7));
            }
            ENDHLSL
        }
    }
}
