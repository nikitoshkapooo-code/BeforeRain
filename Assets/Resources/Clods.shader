Shader "Rain/Clods" {
SubShader {Cull Off Pass {
CGPROGRAM
#pragma vertex vert
#pragma fragment frag
#include "UnityCG.cginc"
#include "RainLight.cginc"
struct io{float4 p:SV_POSITION;float2 uv:TEXCOORD0;};
io vert(appdata_base a){io o;o.p=UnityObjectToClipPos(a.vertex);o.uv=a.texcoord*2-1;return o;}
float4 frag(io i):SV_Target{
float2 p=i.uv;float d=dot(p,p);clip(.54-d+.22*sin(p.x*11+p.y*5)+.16*cos(p.y*18-p.x*7));
return rainOutput(float4(float3(.21,.135,.09)*(.8+.34*p.y-.25*d)+.11*pow(saturate(1-length(p-float2(-.26,.45))),9),1));}
ENDCG
} } }
