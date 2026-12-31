using UnityEngine;
using static UnityEngine.Mathf;

// Gate lines lie in the centres of alternating 32 m water tiles.
static class Marsh {
 public const int Count=3,Finish=6;
 public static readonly string[] Names={"Торфяник","Гнилые мостки","Чёрная заводь"};
 public static int Start(int c)=>7248+1600*c;
 public static int Course(float z){
  int c=RoundToInt((z-7440)/1600);
  return c>=0&&c<Count&&Abs(z-Start(c)-192)<220?c:-1;
 }
 public static float Gate(int c,int i)=>i==0||i==Finish?0:(i%2==0?1:-1)*(1.3f+c*.65f);
 public static float Path(int c,float z){
  float t=Clamp((z-Start(c))/64,0,Finish);
  int i=Min(Finish-1,FloorToInt(t));
  float u=t-i;
  float turn=(c==0||i%2==0?1:-1)*(c==2?-1:1);
  return Lerp(Gate(c,i),Gate(c,i+1),SmoothStep(0,1,u))+turn*(5.2f+.47f*c)*Pow(Sin(PI*u),2);
 }
 public static float Width(int c)=>1.42f-.22f*c;
 public static float Firm(int c,float x,float z){
  float d=Abs(x-Path(c,z));
  return 1-SmoothStep(0,1,InverseLerp(Width(c)-.35f,Width(c)+.48f,d));
 }
 public static float Bed(int c,float x,float z,float h,float bank){
  float u=Clamp((z-Start(c))/64,0,Finish);
  float pit=SmoothStep(0,1,InverseLerp(.25f,.9f,Abs(Sin(PI*u))))*(1-bank)*(1-SmoothStep(0,1,InverseLerp(1.3f,4,Abs(x))));
  float high=Lerp(RouteSurface.Level(z),Verge.Base(0,z),bank)+.13f+.014f*Sin(24*z);
  return Lerp(h-pit*(.35f+.09f*c),high,Firm(c,x,z)*SmoothStep(0,1,InverseLerp(0,6,Min(z-Start(c),Start(c)+384-z))));
 }
}
public partial class Verge {
 void MarshProps(int index){
  float mid=index*32+16;
  int c=Marsh.Course(mid);if(c<0)return;
  int start=Marsh.Start(c);
  Vector3 up=Vector3.up;
  Color bark=new Color(.27f,.16f,.08f),amber=new Color(1,.46f,.038f),white=new Color(.98f,.97f,.78f);
  void Post(float x,float z,float height,Color band){
   var p=Point(x,z);
   Rod(p-up*.2f,p+up*height,.056f,bark);
   for(int j=0;j<3;j++){
    var a=p+up*(height-.17f*(j+1));
    Rod(a,a+up*.17f,.064f,j==1?white:band);
   }
  }
  if(mid>=start&&mid<=start+384){
   int i=(int)(mid-start)/64;
   if((mid-start)%64==0){
    float x=Marsh.Gate(c,i);
    foreach(int side in new[]{-1,1}){
     Post(x+side*2,mid,3,amber);
     var p=Point(x+side*2,mid)+up*2.9f;
     Panel(8,p+Vector3.right*.39f,new Vector3(.39f,0,0),-up*.42f,amber);
    }
   }else{
    Post(-1.6f,mid,1.53f,Color.red);Post(1.6f,mid,1.53f,Color.red);
   }
  }
  for(int n=0;n<128;n++){
   float z=mid-16+n*.25f;if(z<start+4||z>start+380)continue;
   float x=Marsh.Path(c,z);
   if(n%32==0)Post(x+Marsh.Width(c),z,1.2f,new Color(.1f,.88f,.59f));
   if(Abs(Repeat(z-start,64)-32)>10+c*2)continue;
   var center=Point(x,z)-up*.075f;
   var span=Vector3.right*(Marsh.Width(c)-.19f+.06f*Sin(z*31));
   Rod(center-span,center+span,.107f,bark*(.86f+.22f*Cos(13*z)),7);
  }
  for(int j=0;j<7;j++){
   var p=Point((j%2==0?1:-1)*(8.4f+.7f*Sin(mid+j)),mid-14+j*4);
   var tip=p+new Vector3(.27f,1.2f+.69f*Sin(mid*j),.13f);
   Rod(p-up*.24f,tip,.11f,bark);
   Rod(tip-up*.38f,tip+new Vector3(-.6f,.37f,.24f),.044f,bark);
   trunks.Add(new Vector3(p.x,.15f,p.z));
   for(int k=0;k<8;k++){
    var r=p+new Vector3(Cos(2*k),0,Sin(2*k))*.46f;
    var top=r+up*(.89f+.27f*Cos(j+k))+Vector3.right*.13f;
    Rod(r-up*.27f,top,.013f,new Color(.4f,.42f,.13f),3);
    Rod(top,top+up*.16f,.032f,bark,4);
   }
  }
 }
}
public partial class Walk {
 int marshId=-1,gateIndex,missed;
 float marshTime,lastMarshZ,lastMarshX,marshResultUntil;
 string marshHint;
 void MarshTick(float dt){
  int c=Marsh.Course(z);
  if(c!=marshId){
   marshId=c;gateIndex=missed=0;marshTime=0;marshHint=null;lastMarshZ=z;lastMarshX=offset;
  }
  if(c<0)return;
  int start=Marsh.Start(c);
  string name=Marsh.Names[c];
  if(z<start-3){gateIndex=missed=0;marshTime=0;}
  if(gateIndex==0)marshHint=z>start?"Вернись к старту • "+name:$"{name}   •   старт через {start-z:0} м   •   зелёные вешки — гать";
  if(gateIndex>0&&gateIndex<=Marsh.Finish)marshTime+=dt;
  int line=start+64*gateIndex;
  if(gateIndex<=Marsh.Finish&&lastMarshZ<=line&&z>line){
   float crossing=Lerp(lastMarshX,offset,InverseLerp(lastMarshZ,z,line));
   bool hitGate=riding&&Abs(crossing-Marsh.Gate(c,gateIndex))<=2;
   if(gateIndex>0||hitGate){
    if(!hitGate)missed++;
    gateIndex++;
    if(gateIndex>Marsh.Finish){
     string key="BogTime"+c;
     float result=marshTime+missed*10,best=PlayerPrefs.GetFloat(key,float.MaxValue);
     if(!checkMode&&result<best){PlayerPrefs.SetFloat(key,result);PlayerPrefs.Save();}
     marshHint=$"{name}   {result:0.0} с   •   штраф {missed*10} с   •   рекорд {Min(result,best):0.0} с";
     marshResultUntil=Time.time+12;
    }
   }
  }
  if(gateIndex>0&&gateIndex<=Marsh.Finish){
   float depth=TrailLayout.Depth(offset,z);
   marshHint=$"{name}   {gateIndex}/6   •   {start+64*gateIndex-z:0} м   •   {marshTime:0.0} с   +{missed*10}   •   вода {depth*100:0} см";
  }
  if(gateIndex>Marsh.Finish&&Time.time>marshResultUntil)marshHint=null;
  lastMarshZ=z;lastMarshX=offset;
 }
}
public partial class Walk {
 System.Collections.IEnumerator MarshProbe(){
  Begin(7278,true);offset=0;yaw=0;Mount(true);testing=true;benchGas=0;
  yield return null;
  float x=Verge.Bend(7278),y=Verge.Alt(0,7278)+.82f;
  Vector3 center=new Vector3(x,y,7278);
  var list=obstacles[227];
  var stem=new Vector3(x,.26f,7278);
  list.Add(stem);
  SetTow(1,1);
  float worst=10;
  for(int n=0;n<150;n++){
   float dx=Lerp(-.6f,.46f,Clamp01(n/100f));
   var p=center+Vector3.right*dx;
   SolveTow(p-Vector3.forward*3,p+Vector3.forward*3,false,1f/60);
   for(int i=1;i<=Links;i++){
    var start=Flat(rope[i-1]-center);var edge=Flat(rope[i]-rope[i-1]);
    worst=Min(worst,(start+edge*Clamp01(-Vector2.Dot(start,edge)/Max(.000001f,edge.sqrMagnitude))).magnitude);
   }
  }
  Debug.Log($"WRAP clearance {worst-.26f} bent {rope[32].x-x} force {tension}");
  list.Remove(stem);SetTow(0,0);
  Begin(7278,true);offset=0;yaw=0;Mount(true);testing=true;benchGas=0;
  Ride(.016f);
  stuck=true;stuckAt=Flat(pit.root.position);freed=0;
  var towStart=pit.root.TransformPoint(new Vector3(0,.55f,.52f));
  SetTow(1,1);float peak=0;int escaped=-1;
  for(int i=0;i<240;i++){
   peerVel=Vector2.up*1.12f;
   SolveTow(towStart+Vector3.forward*(5.6f+i*1.12f/60),pit.root.TransformPoint(new Vector3(0,.55f,.52f)),false,1f/60);
   Ride(1f/60);peak=Max(peak,tension);
   if(!stuck&&escaped<0)escaped=i;
   if(towRole==0)break;
  }
  Debug.Log($"EXTRACT frame {escaped} force {peak} moved {(Flat(pit.root.position)-stuckAt).magnitude} attached {towRole} depth {TrailLayout.Depth(0,7278)}");
  SetTow(0,0);
  Begin(7278,true);offset=0;yaw=0;Mount(true);Ride(.016f);
  stuck=true;stuckAt=Flat(pit.root.position);freed=0;
  var anchor=pit.root.TransformPoint(new Vector3(0,.55f,.52f))+Vector3.forward*5.9f;
  SetTow(1,1);peerVel=Vector2.zero;peak=0;escaped=-1;
  for(int i=0;i<240;i++){
   Winch(-1,1f/60);
   SolveTow(anchor,pit.root.TransformPoint(new Vector3(0,.55f,.52f)),false,1f/60);
   Ride(1f/60);peak=Max(peak,tension);
   if(!stuck&&escaped<0)escaped=i;
   if(towRole==0)break;
  }
  Debug.Log($"WINCH frame {escaped} force {peak} moved {(Flat(pit.root.position)-stuckAt).magnitude} attached {towRole} length {ropeLength}");
  SetTow(0,0);
  Begin(7240,true);offset=0;Mount(true);hour=10;Ride(.02f);
  yield return new WaitForSecondsRealtime(.8f);View();Capture("marsh");
  Debug.Log("DONE");Application.Quit();
 }
}
