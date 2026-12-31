Shader "Rain/Timber" {
 Properties { _MainTex("Timber",2D)="white"{} }
 SubShader { Cull Off Pass {
 CGPROGRAM
 #pragma vertex vert
 #pragma fragment frag
 #include "UnityCG.cginc"
 sampler2D _MainTex;
 float _DepthOnly,_MapFog,_Storm,_Flash;float4 _DayTint;float4x4 _ShadeView;
 struct v {float4 p:SV_POSITION;float3 w:TEXCOORD0;float3 n:TEXCOORD1;float2 uv:TEXCOORD2;float h:TEXCOORD3;};
 v vert(appdata_full a){v i;i.p=UnityObjectToClipPos(a.vertex);i.w=mul(unity_ObjectToWorld,a.vertex).xyz;i.n=UnityObjectToWorldNormal(a.normal);i.uv=a.texcoord.xy;i.h=a.vertex.y;return i;}
 float4 frag(v i):SV_Target{
 if(_DepthOnly>.5)return float4(mul(_ShadeView,float4(i.w,1)).z/105,0,0,1);
 float3 n=normalize(i.n);
 float3 col=tex2D(_MainTex,i.uv).rgb;
 float seed=frac(abs(unity_ObjectToWorld._m23)*.314);
 float blue=smoothstep(.03,.17,col.b-col.r);
 float3 trim=seed<.33?col.bgr:seed<.61?col.rbg:col;
 col=lerp(col,trim,blue*.86)*lerp(float3(.82,.83,.85),float3(1.09,1,.92),seed);
 float sun=saturate(dot(n,normalize(float3(-.6,.8,.36))));
 col*=(_DayTint.rgb*(.64+.16*n.y+.59*sun)+_Flash)*lerp(.54,1,smoothstep(.0,.22,i.h));
 float fog=1-exp(-distance(i.w,_WorldSpaceCameraPos.xyz)*_MapFog*.009);
 return float4(lerp(col,float3(.46,.51,.59)*_DayTint.rgb,saturate(fog)),1);}
 ENDCG
 }}
}
