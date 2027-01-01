Shader "Rain/Enduro" {
Properties { _Helmet("Shell",Float)=0  _Jersey("Jersey",Color)=(0,0,0,0)  _MainTex("Base",2D)="white"{} _Photo("Face",2D)="white"{} _Skin("Portrait",Float)=0 }
SubShader { Cull Off Pass {
CGPROGRAM
float4 _DayTint,_Jersey;
#pragma vertex vert
#pragma fragment frag
#include "UnityCG.cginc"
#include "RainLight.cginc"
sampler2D _MainTex,_Photo,_Splatter,_VisorSky;float _Skin,_Helmet;float4x4 _ShadeView;
sampler2D _Canopy;float3 _BikeCenter;float _Grime,_DryMud;float _DepthOnly,_Flash,_Storm;
struct v {float4 p:SV_POSITION;float3 w:TEXCOORD0;float3 n:TEXCOORD1;float4 c:COLOR;float2 uv:TEXCOORD2;float2 portrait:TEXCOORD3;};
v vert(appdata_full a){v i;i.p=UnityObjectToClipPos(a.vertex);i.w=mul(unity_ObjectToWorld,a.vertex).xyz;i.n=UnityObjectToWorldNormal(a.normal);i.c=a.color;i.uv=a.texcoord.xy;i.portrait=a.texcoord1.xy;return i;}
float4 frag(v i):SV_Target{
if(_DepthOnly>.5)return float4(mul(_ShadeView,float4(i.w,1)).z/105,0,0,1);
float3 V=normalize(_WorldSpaceCameraPos-i.w),N=normalize(i.n);
if(dot(N,V)<0)N=-N;
float3 L=sunRay();
float spec=pow(saturate(dot(N,normalize(L+V))),28);
float3 tex=rainPalette(tex2D(_MainTex,i.uv)).rgb;
if(_Skin>.5&&_Jersey.a>.5){
 float mask=smoothstep(.085,.29,tex.r-max(tex.g,tex.b)*1.45);
 tex=lerp(tex,rainPalette(_Jersey).rgb*(.12+tex.r*1.14)+tex.g*.19,mask);
}
float height=i.w.y-_BikeCenter.y;
if(_Helmet>.5 && i.c.b-i.c.r>.105){
 float3 ray=reflect(-V,N);
 float sky=smoothstep(-.15,.42,ray.y);
 float2 env=float2(atan2(ray.x,ray.z)*.159+.58,.593+asin(clamp(ray.y,-1,1))*.259);
 float3 mirror=lerp(float3(.046,.054,.072),float3(.095,.16,.19)+.39*rainPalette(tex2D(_VisorSky,env)).rgb,sky);
 mirror+=float3(.79,.65,.41)*pow(saturate(dot(ray,L)),44)*_Solar.w;
 mirror+=.17*pow(1-saturate(dot(V,N)),3);
 return rainOutput(float4(mirror*max(_DayTint.rgb,.16)+_Flash,1));
}
float3 local=mul(unity_WorldToObject,float4(i.w,1)).xyz;
if(_Skin>.5)tex=tex*1.19+.034;
if(_Skin<.5 && _Helmet<.5 && i.c.r>.7 && i.c.g<.18 && abs(local.x)>.068){
 float band=local.y-.39*local.z;
 float accent=(1-smoothstep(.018,.021,abs(band-.645)))+.72*(1-smoothstep(.003,.005,abs(band-.61)));
 i.c.rgb=lerp(i.c.rgb,float3(.91,.89,.82),accent*smoothstep(.06,.099,abs(local.x)));
}
float2 grimeUV=i.uv*4+float2(local.x+.57*local.z,local.y+.31*local.z)*2.1;
float3 clay=rainPalette(tex2D(_Splatter,grimeUV)).rgb;
float flecks=rainPalette(tex2D(_Splatter,grimeUV*2.71)).g;
float stain=smoothstep(.15,.55,(_Grime*.81-height+.27)+.6*(.31-clay.r)+.34*(.31-flecks))*saturate(_Grime*4);
float dry=smoothstep(.04,.96,_DryMud+(flecks-.4)*.33);
float3 dirt=lerp(clay*float3(.47,.36,.25),clay*float3(.96,.81,.65)+float3(.12,.093,.062),dry);
tex=lerp(tex,dirt,stain*.91);
spec*=1-dry*stain;
tex+=.17*stain*(1-dry)*pow(saturate(dot(N,normalize(V+L))),24);
float metal=smoothstep(.44,.67,i.c.g)*(1-smoothstep(.76,.93,i.c.g))*(1-stain);
float sheen=pow(saturate(dot(N,normalize(V+L))),lerp(22,102,metal));
float3 reflected=lerp(float3(.18,.13,.087),float3(.61,.73,.92),smoothstep(-.15,.22,reflect(-V,N).y));
tex*=1-_Storm*lerp(.08,.26,_Skin);
tex+=reflected*(.16*metal+.075*_Storm)*(1-.6*dry*stain);
tex+=sheen*(.065+.75*metal+.15*_Storm)*_Solar.w;
tex*=lerp(float3(1,.96,.93),float3(.68,.76,.89),_Storm);
float3 q=mul(_ShadeView,float4(i.w,1)).xyz;
float light=smoothstep(-.14,.045,tex2D(_Canopy,q.xy/52+.5).r*105-q.z);
tex*=lerp(float3(.69,.76,.84),float3(1.12,1.08,1.04),light);
tex+=float3(.16,.18,.21)*_Storm*pow(saturate(dot(N,normalize(V+float3(.18,.93,.32)))),48)*(.3+.7*stain);
tex+=float3(.09,.123,.16)*pow(1-saturate(dot(N,V)),3);tex+=float3(.074,.084,.093)*saturate(1-tex*2);tex*=max(_DayTint.rgb,float3(.087,.091,.115));if(_Skin>.5)return rainOutput(float4(lerp(tex*(.66+.34*saturate(dot(L,N))+.1*N.y),rainPalette(tex2D(_Photo,i.portrait)).rgb*_DayTint.rgb*.92,i.c.r*smoothstep(.04,.12,i.portrait.y)*(1-smoothstep(.78,.86,i.portrait.y))),1));return rainOutput(float4(tex*i.c.rgb*(.43+.4*saturate(dot(N,L))+.19*N.y+_Flash)+float3(.65,.74,1)*_Solar.w*light*(.18*spec+.09*pow(1-saturate(dot(V,N)),3)),1));}
ENDCG
} } }
