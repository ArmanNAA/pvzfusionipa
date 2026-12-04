Shader "NewPVZ/GridXY" {
	Properties {
		[PerRendererData] _MainTex ("Sprite Texture", 2D) = "white" {}
		_GrassColorA ("浅色草坪", Vector) = (0.38,0.6,0.27,1)
		_GrassColorB ("深色草坪", Vector) = (0.32,0.53,0.22,1)
		_GrassBlendWidth ("草色过渡宽度", Float) = 0
		_GridLineColor ("格线颜色", Vector) = (0.12,0.28,0.1,0.6)
		_GridLineWidth ("格线宽度", Float) = 0.02
		_HighlightColor ("高亮颜色", Vector) = (1,0.85,0.28,1)
		_HighlightWidth ("高亮边框宽度", Float) = 0.05
		_HighlightFill ("高亮填充", Range(0, 1)) = 0.12
		[HideInInspector] _ColumnWidth ("Column Width", Float) = 1
		[HideInInspector] _RowWidth ("Row Width", Float) = 1
		[HideInInspector] _GridOrigin ("Grid Origin", Vector) = (0,0,0,0)
		[HideInInspector] _GridAxisScale ("Grid Axis Scale", Vector) = (1,1,0,0)
		[HideInInspector] _GridSize ("Grid Size", Vector) = (10,5,0,0)
		[HideInInspector] _TerrainTex ("Terrain", 2D) = "black" {}
		[HideInInspector] _HasTerrain ("Has Terrain", Float) = 0
		[HideInInspector] _HighlightGrid ("Highlight Grid", Vector) = (0,0,0,0)
		[HideInInspector] _HighlightEnabled ("Highlight Enabled", Float) = 0
	}
    SubShader
    {
        Tags { "Queue" = "Transparent" "RenderType" = "Transparent" "RenderPipeline" = "UniversalPipeline" }
        Blend SrcAlpha OneMinusSrcAlpha, One OneMinusSrcAlpha
        Cull Off
        ZWrite Off

        Pass
        {
            Tags { "LightMode" = "Universal2D" }
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            TEXTURE2D(_TerrainTex);
            SAMPLER(sampler_TerrainTex);
            CBUFFER_START(UnityPerMaterial)
                half4 _GrassColorA;
                half4 _GrassColorB;
                half4 _GridLineColor;
                half4 _HighlightColor;
                float4 _GridOrigin;
                float4 _GridAxisScale;
                float4 _GridSize;
                float4 _HighlightGrid;
                float _ColumnWidth;
                float _RowWidth;
                float _GrassBlendWidth;
                float _GridLineWidth;
                float _HighlightWidth;
                float _HighlightFill;
                float _HasTerrain;
                float _HighlightEnabled;
            CBUFFER_END

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float2 world : TEXCOORD0;
            };

            Varyings Vert(float3 positionOS : POSITION)
            {
                Varyings output;
                float3 world = TransformObjectToWorld(positionOS);
                output.positionCS = TransformWorldToHClip(world);
                output.world = world.xy;
                return output;
            }

            half4 Frag(Varyings input) : SV_Target
            {
                float2 cellWidth = max(float2(_ColumnWidth, _RowWidth), 0.0001);
                float2 grid = (input.world - _GridOrigin.xy) * _GridAxisScale.xy / cellWidth;
                float2 cell = clamp(floor(grid), 0.0, _GridSize.xy - 1.0);
                float2 fraction = frac(grid);
                float2 cellEdge = min(fraction, 1.0 - fraction) * cellWidth;
                float edge = min(cellEdge.x, cellEdge.y);
                float parity = fmod(cell.x + cell.y, 2.0);
                float grassMix = lerp(0.5, parity, smoothstep(0.0, max(_GrassBlendWidth, 0.0001), edge));
                half4 color = lerp(_GrassColorA, _GrassColorB, grassMix);
                if (_HasTerrain > 0.5)
                {
                    float terrain = round(SAMPLE_TEXTURE2D(_TerrainTex, sampler_TerrainTex,
                        (cell + 0.5) / _GridSize.xy).r * 255.0);
                    if (terrain == 1.0) color.rgb = half3(0.42, 0.28, 0.13);
                    else if (terrain == 2.0) color.rgb = half3(0.12, 0.43, 0.68);
                    else if (terrain == 3.0) color.rgb = half3(0.53, 0.24, 0.18);
                }

                float pixel = max(fwidth(edge), 0.0001);
                if (_GridLineWidth > 0.0)
                    color = lerp(color, _GridLineColor, 1.0 - smoothstep(_GridLineWidth, _GridLineWidth + pixel, edge));
                if (_HighlightEnabled > 0.5 && all(cell == _HighlightGrid.xy))
                {
                    float border = 1.0 - smoothstep(_HighlightWidth, _HighlightWidth + pixel, edge);
                    color = lerp(color, _HighlightColor, lerp(_HighlightFill, 1.0, border));
                }
                return color;
            }
            ENDHLSL
        }
    }
}
