using UnityEngine;
using System.Collections.Generic;
using static UnityEngine.Mathf;

// World-space basins, independent of the old winding road.
static class Backwater {
 public static readonly string[] Names={"Затопленный кордон","Лесосплав","Размытый мост"};
 public static float Z(int c)=>7760+1600*c;
 static readonly float[] levels={Verge.Base(0,7760),Verge.Base(0,9360),Verge.Base(0,10960)};
 public static float Level(int c)=>levels[c];
 public static int Zone(float z){
  if(z<7696||z>11024)return -1;
  int i=RoundToInt((z-7760)/1600);
  return Abs(z-Z(i))<64?i:-1;
 }
 public static float Edge(float x,float d)=>1-SmoothStep(0,1,InverseLerp(38,60,Max(Abs(x)*1.31f,Abs(d))));
 public static float Bar(int c,float d)=>(c==1?-1:1)*12*Sin(PI*Clamp01((d+40)/80))+2*Sin(.21f*d);
 public static float Deck(float x,float d)=> (1-SmoothStep(0,1,InverseLerp(1.05f,1.58f,Abs(x))))*
   (1-SmoothStep(0,1,InverseLerp(12,18,Abs(d))))*SmoothStep(0,1,InverseLerp(1.6f,3.3f,Abs(d)));
 static float Distance(float x,float z,float ax,float az,float bx,float bz){
  var line=new Vector2(bx-ax,bz-az);var p=new Vector2(x-ax,z-az);
  return (p-line*Clamp01(Vector2.Dot(line,p)/line.sqrMagnitude)).magnitude;
 }
 public static float Ground(float x,float z,float h,int c){
  float d=z-Z(c);x+=Verge.Bend(z)-Verge.Bend(Z(c));
  float w=Edge(x,d);if(w<=0)return h;
  float noise=PerlinNoise(x*.156f+51,d*.175f+87);
  float relief=PerlinNoise(x*.075f+9,d*.052f+10);
  float depth=.87f-.59f*relief-.22f*noise;
  float bank=SmoothStep(0,1,InverseLerp(25,36,Abs(x)+noise*5));
  float dry=1-SmoothStep(0,1,InverseLerp(1.1f,4.7f,Abs(x-Bar(c,d))));
  float bed=-depth+bank*1.04f+.13f*Sin(.64f*d+.7f*x)*noise;
  bed=Lerp(bed,.19f*noise-.122f,dry);
  if(c==0){
   float ramp=1-SmoothStep(0,1,InverseLerp(1.7f,4.6f,Abs(x+5)));
   bed=Lerp(bed,Lerp(-.94f,.18f,SmoothStep(0,1,InverseLerp(-15,-8,d))),ramp*(1-SmoothStep(0,1,InverseLerp(7,12,Abs(d+13)))));
  }
  if(c==0){
   // A shallow horseshoe via the south bank, away from the rescue winch.
   float track=Min(Distance(x,d,-17,-21,-8,-32),Distance(x,d,-8,-32,17,-32));
   track=Min(track,Min(Distance(x,d,17,-32,26,-16),Distance(x,d,26,-16,26,14)));
   track=Min(track,Distance(x,d,26,14,21,20));
   bed=Lerp(bed,.16f*noise-.055f,1-SmoothStep(0,1,InverseLerp(1.42f,3.8f,track)));
  }
  if(c==2)bed=Lerp(bed,.52f-.019f*Cos(3*d),Deck(x,d));
  if(c==1){
   for(int j=0;j<3;j++){
    float q=d+25-j*24;
    if(Abs(q)<1&&Abs(x-Bar(c,d))<2.35f)bed+=.235f*Exp(-q*q*13);
   }
  }
  float launch=Max(Abs(x-(c==0?-5:c==1?-8:0))*1.65f,Abs(d+32));
  bed=Lerp(bed,.195f+.035f*noise,1-SmoothStep(0,1,InverseLerp(2,7,launch)));
  return Lerp(h,Level(c)+bed,w);
 }
}
public partial class Walk {
 readonly Dictionary<string,Mesh> swampMeshes=new();
 readonly Dictionary<string,Material> swampMats=new();
 Material MireMat(string key){
  if(swampMats.TryGetValue(key,out var m))return m;
  m=new Material(Resources.Load<Shader>("MireProp")){mainTexture=Tex(key)};
  m.SetFloat("_Van",key=="MarshEnamel"?1:0);
  swampMats[key]=m;return m;
 }
 Transform Scan(Transform parent,string name,Vector3 p,Vector3 angle,Vector3 size){
  bool van=name=="MarshVan";
  if(!swampMeshes.TryGetValue(name,out var mesh)){
   using var r=new System.IO.BinaryReader(new System.IO.MemoryStream(Resources.Load<TextAsset>(name).bytes));
   int n=r.ReadInt32();var ids=new int[r.ReadInt32()];
   var v=new Vector3[n];var normals=new Vector3[n];var uv=new Vector2[n];var colors=new Color32[n];
   Vector3 V()=>new(r.ReadSingle(),r.ReadSingle(),r.ReadSingle());
   for(int i=0;i<n;i++){
    v[i]=V();normals[i]=V();uv[i]=new Vector2(r.ReadSingle(),r.ReadSingle());
    colors[i]=van?new Color(r.ReadSingle(),r.ReadSingle(),r.ReadSingle()):Color.white;
   }
   for(int i=0;i<ids.Length;i++)ids[i]=r.ReadInt32();
   mesh=new Mesh{name=name,vertices=v,normals=normals,uv=uv,colors32=colors,triangles=ids};
   mesh.UploadMeshData(true);swampMeshes.Add(name,mesh);
  }
  var o=new GameObject(name);o.transform.SetParent(parent,false);
  o.transform.SetPositionAndRotation(p,Quaternion.Euler(angle));o.transform.localScale=size;
  o.AddComponent<MeshFilter>().sharedMesh=mesh;
  o.AddComponent<MeshRenderer>().sharedMaterial=MireMat(van?"MarshEnamel":name);
  return o.transform;
 }
 readonly List<RaftLog> flotsam=new();
 class RaftLog {public Transform tr;public Vector3 origin,speed;public float angle,spin,phase;}
 Transform marshVan;
 float vanPull,vanSpeed;
 bool hauling;
 void Basin(GameObject sector,int index){
  int c=Backwater.Zone(index*32+16);
  if(c<0||index*32+16!=Backwater.Z(c))return;
  float z0=Backwater.Z(c),y=Backwater.Level(c);
  Vector3 center=new Vector3(Verge.Bend(z0),y,z0);
  Vector3 P(float x,float h,float z)=>center+new Vector3(x,h,z);
  Transform root=sector.transform;
  if(Application.isPlaying){MarshAir(root,center,false);MarshAir(root,center,true);}
  var build=new Dictionary<string,List<CombineInstance>>();
  void Beam(string mat,Vector3 pos,Vector3 size,float roll=0,float yaw=0){
   if(!build.TryGetValue(mat,out var parts))build[mat]=parts=new List<CombineInstance>();
   parts.Add(new CombineInstance{mesh=Resources.GetBuiltinResource<Mesh>("Cube.fbx"),transform=Matrix4x4.TRS(pos,Quaternion.Euler(0,yaw,roll),size)});
  }
  void Pier(float x,float d,float height,float tilt){
   Scan(root,"Jetty",P(x,height,d),new Vector3(tilt,0,0),Vector3.one);
   for(int s=-1;s<=1;s+=2)Beam("MireBark",P(x+s*1.06f,height-.43f,d),new Vector3(.18f,2.4f,.19f),s*3);
  }
  if(c==0){
   marshVan=Scan(root,"MarshVan",P(-5,-.94f,-15),new Vector3(8,0,8),Vector3.one);
   for(int k=0;k<2;k++){
    float x=k==0?-17:21,d=k==0?-8:13;
    for(int s=-1;s<=1;s+=2){
     for(int j=-1;j<=1;j++){
      Beam("MireBark",P(x+s*2.25f,0,d+j*2),new Vector3(.27f,2.2f,.29f),s*3);
      Beam("MireBoards",P(x+j*1.68f,2,d+s*2.13f),new Vector3(1.66f,2.54f,.13f),j);
     }
     Beam("MireBoards",P(x+2.42f*s,2,d),new Vector3(.12f,2.54f,4.32f));
     Beam("TinRoof",P(x+s*1.41f,3.57f,d),new Vector3(3.21f,.14f,5.6f),-s*24);
     for(int j=-1;j<=1;j++)Beam("MireBark",P(x+s*1.27f,3.36f,d+j*2.34f),new Vector3(3.14f,.18f,.18f),-s*24);
    }
    Beam("MireBoards",P(x,.78f,d),new Vector3(5.5f,.24f,5.2f));
    Beam("TinRoof",P(x+1.6f,3.97f,d+.76f),new Vector3(.25f,2.15f,.25f),3);
    Beam("MireBark",P(x-.6f,1.91f,d-2.27f),new Vector3(1.08f,2.17f,.17f),-5,11);
    for(int i=0;i<4;i++)Pier(x,d-3.55f-2.18f*i,.78f-.1f*i,-3);
   }
  }
  if(c==2){
   for(int s=-1;s<=1;s+=2){
    for(int j=0;j<5;j++)Pier(0,s*(3.92f+2.18f*j),.51f,0);
    Pier(0,s*1.99f,-.21f,-s*44);
    for(int k=0;k<8;k++){
     Beam("MireBoards",P(-1.07f+k*.301f,.25f+.26f*Sin(k*7),s*2.83f),new Vector3(.195f,.143f,1.44f),k*17,29*Cos(k));
    }
    for(int j=0;j<2;j++){
     float x=j==0?-1.14f:1.14f;
     Beam("MireBoards",P(x,1.18f,s*9.51f),new Vector3(.11f,.17f,9.3f));
     Beam("MireBoards",P(x,.89f,s*9.51f),new Vector3(.11f,.08f,9.3f));
     Beam("MireBark",P(x,.26f,s*4.92f),new Vector3(.19f,3.8f,.17f),s*11);
    }
    for(int j=0;j<2;j++)Beam("MireBark",P(j*2.2f-1.1f,.16f,1.05f*s),new Vector3(.21f,.2f,3.9f),19*s,26*s);
   }
  }
  foreach(var pair in build){
   var part=new GameObject(pair.Key);part.transform.SetParent(root,false);
   var m=new Mesh();m.CombineMeshes(pair.Value.ToArray());
   part.AddComponent<MeshFilter>().sharedMesh=m;
   part.AddComponent<MeshRenderer>().sharedMaterial=MireMat(pair.Key);
   part.AddComponent<MireCleanup>().owned=m;
  }
  for(int j=0;j<5;j++){
   var pos=P((j%2==0?1:-1)*(9+j*2),0,-28+j*14);
   pos.y=Verge.Alt(pos.x-Verge.Bend(pos.z),pos.z);
   Scan(root,"RotStump",pos+Vector3.up*.21f,new Vector3(0,j*68,0),Vector3.one*1.32f);
   if(j%2==0)Scan(root,"BlackSnag",pos+Vector3.up*.17f,new Vector3(0,37*j,8),Vector3.one);
  }
  if(c==1)for(int j=0;j<3;j++){
   float d=-25+j*24;
   Scan(root,"DriftLog",P(Backwater.Bar(c,d),.081f,d),Vector3.zero,new Vector3(1.51f,1.1f,1.1f));
  }
  for(int j=0;j<(c==1?7:3);j++){
   var o=P((j%2==0?1:-1)*(c==1?5:12),0,-24+j*(c==1?8:21));
   var tr=Scan(root,"DriftLog",o,Vector3.zero,Vector3.one);
   flotsam.Add(new RaftLog{tr=tr,origin=o,angle=j*43,phase=j*1.75f});
  }
 }
}
public partial class Walk {
 AudioSource frogs,warbler,midge;
 string mireTip;
 float rescueUntil;
 void MarshSounds(float dt){
  float wet=Clamp01((z-7180)/60)*Clamp01((11970-z)/80);
  if(!frogs&&wet>0){frogs=Sound("Frogs",true);warbler=Sound("Warbler",true);midge=Sound("Midge",true);}
  if(!frogs)return;
  float gain=mute?0:wet*Clamp01(1-Abs(velocity)*.051f);
  frogs.volume=MoveTowards(frogs.volume,gain*(.26f+.27f*nightLevel),dt*.5f);
  warbler.volume=MoveTowards(warbler.volume,gain*(1-nightLevel)*.38f,dt*.35f);
  midge.volume=MoveTowards(midge.volume,gain*.065f*Max(0,Sin(Time.time*.71f))*Clamp01(1-Abs(velocity)*.25f),dt*.18f);
  midge.panStereo=.72f*Sin(Time.time*1.7f);
 }
 void Drift(float dt){
  for(int j=flotsam.Count-1;j>=0;j--){
   var log=flotsam[j];
   if(!log.tr){flotsam.RemoveAt(j);continue;}
   if(Abs(log.origin.z-z)>65)continue;
   var pos=log.tr.position;
   var axis=Quaternion.Euler(0,log.angle,0)*Vector3.right;
   float bed=Verge.Alt(pos.x-Verge.Bend(pos.z),pos.z);

   float wave=Sin(Time.time*1.9f+log.phase);
   log.speed.y+=(Max(bed+.13f,log.origin.y+.026f*wave)-pos.y)*dt*28;
   log.speed.y*=Exp(-dt*5);
   var drift=(log.origin-pos)*.12f+new Vector3(.085f*weather.gust,0,wave*.061f);
   drift.y=0;log.speed+=drift*dt;
   if(riding&&Abs(z-pos.z)<3){
    var diff=pit.root.position-pos;diff.y=0;
    float along=Clamp(Vector3.Dot(diff,axis),-1.47f,1.47f);
    var arm=axis*along;
    float dist=(diff-arm).magnitude;
    if(dist<.81f&&Abs(pit.root.position.y-pos.y)<1){
     var n=(diff-arm).normalized;
     float closing=Vector3.Dot(log.speed+Vector3.Cross(Vector3.up*log.spin,arm)-new Vector3(momentum.x,0,momentum.y),n);
     float push=Clamp((.81f-dist)*8+closing,0,6)*.74f/(1+along*along);
     log.speed-=n*push;log.spin-=Vector3.Cross(arm,n*push).y;
     log.speed.y-=dt*4;
     var dv=Flat(n)*push*.31f;scm?.Contact(Vector2.zero,dv);momentum+=dv;
    }
   }
   log.speed*=Exp(-dt*.98f);log.spin*=Exp(-dt*1.53f);log.angle+=log.spin*dt*Rad2Deg;
   pos+=log.speed*dt;pos.y=Max(bed+.092f,pos.y);
   log.tr.SetPositionAndRotation(pos,Quaternion.Euler(0,log.angle,2*wave));
  }
 }
 void BackwaterTick(float dt){
  MarshSounds(dt);Drift(dt);
  int c=Backwater.Zone(z);
  mireTip=null;
  if(c<0){if(hauling)DropVan();return;}
  float d=z-Backwater.Z(c);
  mireTip=Backwater.Names[c]+"   ·   "+(c==1?"Ищи мелководье за корягами":c==2?"Обрыв настила  ·  брод правее":"Вытащи УАЗ к сухому берегу");
  if(c!=0||!marshVan)return;
  var pos=VanPoint();
  marshVan.SetPositionAndRotation(pos,Quaternion.Euler(8-12*vanPull,0,8*(1-vanPull)));
  if(vanPull>=1){mireTip=Time.time<rescueUntil?"УАЗ на берегу   ·   Спасение завершено":"Затопленный кордон   ·   УАЗ спасён";return;}
  if(!riding||crash){if(hauling)DropVan();return;}
  var hook=pit.root.TransformPoint(new Vector3(0,.64f,-.7f));
  var eyelet=pos+new Vector3(0,1.03f,2.19f);
  float distance=Vector3.Distance(hook,eyelet);
  bool range=distance<6.2f&&hook.z>eyelet.z&&Abs(velocity)<1.9f;
  if(!hauling&&distance<15)mireTip=range?"K   Закрепить трос на УАЗе":"Подъедь к капоту со стороны моста и остановись";
  if(!checkMode&&Input.GetKeyDown(KeyCode.K)){
   if(hauling){DropVan();return;}
   if(range&&towRole==0)AttachVan(distance);
  }
  if(!hauling)return;
  if(distance>9||towRole!=0){DropVan();return;}
  Winch((Input.GetKey(KeyCode.I)?1:0)-(Input.GetKey(KeyCode.U)?1:0),dt);
  PullVan(hook,eyelet,dt);
  mireTip=$"УАЗ {vanPull:P0}  ·  {tension:0} Н  ·  U тянуть   I ослабить   K снять";
 }
 Vector3 VanPoint()=>new(Verge.Bend(7760)-5,Backwater.Level(0)+Lerp(-.94f,.18f,SmoothStep(0,1,vanPull)),7745+7*vanPull);
 void AttachVan(float length){SetTow(0,towStamp+1);hauling=true;ropeLength=Clamp(length,1.15f,6);}
 void DropVan(){hauling=false;SetTow(0,towStamp+1);}
 void PullVan(Vector3 a,Vector3 b,float dt){
  SolveTow(a,b,true,dt);
  if(!hauling)return;
  float axial=Clamp01((a-b).normalized.z);
  vanSpeed=Clamp(vanSpeed+(axial*tension-(830-310*vanPull)-vanSpeed*630)*dt/1620,0,1.28f);
  vanPull=Min(1,vanPull+vanSpeed*dt/7);
  if(vanPull>=1){DropVan();rescueUntil=Time.time+9;}
 }
}
public partial class Verge {
 void FloodedWood(int index){
  int c=Backwater.Zone(index*32+16);if(c<0)return;
  float mid=Backwater.Z(c),cx=Bend(mid);
  void Block(float x,float z,float r){if(FloorToInt((mid+z)/32)==index)trunks.Add(new Vector3(cx+x,r,mid+z));}
  if(c==0){
   foreach(var post in new[]{new Vector2(-14,-28),new Vector2(-9,-34),new Vector2(1,-34),new Vector2(12,-34),new Vector2(21,-29),new Vector2(27,-19),new Vector2(28,-9),new Vector2(28,1),new Vector2(28,12),new Vector2(25,19)}){
    if(FloorToInt((mid+post.y)/32)!=index)continue;
    var bottom=new Vector3(cx+post.x,Backwater.Level(0)-1,mid+post.y);
    Rod(bottom,bottom+Vector3.up*2,.056f,new Color(.3f,.21f,.09f));
    Rod(bottom+Vector3.up*2,bottom+Vector3.up*2.35f,.078f,new Color(.03f,1,.65f));
   }
  }
  if(c==0){Block(-17,-8,2.88f);Block(21,13,2.88f);}
  for(int j=0;j<5;j++)Block((j%2==0?1:-1)*(9+j*2),-28+j*14,.53f);
  for(int i=0;i<75;i++){
   float z=index*32+R(.2f,31.8f),x=R(5,32)*(i%2==0?1:-1);
   if(c==0&&(Abs(z-mid+32)<3||Abs(x-26)<3))continue;
   if(Abs(x-Backwater.Bar(c,z-mid))<3||Abs(x+5)<2.7f&&c==0)continue;
   var p=Point(cx+x-Bend(z),z);
   if(i%4==0&&Abs(x)>9&&!(c==0&&((Abs(x+17)<3&&Abs(z-mid+8)<12)||(Abs(x-21)<3&&Abs(z-mid-13)<12)))){
    var tip=p+new Vector3(R(-1,1),R(3,10),.12f);
    Rod(p,tip,.14f,new Color(.15f,.12f,.09f));
    Limb(tip-Vector3.up*1.65f,tip+Vector3.right*.75f,.075f,.012f);
    Block(x,z-mid,.16f);
   }
   for(int n=0;n<10;n++){
    var start=p+new Vector3(R(-.62f,.62f),-.22f,R(-.4f,.4f));
    var end=start+new Vector3(R(-.32f,.32f),R(.84f,1.91f),.1f);
    Rod(start,end,.014f,new Color(.34f,.39f,.135f),3);
    if(n%4==0)Rod(end,end+Vector3.up*.21f,.035f,new Color(.24f,.124f,.045f),4);
   }
  }
 }
}
public partial class Walk {
 System.Collections.IEnumerator Tour(){
  for(int i=0;i<3;i++){
   StartSection(8+i);testing=true;benchGas=0;hour=13;
   yield return new WaitForSecondsRealtime(.42f);
   Debug.Log($"BASIN spawn {i} water {TrailLayout.Depth(offset,z)} stuck {stuck}");
   float center=Backwater.Z(i);
   var p=new Vector3(Verge.Bend(center),Backwater.Level(i),center);
   var look=i==0?p+new Vector3(-5,1,-15):p;
   eye.transform.position=i==0?p+new Vector3(-10,2.1f,-21):p+new Vector3(-3,3,-14);
   eye.transform.LookAt(look);Capture("flood"+i);
   if(i==0){
    eye.transform.position=p+new Vector3(-1,1.72f,-9);
    eye.transform.LookAt(p+new Vector3(-6,1,-15));Capture("van");
    var anchor=VanPoint()+new Vector3(0,1.03f,7.9f);
    AttachVan(5.71f);
    for(int j=0;j<700&&hauling;j++){
     Winch(-1,1f/60);
     momentum=Vector2.zero;
     anchor.z+=.009f;
     PullVan(anchor,VanPoint()+new Vector3(0,1.03f,2.19f),1f/60);
    }
    Debug.Log($"RESCUE {vanPull} attached {hauling}");
   }
   if(i==1){
    var log=flotsam[0];var prev=log.tr.position;log.angle=0;
    var old=pit.root.position;float oldZ=z;
    z=prev.z-.56f;pit.root.position=prev+new Vector3(.84f,0,-.56f);
    momentum=new Vector2(0,4);Drift(1f/60);
    Debug.Log($"BASIN log speed {log.speed.magnitude} spin {log.spin}");
    pit.root.position=old;z=oldZ;
   }
   Debug.Log($"BASIN {i} water {TrailLayout.Depth(0,center)} logs {flotsam.Count}");
  }
  Debug.Log("DONE");Application.Quit();
 }
}
public partial class Walk {
 Material veil,flies;
 void MarshAir(Transform parent,Vector3 center,bool insect){
  var o=new GameObject(insect?"Комары":"Дымка");o.layer=2;
  o.transform.SetParent(parent,false);o.transform.position=center+Vector3.up*(insect?1.26f:.42f);
  var ps=o.AddComponent<ParticleSystem>();ps.Stop(true,ParticleSystemStopBehavior.StopEmittingAndClear);
  var m=ps.main;m.maxParticles=insect?350:72;m.startLifetime=insect?4:19;m.startSpeed=0;
  m.startSize3D=true;m.startSizeX=insect?.022f:20;m.startSizeY=insect?.011f:1.75f;m.startSizeZ=1;
  m.prewarm=true;m.duration=insect?4:19;
  var em=ps.emission;em.rateOverTime=insect?76:3.4f;
  var sh=ps.shape;sh.shapeType=ParticleSystemShapeType.Box;sh.scale=insect?new Vector3(26,1.35f,43):new Vector3(48,.67f,72);
  var vel=ps.velocityOverLifetime;vel.enabled=true;vel.x=insect?.1f:.38f;
  var noise=ps.noise;noise.enabled=true;noise.strength=insect?.42f:.032f;noise.frequency=insect?2.55f:.16f;noise.scrollSpeed=insect?1.8f:.15f;
  var fade=ps.colorOverLifetime;fade.enabled=true;var g=new Gradient();
  g.SetKeys(new[]{new GradientColorKey(Color.white,0),new GradientColorKey(Color.white,1)},new[]{new GradientAlphaKey(0,0),new GradientAlphaKey(insect?.95f:.38f,.34f),new GradientAlphaKey(0,1)});fade.color=g;
  if(!veil){
   veil=new Material(Resources.Load<Shader>("MarshAir")){mainTexture=Tex("Peat")};
   flies=new Material(veil);flies.SetFloat("_Gnat",1);
  }
  var ren=o.GetComponent<ParticleSystemRenderer>();ren.sharedMaterial=insect?flies:veil;
  ren.renderMode=ParticleSystemRenderMode.VerticalBillboard;ren.minParticleSize=insect?.0014f:0;
  ps.Play();
 }
 void VanContact(ref Vector2 p){
  if(!marshVan||Abs(p.y-7749)>9)return;
  var q=p-Flat(VanPoint());
  var delta=q-new Vector2(Clamp(q.x,-.94f,.94f),Clamp(q.y,-2.14f,2.14f));
  if(delta.sqrMagnitude>=.48f*.48f)return;
  Vector2 normal=delta.sqrMagnitude>.00001f?delta.normalized:Vector2.right;
  if(Vector2.Dot(momentum,normal)<-6)hit=true;
  float dep=.48f-delta.magnitude;
  scm.Bump(normal,dep);p+=normal*dep;
 }
}
