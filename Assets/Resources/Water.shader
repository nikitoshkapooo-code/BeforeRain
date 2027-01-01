Shader "Rain/Drops" {
 SubShader {Tags {"Queue"="Transparent" "RenderType"="Transparent"} Blend SrcAlpha OneMinusSrcAlpha Cull Off ZWrite Off
 Pass {
 CGPROGRAM
 #pragma vertex vert
 #pragma fragment frag
 #include "UnityCG.cginc"
#include "RainLight.cginc"
 struct io{float4 p:SV_POSITION;float2 uv:TEXCOORD0;float3 w:TEXCOORD1;};
 io vert(appdata_base v){io o;o.p=UnityObjectToClipPos(v.vertex);o.w=mul(unity_ObjectToWorld,v.vertex).xyz;o.uv=v.texcoord;return o;}
 float _Flash,_BeamPower;float3 _LampOrigin,_LampDir;
 float4 frag(io i):SV_Target{float3 rel=i.w-_LampOrigin; float beam=_BeamPower*smoothstep(.93,.994,dot(normalize(rel),_LampDir))*(1-smoothstep(6,19,length(rel)));return rainOutput(float4(lerp(float3(.73+_Flash,.83+_Flash,1),float3(1,.91,.72),beam),(.23+.63*beam)*smoothstep(.55,2.1,i.p.w>0?1/i.p.w:8)*saturate(1-abs(i.uv.x-.5)*2)*sin(3.14159*i.uv.y)));}
 ENDCG
 }
 }
}
