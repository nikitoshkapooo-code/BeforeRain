p='Assets/Resources/Field.shader'
s=open(p).read().replace(' float4x4 _ShadeView;', ''' float4x4 _ShadeView,_MirrorVP;
 sampler2D _PoolView;
 float _Mirroring;
 float3 _BikeCenter;''').replace(' float d=distance',' if(_Mirroring>.5&&_Mode==0)discard;\n float d=distance')
s=s.replace('float wet=smoothstep(.73,.88,pool)*blend;', 'float wet=smoothstep(.62,.79,pool)*blend;')
s=s.replace(' normal.xy+=ripple*.58*_Storm;', ''' normal.xy+=ripple*.52*_Storm;
 normal.xy+=.036*sin(uv*83+_Clock*3)*wet;
 float4 reflected=mul(_MirrorVP,float4(i.w,1));
 float2 projected=reflected.xy/max(.001,reflected.w)*.5+.5+normal.xy*.013;
 float edge=saturate(14*min(min(projected.x,1-projected.x),min(projected.y,1-projected.y)));
 float3 scene=tex2D(_PoolView,projected).rgb;''')
s=s.replace('col=lerp(col,tex2D(_Sky,ruv).rgb*float3(.79,.65,.49),wet*(.095+.39*fresnel));','''float3 reflectedSky=lerp(tex2D(_Sky,ruv).rgb*float3(.58,.55,.49),scene,edge);
 float3 view=normalize(-I);
 float glint=pow(saturate(dot(normalize(view+normalize(float3(-.69,.23,1))),normalize(float3(normal.x*.25,1,normal.y*.25)))),85);
 col=lerp(col,reflectedSky,wet*(.29+.59*fresnel));
 col+=float3(.72,.72,.81)*glint*(.065+.36*wet)*saturation;
 col*=1-.56*exp(-dot(i.w-_BikeCenter,i.w-_BikeCenter)*2.8);
 col+=wet*.046*float3(.8,.87,1.15);''')
s=s.replace('col*=.94+.08*sin(i.w.z*.52+i.w.x*.71+_Clock*.23);','''float bankLight=.5+.5*sin(i.w.z*.132+i.w.x*.083+_Clock*.145);
 col*=.9+.15*bankLight;
 float rim=pow(saturate(dot(viewRay,normalize(float3(-.69,.22,1)))),14);
 if(_Mode==1||_Mode==2)col+=float3(.19,.132,.066)*rim*saturate(i.uv.y)*(1-shadow)*(1-_Storm);
 col+=float3(.058,.075,.105)*_Storm*smoothstep(1,27,d);
 col=pow(max(0,col),float3(.97,.965,.98));''')
open(p,'w').write(s)
p='Assets/Resources/Enduro.shader'
s=open(p).read().replace('float _DepthOnly','float3 _BikeCenter;float _Grime;float _DepthOnly').replace('float3 tex=tex2D(_MainTex,i.uv).rgb;', '''float3 tex=tex2D(_MainTex,i.uv).rgb;
float height=i.w.y-_BikeCenter.y;
float grit=frac(52.982*frac(dot(floor(i.uv*540),float2(.06711,.005837))));
float stain=saturate((_Grime*1.1-height+.19)*2.2)*smoothstep(.19,.49,grit);
tex=lerp(tex,float3(.21,.125,.082)*(.8+grit*.45),stain*.84);
tex*=lerp(float3(1,.96,.93),float3(.68,.76,.89),_Storm);
tex+=float3(.09,.123,.16)*pow(1-saturate(dot(N,V)),3);''')
open(p,'w').write(s)
