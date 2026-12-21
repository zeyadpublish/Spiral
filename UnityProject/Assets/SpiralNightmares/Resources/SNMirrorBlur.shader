Shader "Hidden/SNMirrorBlur" {
Properties { _MainTex ("Texture", 2D) = "white" {} }
SubShader {
Cull Off ZWrite Off ZTest Always
Pass {
CGPROGRAM
#pragma vertex vert
#pragma fragment frag
#include "UnityCG.cginc"
sampler2D _MainTex; float4 _MainTex_TexelSize; float4 _Dir;
struct v2f { float4 pos : SV_POSITION; float2 tuv : TEXCOORD0; };
v2f vert(appdata_img v) { v2f o; o.pos = UnityObjectToClipPos(v.vertex); o.tuv = v.texcoord; return o; }
fixed4 frag(v2f i) : SV_Target {
  float2 d = _Dir.xy * _MainTex_TexelSize.xy;
  fixed4 c = tex2D(_MainTex, i.tuv) * 0.227;
  c += (tex2D(_MainTex, i.tuv + d * 1.385) + tex2D(_MainTex, i.tuv - d * 1.385)) * 0.316;
  c += (tex2D(_MainTex, i.tuv + d * 3.231) + tex2D(_MainTex, i.tuv - d * 3.231)) * 0.070;
  return c;
}
ENDCG
} } }
