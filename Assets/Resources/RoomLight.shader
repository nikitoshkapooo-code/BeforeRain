Shader "Rain/RoomLight" {
 Properties { _MainTex("Base",2D)="white"{} _Actor("Actor",Float)=0 }
 SubShader { Cull Off Pass {
 CGPROGRAM
 #pragma vertex vert
 #pragma fragment frag
 #include "UnityCG.cginc"
#include "RainLight.cginc"
 sampler2D _MainTex;float _Actor;
 struct V {float4 p:SV_POSITION;float3 w:TEXCOORD0;float3 n:TEXCOORD1;float2 uv:TEXCOORD2;float3 c:COLOR;};
 V vert(appdata_full a){V o;o.p=UnityObjectToClipPos(a.vertex);o.n=UnityObjectToWorldNormal(a.normal);o.w=mul(unity_ObjectToWorld,a.vertex).xyz;o.uv=a.texcoord.xy;o.c=a.color.rgb;return o;}
 float4 frag(V i):SV_Target{
 float3 p=i.w-float3(0,500,0);
 float3 n=_Actor>.5?normalize(i.n):normalize(cross(ddy(p),ddx(p)));
 float3 tex=_Actor>.5?rainPalette(tex2D(_MainTex,i.uv)).rgb:i.c;
 float3 light=float3(.14,.14,.21);
 float3 lamp=float3(-1,2.38,-1.7)-p,screen=float3(.0,1.14,.91)-p;
 light+=float3(1,.62,.31)*(.38+.72*abs(dot(n,normalize(lamp))))/(.53+.23*dot(lamp,lamp));
 light+=float3(.24,.54,1)*(.18+.64*abs(dot(n,normalize(screen))))/(.16+dot(screen,screen)*2);
 light+=float3(.14,.16,.25)*saturate(-n.x);
 if(_Actor<.5 && p.y<.03)light*=.8+.12*sin(40*p.x+sin(7*p.z)*.4);
 return rainOutput(float4(tex*light,1));}
 ENDCG
 }}
}
