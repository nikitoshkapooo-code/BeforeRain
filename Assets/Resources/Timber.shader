Shader "Rain/Timber" {
 Properties { _MainTex("Timber",2D)="white"{} }
 SubShader { Cull Off Pass {
 CGPROGRAM
 #pragma vertex vert
 #pragma fragment frag
 #include "UnityCG.cginc"
#include "RainLight.cginc"
 sampler2D _MainTex,_Canopy;
 float _DepthOnly,_MapFog,_Storm,_Flash;float4 _DayTint;float4x4 _ShadeView;
 struct v {float4 p:SV_POSITION;float3 w:TEXCOORD0;float3 n:TEXCOORD1;float2 uv:TEXCOORD2;float h:TEXCOORD3;};
 v vert(appdata_full a){v i;i.p=UnityObjectToClipPos(a.vertex);i.w=mul(unity_ObjectToWorld,a.vertex).xyz;i.n=UnityObjectToWorldNormal(a.normal);i.uv=a.texcoord.xy;i.h=a.vertex.y;return i;}
 float4 frag(v i):SV_Target{
 if(_DepthOnly>.5)return float4(mul(_ShadeView,float4(i.w,1)).z/105,0,0,1);
 float3 n=normalize(i.n);
 float2 st=i.uv;
 if(st.x>1.5)st.x-=2;
 float3 col=rainPalette(tex2D(_MainTex,st)).rgb;
 float glass=step(1.5,i.uv.x)*smoothstep(.72,.94,min(col.r,min(col.g,col.b)));
 float seed=frac(abs(unity_ObjectToWorld._m23)*.314);
 float blue=smoothstep(.03,.17,col.b-col.r);
 float3 trim=seed<.33?col.bgr:seed<.61?col.rbg:col;
 col=lerp(col,trim,blue*.86)*lerp(float3(.82,.83,.85),float3(1.09,1,.92),seed);
 float3 q=mul(_ShadeView,float4(i.w,1)).xyz;
 float2 suv=q.xy/52+.5;
 float seen=smoothstep(-.17,.06,tex2D(_Canopy,suv).r*105-q.z);
 float edge=1-smoothstep(.38,.49,max(abs(suv.x-.5),abs(suv.y-.5)));
 float sun=saturate(dot(n,sunRay()))*lerp(1,seen,edge)*(1-.36*cloudCover(i.w.xz));
 float stains=sin(i.w.y*26+sin(i.w.x*3+i.w.z*4));
 col*=1-(.16+.065*stains)*(1-smoothstep(.05,1.35,i.w.y))*_Storm;
 float skyDot=saturate(dot(reflect(normalize(i.w-_WorldSpaceCameraPos),n),sunRay()));
 col+=float3(1,.83,.62)*pow(skyDot,32)*_Storm*.33*sun;
 col*=(_DayTint.rgb*(.64+.16*n.y+.59*sun)+_Flash)*lerp(.54,1,smoothstep(.0,.22,i.h));
 if(glass>0){
  float3 ray=reflect(normalize(i.w-_WorldSpaceCameraPos),n);
  float skyline=smoothstep(.03,.21,ray.y+.036*sin(63*ray.x));
  float3 reflected=lerp(float3(.069,.091,.109),float3(.33,.4,.51),skyline)*_DayTint.rgb;
  col=lerp(col,reflected+float3(1,.63,.24)*step(.49,seed)*saturate(1-_DayTint.g)*.79,glass);
 }
 float fog=1-exp(-distance(i.w,_WorldSpaceCameraPos.xyz)*_MapFog*.009);
 return rainOutput(float4(lerp(col,float3(.46,.51,.59)*_DayTint.rgb,saturate(fog)),1));}
 ENDCG
 }}
}
