Shader "FlashTools/SwfMaskedGrab" {
	Properties {
		[PerRendererData] _MainTex ("Main Texture", 2D) = "white" {}
		[PerRendererData] _AlphaTex ("Alpha Texture", 2D) = "white" {}
		[PerRendererData] _ExternalAlpha ("External Alpha", Float) = 0
		[PerRendererData] _Tint ("Tint", Vector) = (1,1,1,1)
		_StencilID ("Stencil ID", Float) = 0
		[Enum(UnityEngine.Rendering.BlendOp  )] _BlendOp ("BlendOp", Float) = 0
		[Enum(UnityEngine.Rendering.BlendMode)] _SrcBlend ("SrcBlend", Float) = 1
		[Enum(UnityEngine.Rendering.BlendMode)] _DstBlend ("DstBlend", Float) = 10
	}
	SubShader {
		Tags { "Queue"="Transparent" "IgnoreProjector"="True" "RenderType"="Transparent" }
		Cull Off
		Lighting Off
		ZWrite Off
		Stencil { Ref [_StencilID] Comp Equal Pass Keep }
		BlendOp [_BlendOp]
		Blend [_SrcBlend] [_DstBlend]
		Pass {
			CGPROGRAM
			#pragma vertex vert
			#pragma fragment frag
			#include "UnityCG.cginc"
			struct appdata_t { float4 vertex : POSITION; float4 color : COLOR; float2 uv : TEXCOORD0; };
			struct v2f { float4 vertex : SV_POSITION; fixed4 color : COLOR; float2 uv : TEXCOORD0; };
			sampler2D _MainTex; sampler2D _AlphaTex; float _ExternalAlpha; fixed4 _Tint;
			v2f vert(appdata_t IN) { v2f o; o.vertex = UnityObjectToClipPos(IN.vertex); o.uv = IN.uv; o.color = IN.color * _Tint; return o; }
			fixed4 frag(v2f IN) : SV_Target {
				fixed4 c = tex2D(_MainTex, IN.uv);
				if (_ExternalAlpha > 0.5) c.a = tex2D(_AlphaTex, IN.uv).r;
				return c * IN.color;
			}
			ENDCG
		}
	}
}
