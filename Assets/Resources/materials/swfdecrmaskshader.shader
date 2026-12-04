Shader "FlashTools/SwfDecrMask" {
	Properties {
		[PerRendererData] _MainTex ("Main Texture", 2D) = "white" {}
		[PerRendererData] _AlphaTex ("Alpha Texture", 2D) = "white" {}
		[PerRendererData] _ExternalAlpha ("External Alpha", Float) = 0
	}
	SubShader {
		Tags { "Queue"="Transparent" "IgnoreProjector"="True" "RenderType"="Transparent" }
		Cull Off
		Lighting Off
		ZWrite Off
		ColorMask 0
		Stencil { Ref 0 Comp Always Pass DecrSat }
		Pass {
			CGPROGRAM
			#pragma vertex vert
			#pragma fragment frag
			#include "UnityCG.cginc"
			struct appdata_t { float4 vertex : POSITION; float2 uv : TEXCOORD0; };
			struct v2f { float4 vertex : SV_POSITION; float2 uv : TEXCOORD0; };
			sampler2D _MainTex; sampler2D _AlphaTex; float _ExternalAlpha;
			v2f vert(appdata_t IN) { v2f o; o.vertex = UnityObjectToClipPos(IN.vertex); o.uv = IN.uv; return o; }
			fixed4 frag(v2f IN) : SV_Target {
				fixed4 c = tex2D(_MainTex, IN.uv);
				if (_ExternalAlpha > 0.5) c.a = tex2D(_AlphaTex, IN.uv).r;
				clip(c.a - 0.01);
				return fixed4(0, 0, 0, 0);
			}
			ENDCG
		}
	}
}
