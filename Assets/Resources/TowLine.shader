Shader "Rain/TowLine" {
SubShader {Cull Off Pass {
CGPROGRAM
#pragma vertex vert
#pragma fragment frag
#include "UnityCG.cginc"
#include "RainLight.cginc"
struct io{float4 p:SV_POSITION;float2 uv:TEXCOORD0;};
io vert(appdata_base a){io o;o.p=UnityObjectToClipPos(a.vertex);o.uv=a.texcoord;return o;}
float _Night;
float4 frag(io i):SV_Target{
 float t=frac(i.uv.x*6+i.uv.y*.35);
 return rainOutput(float4(lerp(float3(.092,.042,.022),float3(.98,.46,.08),step(.27,t))*(.48+.52*sin(i.uv.y*3.14159))*(1-.55*_Night),1));
}
ENDCG
}}}
