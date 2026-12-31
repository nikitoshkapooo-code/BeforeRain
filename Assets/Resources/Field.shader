Shader "Rain/Field" {
 Properties {
 _Ballast("Gravel road",2D)="gray"{}
 _Chips("Loose gravel",2D)="gray"{}
 _Chips_N("Gravel relief",2D)="gray"{}
 _MainTex("Surface",2D)="white"{}
 _Soil("Soil",2D)="white"{}
 _Floor("Floor",2D)="white"{}
 _A("Grass N",2D)="gray"{}
 _B("Mud N",2D)="gray"{}
 _C("Forest N",2D)="gray"{}
 _Sky("Reflection",2D)="gray"{}
 _Mode("Mode",Float)=0
 }
 SubShader { Tags {"Queue"="AlphaTest" "RenderType"="TransparentCutout"} Cull Off
 Pass {
 CGPROGRAM
 #pragma target 3.5
 float4 _DayTint; float _Night; float4 _Cars[4];
#pragma vertex vert
 #pragma fragment frag
 #include "UnityCG.cginc"
 float3 _RescuePoint;float _RescueLit;
 sampler2D _Peat,_PeatN;
 sampler2D _Ballast,_Chips,_Chips_N;
 sampler2D _MainTex,_Soil,_Floor,_A,_B,_C;
 sampler2D _TrackMap;float4 _TrackCenter;
 sampler2D _RutTiles; float4 _RutOrigin;
 sampler2D _Canopy,_Sky,_SaturationMap;
 float _MapFog,_MapLight,_RainDetail,_Mode,_Storm,_Flash,_DepthOnly,_Clock,_Breeze;
 float4x4 _ShadeView,_MirrorVP;
 sampler2D _PoolView;
 float _Mirroring;
 float3 _BikeCenter,_LampOrigin,_LampDir,_TailPoint;
 float4 _StemPath[48],_StemForce[48];float _StemTime;
 float _BeamPower,_Braking,_PeerPower;float3 _PeerOrigin,_PeerDir;
 float shade(float3 q,float bias){
  float2 uv=q.xy/52+.5;
  float edge=saturate((.495-max(abs(uv.x-.5),abs(uv.y-.5)))*9);
  if(edge<=0)return .08;
  float shadow=0;
  [unroll]for(int k=0;k<6;k++){
   float2 off=float2(cos(k*2.4),sin(k*2.4))*sqrt(k*2+.4)*(.00062-.000072*_RainDetail);
   float z=tex2Dlod(_Canopy,float4(uv+off,0,0)).r*105;
   shadow+=smoothstep(bias,bias+.08,q.z-z);
  }
  return lerp(.08,shadow/6,edge);
 }
 struct app {float4 brush:TEXCOORD1;float4 p:POSITION;float2 uv:TEXCOORD0;float4 c:COLOR;};
 struct v2f {float4 brush:TEXCOORD2;float4 p:SV_POSITION;float2 uv:TEXCOORD0;float4 c:COLOR;float3 w:TEXCOORD1;};
 v2f vert(app v){
 v2f o;float3 w=mul(unity_ObjectToWorld,v.p).xyz;
 float wave=sin(_Clock*1.52-w.z*.34-w.x*.48);
 float bend=.38*_Breeze+.36*wave+.19*sin(_Clock*2.56+w.x*.38-w.z*.21);
 if(_Mode==1 && v.brush.w>.9 && v.brush.z>.01){
  float2 root=v.brush.xy;
  float press=0;float2 dir=0;
  if(v.uv.y>.5 && distance(root,_WorldSpaceCameraPos.xz)<80){
   [loop]for(int j=0;j<48;j++){
    float4 f=_StemForce[j];float age=_StemTime-f.z;
    if(f.z<=0 || age>2.25)continue;
    float4 path=_StemPath[j];float2 seg=path.zw-path.xy;
    float2 d=root-path.xy;
    d-=seg*saturate(dot(d,seg)/max(.000001,dot(seg,seg)));
    float force=(1-smoothstep(.095,.38,length(d)))*(1-smoothstep(.28,2.25,age));
    if(force>press){press=force;dir=f.xy;}
   }
  }
  float h=v.brush.z*v.uv.y;
  float angle=press*1.43;
  w.xz+=h*(dir*sin(angle)+float2(bend,wave*.32)*.15*(1-press));
  w.y-=h*(1-cos(angle));
 }else if(_Mode==1||(_Mode==3&&v.c.g>v.c.b+.019)){
  float2 lookup=(w.xz-_TrackCenter.xy)/25.6+.501953;
  float flattened=tex2Dlod(_TrackMap,float4(lookup,0,0)).r*saturate(30*(.5-max(abs(lookup.x-.5),abs(lookup.y-.5))));
  w.y-=flattened*(.14+v.uv.y*.73);
  float flex=v.uv.y*v.uv.y*(_Mode==3?.078:.145);
  w.x+=flex*(bend+.24*sin(w.z*3.3+_Clock*5+w.x*4));
  w.z+=flex*.32*wave;
  float2 away=w.xz-_BikeCenter.xz;
  float crush=saturate(1-dot(away,away)*.65)*saturate(1-abs(w.y-_BikeCenter.y)*.45);
  w.xz+=away*flex*6*crush;
  w.y-=crush*flex*1.9;
 }else if(_Mode==2){
  float leaf=sin(w.y*4+w.x*4+_Clock*4.4+w.z*1.8);
  float amp=v.uv.y*v.uv.y;
  w.x+=amp*(.58*bend+.06*leaf);
  w.z+=amp*.17*wave;
  w.y+=amp*(.042*leaf-.09*bend*bend);
 }
  o.brush=v.brush;o.p=UnityWorldToClipPos(w);o.w=w;o.c=v.c;o.uv=v.uv;return o;
 }
 float4 frag(v2f i):SV_Target{
 if(_Mirroring>.5&&_Mode==0)discard;
 float d=distance(i.w,_WorldSpaceCameraPos);
 float3 q=mul(_ShadeView,float4(i.w,1)).xyz;
 float4 a=tex2D(_MainTex,i.uv);
 if(_Mode==1||_Mode==2)clip(a.a-lerp(.43,.21,saturate(d*.035)));
 if(_DepthOnly>.5)return float4(q.z/105,0,0,1);
 float shadow=shade(q,_Mode==0?.058:.104);
 float3 col;float slick=0;float2 distort=0;
 if(_Mode==0){
 float2 uv=i.w.xz;
 float2 tile=(floor(uv*.25)-_RutOrigin.xy+.5)/32;
 float covered=tex2Dlod(_RutTiles,float4(tile,0,0)).r;
 if(any(tile<0)||any(tile>=1))covered=0;
 clip(.5-abs(covered-i.c.b));
 float4 grass=tex2D(_MainTex,uv*.29);
 float3 mud=tex2D(_Soil,uv*.41).rgb;
 float3 woods=tex2D(_Floor,uv*.22).rgb;
 float n=tex2D(_MainTex,uv*.082).g;
 float path=abs(abs(i.uv.x+.025*sin(i.w.z*1.7)+.042*sin(i.w.z*1.08)+.045*sin(i.w.z*.69))-.81-.048*cos(i.w.z*.6));
 float t=abs(i.uv.x),z=i.w.z;
 float trail=min(abs(t-39-8*sin(z*.059)),min(abs(length(float2(t-84,(frac(z/160+.5)-.5)*128))-45),abs(frac((z+6*sin(t*.077))/160+.5)-.5)*160+max(0,t-135)));
 path=min(path,trail*.146);
 float verge=1-smoothstep(.22,.74,path);
 float soilNoise=tex2D(_Soil,uv*.145).r;
 float blend=1-smoothstep(.19,.42,path+.22*(soilNoise-.45)+(grass.r-.35)*.38+(n-.4)*.26);
 col=lerp(grass.rgb*float3(.75,.91,.69),woods*.64,i.uv.y);
 float moisture=tex2D(_SaturationMap,uv/40.96).r;
 float grit=tex2D(_Soil,uv*1.7).g;
 float saturation=saturate(.06+.18*_Storm+.13*moisture+(1-smoothstep(.16,.48,path))*(.13+.27*_Storm+.53*moisture));
 float pool=saturation-.14+.24*(moisture-.5)+.095*sin(uv.y*1.72+uv.x*2.7)+.043*sin(uv.x*8+uv.y*4)+.3*(.36-soilNoise)+.19*(.31-grit)-.29*path;
 float authored=saturate(dot(i.brush,float4(1,1,1,1)));
 float cut=saturate(i.brush.x+i.brush.y+i.brush.z);
 blend=lerp(blend,cut,authored);
 verge=lerp(verge,cut,authored);
 saturation=lerp(saturation,dot(i.brush,float4(.18+.31*_Storm,.86,1,.1+.2*_Storm)),authored);
 float wet=lerp(smoothstep(.57,.76,pool)*blend,i.brush.z+i.brush.y*smoothstep(.35,.8,moisture)*.65,authored);
 mud*=.76+.74*grit;
 col=lerp(col,mud*.72,verge*.36);
 col=lerp(col,mud*lerp(float3(1.14,1.04,.97),float3(.87,.67,.53),saturation)*(.88+.4*n),blend);
 float3 normal=normalize(lerp(lerp(tex2D(_A,uv*.29).xyz,tex2D(_C,uv*.22).xyz,i.uv.y),tex2D(_B,uv*.41).xyz,blend)*2-1);
 col*=max(.4,.83+dot(normal.xy,float2(.48,.33)))*(1-.37*i.uv.y);
 float groove=i.c.r,lip=i.c.g;
 float3 slope=normalize(cross(ddy(i.w),ddx(i.w)));
 slope*=sign(slope.y);
 normal.xy+=slope.xz*6;
 col=lerp(col,mud*float3(.46,.38,.35),saturate(groove+lip));
 col+=lip*float3(.21,.156,.11);
 col*=1-.56*groove+.23*lip+.28*dot(slope.xz,float2(.8,.6));
 wet=max(wet,groove*.67*smoothstep(.45,.88,saturation))*(1-lip);
 normal.xy*=lerp(1,.08,wet);
 float churned=saturate(2*(groove+lip));
 float3 bank=lerp(float3(.18,.102,.056),float3(.45,.32,.195),saturate(grit*1.8))*(.82+.7*mud.r);
 col=lerp(col,bank*(.66+.44*lip-.41*groove+.42*dot(slope.xz,float2(.76,.64))),churned);
 wet=lerp(wet,smoothstep(.56,.94,groove)*saturation,churned);
 col+=float3(.16,.18,.2)*saturation*pow(saturate(1-length(normal.xy-float2(.12,-.16))),10)*blend;
 float detailMask=blend*(1-smoothstep(3,14,d));
 float2 gritN=tex2D(_B,uv*2.35).xy*2-1;
 normal.xy+=detailMask*(gritN*.25+slope.xz*.78)*(1-wet);
 col*=1+detailMask*((grit-.33)*.43-.29*groove*(1-lip));
 float3 I=normalize(i.w-_WorldSpaceCameraPos);
 // Rain only perturbs the reflected ray, never the road or the puddle silhouette.
 float2 cell=uv*2.76;
 float2 id=floor(cell);
 float2 random=frac(sin(float2(dot(id,float2(17,61)),dot(id,float2(73,23))))*534.73);
 float2 offset=frac(cell)-.32-.36*random;
 float age=frac(_Time.y*.88+random.x);
 float wave=length(offset)-age*.61;
 float2 rainSlope=offset/max(.05,length(offset))*sin(wave*100)*saturate(1-abs(wave)*13)*saturate(1-2.2*age)*_Storm*.045*(1-smoothstep(4,14,d));
 if(z>=7200&&t<10)wet=0;
 slick=wet;distort=lerp(normal.xy,rainSlope,wet);
 float4 reflected=mul(_MirrorVP,float4(i.w,1));
 float2 projected=reflected.xy/max(.001,reflected.w)*.5+.5+rainSlope*.085;
 float edge=saturate(14*min(min(projected.x,1-projected.x),min(projected.y,1-projected.y)));
 float3 scene=tex2D(_PoolView,projected).rgb;
 float3 refl=reflect(I,normalize(float3(rainSlope.x,1,rainSlope.y)));
 float2 ruv=float2(atan2(refl.x,refl.z)*.15915+.58,.593+asin(clamp(refl.y,-1,1))*.2591);
 float fresnel=pow(1-saturate(-I.y),3);
 float3 reflectedSky=lerp(tex2D(_Sky,ruv).rgb*float3(.58,.55,.49),scene,edge);
 float3 view=normalize(-I);
 float glint=pow(saturate(dot(normalize(view+normalize(float3(-.69,.23,1))),normalize(float3(normal.x*.25,1,normal.y*.25)))),85);
 col=lerp(col,reflectedSky,wet*(.36+.6*fresnel));
 col+=float3(.72,.72,.81)*glint*(.065+.36*wet)*saturation;
 col*=1-.56*exp(-dot(i.w-_BikeCenter,i.w-_BikeCenter)*2.8);
 col+=float3(.28,.31,.39)*detailMask*saturation*(1-wet)*pow(saturate(dot(normalize(view+float3(-.5,.67,.55)),normalize(float3(normal.x*.55,1,normal.y*.55)))),22);
 col+=wet*.046*float3(.8,.87,1.15);
 col*=.9+.24*smoothstep(.23,.6,n);
 col*=1-.28*smoothstep(.82,1.72,abs(i.uv.x));
 float bendZ=max(0,z-700);
 float highway=abs(i.uv.x+.0038*bendZ*bendZ)/sqrt(1+.0076*.0076*bendZ*bendZ);
 float broken=soilNoise*2.7+n*1.6+grit*.56;
 float exitBlend=smoothstep(720,737,z)*(1-smoothstep(758,804,z+broken*4));
 if(z<1000 && (highway<9 || (exitBlend>0 && t<5))){
  float trailT=t;t=highway;
  float lanes=abs(t-3.68);
  float aa=clamp(fwidth(t),.012,.21);
  float border=(1-smoothstep(.058,.058+aa,abs(t-7.37)))*(1-exitBlend*(1-smoothstep(3,5,trailT)));
  float divider=1-smoothstep(.05,.05+aa,abs(t-.115));
  float dash=(1-smoothstep(.055,.055+aa,lanes))*(1-smoothstep(3.9,4.12,fmod(z+8192,10)));
  float stone=tex2D(_Floor,uv*2.7).g;
  float wear=saturate(.91+.25*grit-.18*stone);
  float3 asphalt=float3(.208,.215,.235)*(.72+stone*.51+grit*.28+n*.22);
  asphalt*=1-.15*exp(-pow(abs(abs(frac(t/3.68)*3.68-1.84)-.83)*2.65,2));
  asphalt=lerp(asphalt,float3(.95,.91,.79),max(border,dash)*wear);
  asphalt=lerp(asphalt,float3(1,.75,.32),divider*wear);
  float3 shoulder=float3(.39,.35,.32)*(.64+grit);
  float mask=1-smoothstep(7.58,8.48,t+(n-.45)*.55);
  float spur=exitBlend*(1-smoothstep(2.6,4.35,trailT+broken*.2));
  float3 spurCol=lerp(shoulder,asphalt,smoothstep(.18,.86,exitBlend+broken*.13-.21));
  col=lerp(col,spurCol,spur);
  col=lerp(col,lerp(asphalt,shoulder,smoothstep(7.56,7.88,t)*(1-spur)),mask*(1-smoothstep(966,1000,z)));
  t=trailT;
  slick=0;
 }else if(z>=3560 && z<7230 && t<4.2){
  float2 coarse=float2(uv.x*.8+uv.y*.6,uv.y*.8-uv.x*.6)*.285;
  float2 loose=uv*.58+float2(.21,.46);
  float3 road=tex2D(_Ballast,coarse).rgb;
  float3 chips=tex2D(_Chips,loose).rgb;
  float2 relief=tex2D(_Chips_N,loose).xy*2-1;
  float tracks=1-smoothstep(.11,.45,abs(t-.87+.18*(n-.38)+.054*sin(z*.58)));
  float scatter=saturate(.88-.45*tracks+.94*(soilNoise-.36)+.41*(n-.46));
  float3 gravel=lerp(road*float3(.94,1.08,1.15),chips*1.17,scatter);
  gravel*=clamp(1+dot(relief,float2(-.52,.38))*scatter,.55,1.4);
  gravel*=1.08-.21*tracks-.24*moisture+.34*(n-.43);
  gravel+=.07*pow(saturate(dot(normalize(float3(relief.x,1,relief.y)),normalize(view+float3(-.6,.6,.35)))),18);
  float fade=smoothstep(3570,3625,z+broken*4)*(1-smoothstep(7165,7222,z+broken*5));
  col=lerp(col,gravel,fade*(1-smoothstep(3,4.1,t+.7*(soilNoise-.26))));
  slick=.045*moisture;distort=relief;
 }
 if(z>=7170 && t<12){
  col=lerp(col,mud*float3(.53,.48,.31)*(.65+.54*grit)*(1-.36*groove),smoothstep(7170,7230,z+broken*4)*(1-smoothstep(3,8,t)));
  slick=0;
 }
 if(z>7200 && z<11950){
  float2 peatUV=i.w.xz*.19;
  float3 peat=tex2D(_Peat,peatUV).rgb;
  float2 micro=tex2D(_PeatN,peatUV).xy*2-1;
  float basin=1-smoothstep(42,65,abs(frac((z-7760)/1600+.5)-.5)*1600);
  float muck=max(basin*(1-smoothstep(26,42,t)),1-smoothstep(2,7,t));
  col=lerp(col,peat*float3(.28,.256,.214)*(.84+.38*micro.x)*(1-.57*groove),muck*.88);
  col+=muck*pow(saturate(dot(normalize(view+float3(-.46,.65,.38)),normalize(float3(micro.x*.44,1,micro.y*.44)))),17)*.13;
 }
 float yard=length(float2(i.uv.x,z-12000));
 if(yard<18)col=lerp(col,tex2D(_Ballast,uv*.27).rgb*(.84+.25*grit),1-smoothstep(11,16,yard+n));
 float forkDist=min(abs(z-1104),min(abs(z-3860),abs(z-5900)));
 if(forkDist<110){
  float bx=(z>3000?-24:24)*(1-smoothstep(25,110,forkDist));
  float sideDist=abs(i.uv.x-bx);
  float track=1-smoothstep(.15,.43,abs(sideDist-.85));
  col=lerp(col,mud*float3(.97,.89,.76)*(.84+grit*.58-track*.31),smoothstep(0,3,abs(bx))*(1-smoothstep(2.15,3.32,sideDist+soilNoise*.35)));
 }
 }else if(_Mode==4){
 col=i.c.rgb*a.rgb*(.82+tex2D(_A,i.uv).r*.74);
 
 }else if(_Mode==3){col=i.c.rgb;}
 else{

 col=a.rgb*i.c.rgb*lerp(.49,1.1,smoothstep(0,.64,i.uv.y));
 if(_Mode==1)col=col*1.44+float3(.06,.077,.038);
 if(_Mode==2) col=col*float3(.87,1.06,1.03)+float3(.019,.032,.042);
 }
 col*=lerp(float3(.99,.93,1.04),float3(.66,.77,.9),_Storm);
 col*=lerp(float3(1,.98,.95),float3(.45,.54,.69),shadow*(1-.38*_Storm));
 col+=_Flash*(.16+col*1.26);
 float mist=exp(-max(i.w.y+1,0)*.46)*smoothstep(8,67,d);
 col=lerp(col,float3(.37,.41,.53),mist*.33);
 float3 viewRay=normalize(i.w-_WorldSpaceCameraPos);
 float warm=pow(saturate(dot(viewRay,normalize(float3(-.69,.2,1)))),7);
 col+=float3(.091,.039,.022)*warm*(1-_Storm);
 float bankLight=.5+.5*sin(i.w.z*.132+i.w.x*.083+_Clock*.145);
 col*=.9+.15*bankLight;
 float rim=pow(saturate(dot(viewRay,normalize(float3(-.69,.22,1)))),14);
 if(_Mode==1||_Mode==2)col+=float3(.19,.132,.066)*rim*saturate(i.uv.y)*(1-shadow)*(1-_Storm);
 col+=float3(.058,.075,.105)*_Storm*smoothstep(1,27,d);
 col=pow(max(0,col),float3(.97,.965,.98));
 
 if(_RainDetail>1.5 && _Mirroring<.5 && d>3 && _Mode!=1){
  float3 from=mul(_ShadeView,float4(_WorldSpaceCameraPos,1)).xyz;
  float3 along=(q-from)*min(1,23/d);
  float litAir=0;
  [unroll] for(int j=0;j<6;j++){
   float3 probe=from+along*((j+.5)/6);
   float2 suv=probe.xy/52+.5;
   float gap=tex2Dlod(_Canopy,float4(suv,0,0)).r*105-probe.z;
   litAir+=smoothstep(-.4,.4,gap)*saturate((.5-max(abs(suv.x-.5),abs(suv.y-.5)))*12);
  }
  col+=lerp(float3(1,.79,.55),float3(.59,.76,1),_Storm)*litAir*.014*smoothstep(3,23,d)*(.44+warm);
 }
 col=col*(1.07+.045*_Storm)+float3(.012,.016,.024)*(1-saturate(col*3));
 float3 albedoLit=col;col*=_DayTint.rgb;
 if(_Mode==0 && i.w.z<1000 && d<90){
  [unroll] for(int ci=0;ci<4;ci++){
   float4 car=_Cars[ci];float2 delta=i.w.xz-car.xy;
   float ahead=dot(delta,car.zw);
   float across=abs(dot(delta,float2(car.w,-car.z)));
   col*=1-.56*(1-smoothstep(.72,1.28,across))*(1-smoothstep(1.67,2.52,abs(ahead)));
   float beam=smoothstep(2,3.8,ahead)*(1-smoothstep(6,23,ahead));
   float r=abs(across-.63)/max(.3,.22*ahead);
   col+=float3(1,.84,.59)*beam*exp(-r*r)*_Night*(.068+albedoLit*.7);
   col+=float3(.12,.009,.002)*_Night*(1-smoothstep(.6,1.3,across))*(1-smoothstep(0,1.6,abs(ahead+2.25)));
  }
 }
 if(_BeamPower>0 && d<40){
  float3 toHit=i.w-_LampOrigin;
  float forwardDist=dot(toHit,_LampDir);
  float3 crossRay=toHit-forwardDist*_LampDir;
  float spread=max(.15,.16+forwardDist*.34);
  float radial=(dot(crossRay,crossRay)+crossRay.y*crossRay.y*2.7)/(spread*spread);
  float cone=exp(-radial*1.17)*smoothstep(0,.55,forwardDist)*(1-smoothstep(10,32,forwardDist));
  float3 lamp=float3(1,.808,.53)*_BeamPower;
  col+=lamp*cone*(lerp(.16,.045,_Night)+1.23*albedoLit);
  float3 eyeDir=normalize(_WorldSpaceCameraPos-i.w);
  float3 h=normalize(eyeDir-normalize(toHit));
  float3 nL=normalize(float3(distort.x*.14,1,distort.y*.14));
  col+=lamp*slick*pow(saturate(dot(nL,h)),72)*cone;
  float3 dtail=i.w-_TailPoint;
  col+=float3(.39,.019,.005)*(.23+.77*_Braking)*exp(-dot(dtail,dtail)*1.6);
 }
 if(_PeerPower>0 && d<40){
  float3 toHit=i.w-_PeerOrigin;
  float forwardDist=dot(toHit,_PeerDir);
  float3 crossRay=toHit-forwardDist*_PeerDir;
  float spread=max(.15,.16+forwardDist*.34);
  float radial=(dot(crossRay,crossRay)+crossRay.y*crossRay.y*2.7)/(spread*spread);
  float cone=exp(-radial*1.17)*smoothstep(0,.55,forwardDist)*(1-smoothstep(10,32,forwardDist));
  float3 lamp=float3(1,.808,.53)*_PeerPower;
  col+=lamp*cone*(lerp(.16,.045,_Night)+1.23*albedoLit);
  float3 eyeDir=normalize(_WorldSpaceCameraPos-i.w);
  float3 h=normalize(eyeDir-normalize(toHit));
  float3 nL=normalize(float3(distort.x*.14,1,distort.y*.14));
  col+=lamp*slick*pow(saturate(dot(nL,h)),72)*cone;
 }
 if(_BeamPower>0 && _Mirroring<.5 && dot(viewRay,_LampDir)>.32){
  float3 origin=_WorldSpaceCameraPos-_LampOrigin;
  float start=max(0,-dot(origin,_LampDir));
  float stepLen=min(26,max(0,d-start))/10;
  float scatter=0;
  [unroll] for(int si=0;si<10;si++){
   float3 q=origin+(start+(si+.5)*stepLen)*viewRay;
   float axial=dot(q,_LampDir);
   float3 side=q-axial*_LampDir;
   float radius=max(.13,.14+.28*axial);
   float density=saturate(1-(dot(side,side)+1.55*side.y*side.y)/(radius*radius));
   scatter+=density*density*saturate(axial)*saturate(1-axial/25);
  }
  col+=float3(1,.84,.59)*scatter*stepLen*_BeamPower*(.005+.009*_Storm+.003*min(_MapFog,4));
 }
 if(_RescueLit>.5){
   float3 toBeacon=i.w-_RescuePoint;
   float pulse=.14+.86*smoothstep(.86,.99,dot(normalize(toBeacon.xz+.0001),float2(cos(_Time.y*2),sin(_Time.y*2))));
   col+=float3(1,.72,.26)*pulse*exp(-length(toBeacon)*.12);
 }
 col*=max(.2,_MapLight);
 float fog=1-exp(-pow(d*max(.2,_MapFog)*lerp(.0095,.021,_Storm),1.6));
 if(i.w.z>7200&&i.w.z<11950){
  float wisps=sin(i.w.x*.23+_Time.y*.29)+sin(i.w.z*.36+i.w.x*.14-_Time.y*.19);
  float mist=(1-smoothstep(-.4,1.9,i.w.y-_WorldSpaceCameraPos.y+1.6+wisps*.34))*smoothstep(3,29,d)*.38;
  col=lerp(col,float3(.36,.43,.45)*_DayTint.rgb,mist);
 }
 return float4(lerp(col,lerp(float3(.35,.37,.52),float3(.23,.29,.36),_Storm)*_DayTint.rgb+_Flash*.56,fog),1);
 }
 ENDCG
 }
 }
}
