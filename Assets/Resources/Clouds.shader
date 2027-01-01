Shader "Rain/Clouds" {
 Properties { _MainTex("Sky",2D)="white"{} }
 SubShader {Tags{"Queue"="Background" "PreviewType"="Skybox" "RenderType"="Background"} Cull Off ZWrite Off
 Pass {
 CGPROGRAM
 float4 _DayTint;
#pragma vertex vert
 #pragma fragment frag
 #include "UnityCG.cginc"
#include "RainLight.cginc"
 sampler2D _MainTex;
 float _Storm,_Flash;
 struct io{float4 p:SV_POSITION;float3 d:TEXCOORD0;};
 io vert(float4 p:POSITION){io o;o.d=p.xyz;o.p=UnityObjectToClipPos(p);return o;}
 float4 frag(io i):SV_Target{
 float3 v=normalize(i.d);
 float2 uv=float2(atan2(v.x,v.z)*.159155+.58+_Time.y*.00032,.593+asin(v.y)*.2591);
 float3 s=rainPalette(tex2D(_MainTex,uv)).rgb;
 float l=saturate((dot(s,float3(.3,.55,.15))-.37)*1.6);
 float3 sky=lerp(float3(.105,.14,.26),float3(.72,.74,.96),l*l);
 sky+=float3(.2,.07,.07)*exp(-abs(v.y)*7)*l;
 float rim=pow(saturate(dot(v,sunRay())),9);
 sky+=float3(.38,.17,.052)*rim*(.32+l);
 float wisps=rainPalette(tex2D(_MainTex,uv*1.9-float2(_Time.y*.00089,0))).g;
 sky*=1+.34*(wisps-.49)*smoothstep(.03,.4,v.y);
 sky+=float3(.24,.17,.12)*rim*smoothstep(.58,.93,l);
 sky*=1-.53*_Storm;
 sky=lerp(lerp(float3(.32,.33,.46),float3(.18,.235,.31),_Storm),sky,smoothstep(.02,.135,v.y));
 return rainOutput(float4(sky*_DayTint.rgb+_Flash*(.52+l*.52),1));
 }
 ENDCG
 }
 }
}
