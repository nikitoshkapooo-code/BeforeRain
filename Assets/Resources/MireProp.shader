Shader "Rain/MireProp" {
 Properties { _MainTex("Surface",2D)="white"{} _Van("Van",Float)=0 }
 SubShader { Cull Off Pass {
 CGPROGRAM
 #pragma vertex vert
 #pragma fragment frag
 #include "UnityCG.cginc"
#include "RainLight.cginc"
 float3 _RescuePoint;float _RescueLit;
 sampler2D _MainTex;
 float _DepthOnly,_MapFog,_Flash,_Van,_BeamPower,_PeerPower;float4 _DayTint;float4x4 _ShadeView;
 float3 _LampOrigin,_LampDir,_PeerOrigin,_PeerDir;
 struct v {float4 p:SV_POSITION;float3 w:TEXCOORD0;float3 n:TEXCOORD1;float2 uv:TEXCOORD2;float h:TEXCOORD3;float3 c:COLOR;};
 v vert(appdata_full a){v i;i.p=UnityObjectToClipPos(a.vertex);i.w=mul(unity_ObjectToWorld,a.vertex).xyz;i.n=UnityObjectToWorldNormal(a.normal);i.uv=a.texcoord.xy;i.h=a.vertex.y;i.c=a.color.rgb;return i;}
 float beam(float3 delta,float3 dir){return smoothstep(.914,.996,dot(normalize(delta),dir))*(1-smoothstep(4,26,length(delta)));}
 float4 frag(v i):SV_Target{
 if(_DepthOnly>.5)return float4(mul(_ShadeView,float4(i.w,1)).z/105,0,0,1);
 float3 n=normalize(i.n),view=normalize(_WorldSpaceCameraPos-i.w);
 float3 tex=rainPalette(tex2D(_MainTex,i.uv)).rgb;
 float3 col=tex*float3(.79,.74,.72);
 float rim=pow(1-saturate(abs(dot(n,view))),4);
 if(_Van>.5){
   float enamel=step(.73,i.c.r)*step(.76,i.c.g);
   col=lerp(i.c*(.62+tex.g*.54),tex*float3(.82,.89,.73),enamel);
   if(i.c.b>i.c.r+.038)col+=float3(.13,.21,.23)*(.38+rim);
   col=lerp(col*float3(.47,.35,.23),col,smoothstep(.57,1.14,i.h+tex.g*.3));
 }
 float sun=saturate(dot(n,sunRay()));
 col*=_DayTint.rgb*(.62+.15*n.y+.5*sun)+_Flash+float3(1,.83,.62)*(.76*(_BeamPower*beam(i.w-_LampOrigin,_LampDir)+_PeerPower*beam(i.w-_PeerOrigin,_PeerDir)));
 if(_RescueLit>.5){
   float3 toBeacon=i.w-_RescuePoint;
   float pulse=.14+.86*smoothstep(.86,.99,dot(normalize(toBeacon.xz+.0001),float2(cos(_Time.y*2),sin(_Time.y*2))));
   col+=float3(1,.72,.26)*pulse*exp(-length(toBeacon)*.12);
 }
 col+=rim*.052*_DayTint.rgb;
 float fog=1-exp(-distance(i.w,_WorldSpaceCameraPos.xyz)*_MapFog*.014);
 return rainOutput(float4(lerp(col,float3(.27,.34,.38)*_DayTint.rgb,saturate(fog)),1));}
 ENDCG
 }}
}
