Shader "Rain/Bog" {
Properties{_Mat("Rafts",2D)="white"{} _CloudMap("Clouds",2D)="gray"{}}
SubShader{ Tags{"Queue"="Transparent-20" "RenderType"="Transparent"}
Pass{ ZWrite Off Cull Off Blend SrcAlpha OneMinusSrcAlpha
CGPROGRAM
#pragma target 3.5
float4 _DayTint;
#pragma vertex vert
#pragma fragment frag
#include "UnityCG.cginc"
#include "RainLight.cginc"
 float3 _RescuePoint;float _RescueLit;
sampler2D _Mat,_PoolView,_CloudMap;
float4x4 _MirrorVP;
float4 _Wake[10];
float _Storm,_Flash,_BeamPower;
float3 _LampDir,_LampOrigin;
struct io{float4 p:SV_POSITION;float3 w:TEXCOORD0;float2 uv:TEXCOORD1;};
io vert(appdata_base v){io o;o.p=UnityObjectToClipPos(v.vertex);o.w=mul(unity_ObjectToWorld,v.vertex).xyz;o.uv=v.texcoord.xy;return o;}
float2 rain(float2 uv){
 float2 id=floor(uv);
 float3 h=frac(id.xyx*float3(.1031,.11369,.13787));
 h+=dot(h,h.yzx+19.19);
 h=frac((h.xxy+h.yzz)*h.zyx);
 float2 p=frac(uv)-.3-.4*h.xy;
 float age=frac(_Time.y*.76+h.z);
 float r=length(p);
 float q=r-age*.63;
 return p/max(.02,r)*sin(q*105)*saturate(1-abs(q)*14)*saturate(1-age*2.15);
}
float4 frag(io i):SV_Target{
 float3 v=_WorldSpaceCameraPos-i.w;
 float d=length(v);v=normalize(v);
 float2 xy=i.w.xz;
 float2 ripple=(rain(xy*1.83)+rain(xy*2.34+.174))*_Storm*.043;
 if(abs(i.w.z-1104)<12)ripple+=.009*float2(sin(xy.x*5+xy.y*8-_Time.y*3),cos(xy.y*12-xy.x*4+_Time.y*2));
 float foam=0;
 if(d<14){
  [unroll]for(int k=0;k<10;k++){
   float age=_Time.y-_Wake[k].z;
   float2 p=xy-_Wake[k].xy;
   float r=length(p),q=r-.09-age*1.17;
   float force=saturate(1-age*1.92)*saturate(1-abs(q)*5)*_Wake[k].w;
   ripple+=p/max(.05,r)*force*sin(q*37)*.14;
   foam+=force*saturate(1-abs(q)*29);
  }
 }
 float2 wind=float2(.87,.48);
 float chop=sin(dot(xy,wind)*13+_Time.y*2.7+sin(xy.y*3))+.43*sin(dot(xy,float2(19,12))-_Time.y*3.42);
 ripple+=wind*chop*(.003+.011*_Storm)*(1-smoothstep(4,19,d));
 ripple*=1-smoothstep(6,23,d);
 float3 n=normalize(float3(ripple.x,1,ripple.y));
 float4 proj=mul(_MirrorVP,float4(i.w,1));
 float2 uv=proj.xy/max(.001,proj.w)*.5+.5+ripple*.095;
 float mixEdge=saturate(14*min(min(uv.x,1-uv.x),min(uv.y,1-uv.y)));
 float3 ray=reflect(-v,n);
 float3 sky=rainPalette(tex2D(_CloudMap,float2(.58+atan2(ray.x,ray.z)*.159,.593+asin(clamp(ray.y,-1,1))*.259))).rgb;
 float3 refl=lerp(sky*float3(.46,.51,.59),rainPalette(tex2D(_PoolView,saturate(uv))).rgb,mixEdge*.68);
 float fres=pow(1-saturate(dot(v,n)),4);
 float3 col=lerp(float3(.105,.119,.087),refl,.3+.67*fres);
 float sunGlitter=pow(saturate(dot(normalize(v+sunRay()),n)),320);
 col+=float3(1,.79,.51)*sunGlitter*_Solar.w*(1-.4*cloudCover(xy));
 float3 L=normalize(_LampOrigin-i.w);
 float cone=smoothstep(.909,.995,dot(-L,_LampDir))*_BeamPower*(1-smoothstep(6,17,d));
 col+=float3(1,.86,.61)*cone*(.063+.37*pow(saturate(dot(normalize(v+L),n)),55));
 float cover=0;
 if(i.w.z>7200){
  float2 adv=xy+float2(_Time.y*.009,.046*sin(_Time.y*.49+xy.x))+ripple*.64;
  float3 leaf=rainPalette(tex2D(_Mat,adv*.53)).rgb;
  float island=.38+rainPalette(tex2D(_Mat,adv*.043)).g*.43+.16*sin(adv.x*.49+sin(adv.y*.93))+.141*cos(adv.y*.58+adv.x*.63)+.079*sin(adv.y*2.8+adv.x*.64);
  cover=smoothstep(.625,.745,island+(leaf.g-.29)*.51-foam*2);
  col=lerp(col*float3(.78,.78,.64),float3(.149,.177,.081)*(.39+1.43*leaf.g)*(.75+.46*sin(adv.x*.28+adv.y*.19)*cos(adv.x*.41)),cover);
  float2 cell=floor(xy*1.7);
  float seed=frac(sin(dot(cell,float2(19.2,68.3)))*4571.57);
  float t=frac(_Time.y*.39+seed*21);
  float r=length(frac(xy*1.7)-.5);
  float bubble=(1-smoothstep(.006,.016,abs(r-.11*sqrt(t))))*(1-smoothstep(.78,.98,t));
  float pop=(1-smoothstep(.006,.022,abs(r-.11-.36*t)))*(1-t);
  col+=float3(.16,.144,.103)*(bubble+pop)*step(.81,seed)*(1-smoothstep(4,14,d))*(1-cover);
 }
 if(_RescueLit>.5){
   float3 toBeacon=i.w-_RescuePoint;
   float pulse=.14+.86*smoothstep(.86,.99,dot(normalize(toBeacon.xz+.0001),float2(cos(_Time.y*2),sin(_Time.y*2))));
   col+=float3(1,.72,.26)*pulse*exp(-length(toBeacon)*.12);
 }
 col+=foam*.22+length(ripple)*.48+_Flash*.39;
 col=lerp(col,float3(.23,.29,.36),smoothstep(9,53,d));
 float edge=min(.5-abs(i.uv.x-.5),.5-abs(i.uv.y-.5));
 return rainOutput(float4(col*_DayTint.rgb,lerp(.64+.35*fres,.98,cover)*smoothstep(0,.045,edge)));
}
ENDCG
}
}}
