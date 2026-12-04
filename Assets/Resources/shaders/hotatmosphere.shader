Shader "Custom/HotAtmosphere"
{
	Properties {
		_MainTex ("Texture", 2D) = "white" {}
		_HeatIntensity ("Heat Intensity", Range(0, 2)) = 1
		_HeatColor ("Heat Color", Vector) = (1,0.3,0,1)
		_DistortionStrength ("Distortion Strength", Range(0, 0.1)) = 0.02
		_DistortionSpeed ("Distortion Speed", Range(0, 5)) = 1
		_VignetteIntensity ("Vignette Intensity", Range(0, 1)) = 0.5
		_PulseSpeed ("Pulse Speed", Range(0, 3)) = 1
		_PulseAmount ("Pulse Amount", Range(0, 0.3)) = 0.1
		_OverallAlpha ("Overall Alpha", Range(0, 1)) = 0.8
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

            CBUFFER_START(UnityPerMaterial)
                float4 _MainTex_ST;
                half4 _HeatColor;
                float _HeatIntensity;
                float _DistortionStrength;
                float _DistortionSpeed;
                float _VignetteIntensity;
                float _PulseSpeed;
                float _PulseAmount;
                float _OverallAlpha;
            CBUFFER_END

            half4 EffectFragment(M10Varyings input) : SV_Target
            {
                float2 uv = TRANSFORM_TEX(input.uv, _MainTex);
                float time = _Time.y;
                float gust = time * _DistortionSpeed;
                float heat = saturate(_HeatIntensity * 0.5);
                float2 offset = float2(
                    sin(input.uv.y * 28.0 + gust * 2.7) + 0.45 * sin(input.uv.y * 52.0 - gust * 4.2),
                    cos(input.uv.x * 19.0 - gust * 2.1) * 0.5);
                half4 frame = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, uv);
                half4 bent = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, uv + offset * _DistortionStrength * _HeatIntensity);

                float pulse = 1.0 + sin(time * _PulseSpeed * TWO_PI) * _PulseAmount;
                float edge = smoothstep(0.25, 1.35, length(input.uv * 2.0 - 1.0));
                float vignette = saturate(edge * _VignetteIntensity);
                half3 color = lerp(frame.rgb, bent.rgb, bent.a);
                color = lerp(color, color * _HeatColor.rgb, heat * _HeatColor.a);
                color *= pulse * (1.0 - vignette * 0.7);
                return half4(color, frame.a * _OverallAlpha * saturate(pulse)) * input.color;
            }
            ENDHLSL
        }
    }
    Fallback Off
}
