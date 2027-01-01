Shader "Rain/TrailLamp" {
Properties{_Tint("Tint",Color)=(1,1,1,1)}
SubShader{Pass{
CGPROGRAM
#pragma vertex vert
#pragma fragment frag
#include "UnityCG.cginc"
#include "RainLight.cginc"
float4 _Tint;float _Braking;
struct io{float4 p:SV_POSITION;float2 uv:TEXCOORD0;};
io vert(appdata_base v){io o;o.p=UnityObjectToClipPos(v.vertex);o.uv=v.texcoord;return o;}
float4 frag(io i):SV_Target{
float2 r=abs(i.uv-.5);
float trim=1-smoothstep(.39,.46,max(r.x,r.y));
float led=.91+.09*cos(i.uv.x*68);
float3 c=_Tint.rgb*(_Tint.g<.2?.44+.63*_Braking:1.13)*led;
return rainOutput(float4(lerp(float3(.065,.057,.058),c,trim),1));}
ENDCG
}}}
