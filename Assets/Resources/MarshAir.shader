Shader "Rain/MarshAir" {
 Properties{_MainTex("Detail",2D)="white"{} _Gnat("Swarm",Float)=0}
 SubShader{Tags{"Queue"="Transparent+10"}
 Pass{ ZWrite Off Blend SrcAlpha OneMinusSrcAlpha Cull Off
 CGPROGRAM
 #pragma vertex vert
 #pragma fragment frag
 #include "UnityCG.cginc"
#include "RainLight.cginc"
 sampler2D _MainTex;float4 _DayTint;float _Gnat;
 struct v{float4 p:SV_POSITION;float2 uv:TEXCOORD0;float fade:TEXCOORD1;};
 v vert(appdata_full a){
  v o;float3 w=mul(unity_ObjectToWorld,a.vertex).xyz;
  o.p=UnityObjectToClipPos(a.vertex);o.uv=a.texcoord.xy;
  float d=distance(w,_WorldSpaceCameraPos);
  o.fade=a.color.a*(1-smoothstep(29,72,d));return o;
 }
 float4 frag(v i):SV_Target{
  float2 q=i.uv*2-1;
  float shape=saturate(1-dot(q,q));
  if(_Gnat>.5)return rainOutput(float4(.047,.04,.027,shape*i.fade));
  float n=rainPalette(tex2D(_MainTex,i.uv*.48+float2(_Time.y*.012,.15))).g;
  return rainOutput(float4(float3(.55,.61,.67)*_DayTint.rgb,saturate(.31+n*1.35)*shape*shape*i.fade));
 }
 ENDCG
 }}}
