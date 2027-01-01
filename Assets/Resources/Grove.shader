Shader "Rain/Grove" {
Properties{_MainTex("Canopy",2D)="white"{} _Trunk("Bark",2D)="white"{}}
SubShader{Tags{"Queue"="AlphaTest" "RenderType"="TransparentCutout"} Cull Off
Pass{
CGPROGRAM
#pragma target 3.5
#pragma multi_compile_instancing
#pragma vertex vert
#pragma fragment frag
#include "UnityCG.cginc"
#include "RainLight.cginc"
sampler2D _MainTex,_Trunk,_Canopy;
float _Breeze,_Clock,_Storm,_Flash,_DepthOnly,_MapFog,_MapLight,_BeamPower;
float3 _LampOrigin,_LampDir;
float4 _DayTint;
float4x4 _ShadeView;
struct InputTree{float4 pos:POSITION;float3 n:NORMAL;float2 uv:TEXCOORD0;UNITY_VERTEX_INPUT_INSTANCE_ID};
struct Tree{float4 p:SV_POSITION;float3 uv:TEXCOORD0;float3 w:TEXCOORD1;float3 n:TEXCOORD2;};
Tree vert(InputTree v){
 UNITY_SETUP_INSTANCE_ID(v);
 Tree o;float3 w=mul(unity_ObjectToWorld,v.pos).xyz;
 float h=saturate(v.pos.y);
 float gust=sin(_Clock*1.52-w.z*.34-w.x*.48);
 float bend=.38*_Breeze+.36*gust+.19*sin(_Clock*2.56+w.x*.38-w.z*.21);
 w.x+=h*h*(.51*bend+.035*sin(5*w.y+_Clock*4));
 w.z+=h*h*.16*gust;
 o.w=w;o.p=UnityWorldToClipPos(w);o.uv=float3(v.uv,h);
 o.n=UnityObjectToWorldNormal(v.n);return o;
}
float4 frag(Tree i):SV_Target{
 bool green=i.uv.x>2;
 float4 tex=green?tex2D(_MainTex,frac(i.uv.xy)):tex2D(_Trunk,i.uv.xy);
 clip(tex.a-.36);
 float3 q=mul(_ShadeView,float4(i.w,1)).xyz;
 if(_DepthOnly>.5)return float4(q.z/105,0,0,1);
 float2 uv=q.xy/52+.5;
 float shade=smoothstep(.04,.21,q.z-tex2D(_Canopy,uv).r*105)*(1-smoothstep(.4,.49,max(abs(uv.x-.5),abs(uv.y-.5))));
 float3 ray=i.w-_WorldSpaceCameraPos;
 float d=length(ray);ray/=max(.01,d);
 float3 base=rainPalette(tex).rgb;
 float nl=dot(normalize(i.n),sunRay());
 float light=green?.61+.26*abs(nl)+.27*pow(saturate(dot(ray,sunRay())),5):.53+.54*saturate(nl);
 float3 col=base*light*(.66+.48*i.uv.z)*(1-.32*shade)*(1-.18*cloudCover(i.w.xz)*_Solar.w);
 col*=lerp(float3(1,.94,.98),float3(.65,.75,.91),_Storm);
 float3 delta=i.w-_LampOrigin;
 float beam=smoothstep(.92,.995,dot(normalize(delta),_LampDir))*_BeamPower*(1-smoothstep(3,28,length(delta)));
 col=col*_DayTint.rgb+_Flash*(col+.16)+beam*float3(1,.85,.66)*(.05+.76*base);
 float fog=1-exp(-pow(d*max(.2,_MapFog)*lerp(.0095,.021,_Storm),1.6));
 return rainOutput(float4(lerp(col*_MapLight,lerp(float3(.35,.37,.52),float3(.23,.29,.36),_Storm)*_DayTint.rgb,fog),1));
}
ENDCG
}}}
