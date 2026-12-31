Shader "Rain/Visor" {
SubShader{Tags{"Queue"="Overlay" "RenderType"="Transparent"}
Pass{Cull Off ZTest Always ZWrite Off Blend SrcAlpha OneMinusSrcAlpha
CGPROGRAM
#pragma vertex vert
#pragma fragment frag
#include "UnityCG.cginc"
struct io{float4 p:SV_POSITION;float2 uv:TEXCOORD0;float4 c:COLOR;};
io vert(appdata_full v){io o;o.p=float4(v.vertex.xy,.5,1);o.uv=v.texcoord.xy*2-1;o.c=v.color;return o;}
float4 frag(io i):SV_Target{
 float2 q=i.uv;float r=length(q);
 if(i.c.r>.5){
  float n=sin(q.x*19+i.c.g)*cos(q.y*13)+.52*sin(q.y*43+q.x*17);
  return float4(float3(.17,.115,.074)+n*.023,i.c.a*(1-smoothstep(.55,.79,r+n*.125))*.88);
 }
 float glint=1-smoothstep(.05,.4,length(q-float2(-.26,.46)));
 return float4(.04+glint,.06+glint,.1+glint,i.c.a*(.13+.46*glint+.2*r)*(1-smoothstep(.69,.85,r)));
}
ENDCG
}}}
