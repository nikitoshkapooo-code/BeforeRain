Shader "Rain/Spray" {
SubShader {Tags{"Queue"="Transparent" "RenderType"="Transparent"} Blend SrcAlpha OneMinusSrcAlpha Cull Off ZWrite Off
Pass {
CGPROGRAM
#pragma vertex vert
#pragma fragment frag
#include "UnityCG.cginc"
#include "RainLight.cginc"
float4 _DayTint;
float _Flash,_BeamPower;
float3 _LampDir,_LampOrigin;
struct io{float4 p:SV_POSITION;float2 uv:TEXCOORD0;float4 c:COLOR;float3 w:TEXCOORD1;};
io vert(appdata_full a){io o;o.p=UnityObjectToClipPos(a.vertex);o.uv=a.texcoord.xy*2-1;o.c=a.color;o.w=mul(unity_ObjectToWorld,a.vertex).xyz;return o;}
float4 frag(io i):SV_Target{
 float falloff=saturate(1-dot(i.uv,i.uv));
 float3 d=i.w-_LampOrigin;
 float beam=smoothstep(.935,.995,dot(normalize(d),_LampDir))*_BeamPower*(1-smoothstep(4,20,length(d)));
 float3 sky=float3(.62,.69,.74)*_DayTint.rgb+_Flash*.55+float3(1,.86,.61)*beam*.69;
 return rainOutput(float4(sky,i.c.a*falloff*falloff));
}
ENDCG
}}}
