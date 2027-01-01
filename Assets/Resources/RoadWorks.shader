Shader "Rain/RoadWorks" {
SubShader{Cull Off Pass {
CGPROGRAM
#pragma vertex vert
#pragma fragment frag
#include "UnityCG.cginc"
#include "RainLight.cginc"
float4x4 _ShadeView;
float _DepthOnly,_Signal,_MapFog,_Storm,_Flash;
float4 _DayTint;
struct io{float4 p:SV_POSITION;float3 w:TEXCOORD0;float3 c:COLOR;};
io vert(appdata_full v){io o;o.p=UnityObjectToClipPos(v.vertex);o.w=mul(unity_ObjectToWorld,v.vertex).xyz;o.c=v.color.rgb;return o;}
float4 frag(io i):SV_Target{
 if(_DepthOnly>.5)return float4(mul(_ShadeView,float4(i.w,1)).z/105,0,0,1);
 float3 n=normalize(cross(ddy(i.w),ddx(i.w)));
 float3 col=i.c*(.62+.36*abs(dot(n,sunRay())))*_DayTint.rgb;
 if(abs(abs(i.w.z-256)-5)<.2&&i.c.r>.7&&i.c.g<.35)col.r+=_Signal;
 float fog=1-exp(-distance(i.w,_WorldSpaceCameraPos)*_MapFog*.009);
 return rainOutput(float4(lerp(col,float3(.36,.39,.45)*_DayTint.rgb,fog)+_Flash*.4,1));
}
ENDCG
}}}
