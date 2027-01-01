Shader "Rain/TyreSmoke" {
SubShader {Tags{"Queue"="Transparent"} Blend SrcAlpha OneMinusSrcAlpha Cull Off ZWrite Off
Pass {
CGPROGRAM
#pragma vertex vert
#pragma fragment frag
#include "UnityCG.cginc"
#include "RainLight.cginc"
struct io{float4 p:SV_POSITION;float2 uv:TEXCOORD0;float4 c:COLOR;};
io vert(appdata_full v){io o;o.p=UnityObjectToClipPos(v.vertex);o.uv=v.texcoord.xy*2-1;o.c=v.color;return o;}
float4 frag(io i):SV_Target{
 float2 v=i.uv;float a=saturate(1-dot(v,v));
 return rainOutput(float4(.78,.79,.84,i.c.a*a*a*(.44+.12*sin(v.x*8+sin(v.y*9)))));
}
ENDCG
}
}}
