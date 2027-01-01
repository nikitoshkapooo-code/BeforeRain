Shader "Rain/Traffic" {
Properties{ _MainTex("Paint",2D)="white"{} }
SubShader{Cull Off Pass {
CGPROGRAM
#pragma vertex vert
#pragma fragment frag
#include "UnityCG.cginc"
#include "RainLight.cginc"
float4x4 _ShadeView;
float _DepthOnly,_MapFog,_Flash,_Storm;
float4 _DayTint;sampler2D _MainTex;float3 _LampOrigin,_LampDir;float _BeamPower;
struct io{float4 p:SV_POSITION;float3 w:TEXCOORD0;float2 uv:TEXCOORD2;float3 local:TEXCOORD3;float3 n:TEXCOORD1;};
io vert(appdata_full v){io o;o.p=UnityObjectToClipPos(v.vertex);o.w=mul(unity_ObjectToWorld,v.vertex).xyz;o.uv=v.texcoord.xy;o.local=v.vertex.xyz;o.n=UnityObjectToWorldNormal(v.normal);return o;}
float4 frag(io i):SV_Target{
 if(_DepthOnly>.5)return float4(mul(_ShadeView,float4(i.w,1)).z/105,0,0,1);
 float3 n=normalize(i.n),v=normalize(_WorldSpaceCameraPos-i.w);
 float3 base=rainPalette(tex2D(_MainTex,i.uv)).rgb;
 float fres=pow(1-saturate(abs(dot(n,v))),4);
 float3 sky=float3(.43,.5,.65)*smoothstep(-.1,.4,reflect(-v,n).y);
 float3 col=base*(.71+.28*saturate(n.y)+.08*abs(n.x))+sky*(.06+.34*fres);
 col*=max(_DayTint.rgb,.09);
 float3 l=i.w-_LampOrigin;
 float z=dot(l,_LampDir);
 float3 radial=l-z*_LampDir;
 col+=base*_BeamPower*exp(-dot(radial,radial)/max(.01,.09*z*z))*smoothstep(.5,2,z)*(1-smoothstep(12,32,z))*.62;
 if(i.local.z< -1.5 && base.r>base.g*1.65 && base.r>.36)col.r+=.65;
 if(i.local.z>1.69 && abs(i.local.x)>.43 && i.local.y>.36 && i.local.y<.92 && n.z*n.z+n.x*n.x>.36)
  col+=float3(1,.9,.72)*smoothstep(.56,.84,base.b);
 float fog=1-exp(-distance(i.w,_WorldSpaceCameraPos)*_MapFog*.011);
 return rainOutput(float4(lerp(col,float3(.35,.37,.52)*_DayTint.rgb,fog)+_Flash*.4,1));
}
ENDCG
}}}
