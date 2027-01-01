Shader "Rain/Visor" {
SubShader{Tags{"Queue"="Overlay" "RenderType"="Transparent"}
Pass{Cull Off ZTest Always ZWrite Off Blend SrcAlpha OneMinusSrcAlpha
CGPROGRAM
#pragma vertex vert
#pragma fragment frag
#include "UnityCG.cginc"
#include "RainLight.cginc"
struct io{float4 p:SV_POSITION;float2 uv:TEXCOORD0;float4 c:COLOR;};
io vert(appdata_full v){io o;o.p=float4(v.vertex.x,v.vertex.y*_ProjectionParams.x,.5,1);o.uv=v.texcoord.xy*2-1;o.c=v.color;return o;}
float hash(float2 p){
 float3 a=frac(p.xyx*float3(.1031,.103,.0973));
 a+=dot(a,a.yzx+33.33);
 return frac((a.x+a.y)*a.z);
}
float noise2(float2 p){
 float2 a=floor(p),f=frac(p); f=f*f*(3-2*f);
 return lerp(lerp(hash(a),hash(a+float2(1,0)),f.x),lerp(hash(a+float2(0,1)),hash(a+1),f.x),f.y);
}
float4 _ScaledScreenParams;sampler2D _CameraOpaqueTexture;float _RainDetail;float4 _DayTint;
float _Flash;
float4 frag(io i):SV_Target{
 float2 q=i.uv;
 float3 light=.09+_DayTint.rgb*.91+_Flash;
 if(i.c.r>.5){
  float2 p=q+39*i.c.g;
  float grain=noise2(p*39);
  float n=.6*noise2(p*4)+.29*noise2(p*10)+.11*grain;
  float r=length(q*float2(1.17,1));
  float edge=r+.84*(n-.5);
  float mask=1-smoothstep(.42,.54,edge);
  float2 cell=p*6;
  float dots=(1-smoothstep(.065,.19,length(frac(cell)-.5)))*step(.68,hash(floor(cell)));
  float film=max(mask,max(dots,.27*(1-smoothstep(.5,.79,edge))))*(1-smoothstep(.82,.99,r));
  float3 clay=lerp(float3(.083,.053,.034),float3(.32,.23,.147),saturate(n+.38*(grain-.5)));
  clay=lerp(clay,clay*1.25+.045,i.c.b);
  clay+=.19*(1-i.c.b)*smoothstep(.62,.79,n)*saturate(q.y+.3);
  return rainOutput(float4(clay*light,film*i.c.a*.96));
 }
 float2 b=float2(q.x*(1+.58*q.y),q.y+.22);
 float r=length(b);
 float rim=smoothstep(.34,.58,r);
 float sparkle=1-smoothstep(.03,.24,length(b-float2(-.18,.32)));
 float caustic=(1-smoothstep(.03,.14,abs(r-.46)))*saturate(-b.y*2);
 float tail=(1-smoothstep(.016,.14,abs(q.x)))*smoothstep(.15,.43,q.y)*(1-smoothstep(.48,.97,q.y));
 float shine=sparkle+.53*caustic;
 if(_RainDetail>1.5){
  float2 uv=i.p.xy/_ScaledScreenParams.xy;
  float2 bend=b*float2(1,_ProjectionParams.x)*.026*(1-rim*.45);
  float3 lens=tex2D(_CameraOpaqueTexture,saturate(uv+bend)).rgb;
  return float4(lens*(1-.47*rim)+light*shine*.71,i.c.a*(.18*tail+.64*(1-smoothstep(.57,.68,r))));
 }
 return rainOutput(float4((float3(.045,.065,.09)+shine)*light,i.c.a*(.13*tail+(.055+.25*rim+.53*shine)*(1-smoothstep(.57,.68,r)))));
}
ENDCG
}}}
