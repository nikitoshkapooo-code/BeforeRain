using UnityEngine;
using System.Collections.Generic;
using static UnityEngine.Mathf;
public partial class Walk {
 // Bake each rigid group once, including sleepers and repeating wagon panels.
 sealed class Assembly {
  readonly List<Vector3> v=new();
  readonly List<Color32> c=new();
  readonly List<int> ids=new();
  public void Box(float x,float y,float z,float w,float h,float d,int rgb){
   int a=v.Count;
   for(int i=0;i<8;i++){
    v.Add(new Vector3(x+((i&1)-.5f)*w,y+(((i>>1)&1)-.5f)*h,z+(((i>>2)&1)-.5f)*d));
    c.Add(new Color32((byte)(rgb>>16),(byte)(rgb>>8),(byte)rgb,255));
   }
   void Face(int l,int m,int n,int o){ids.AddRange(new[]{a+l,a+m,a+n,a+n,a+o,a+l});}
   Face(0,2,3,1);Face(4,5,7,6);Face(0,4,6,2);Face(1,3,7,5);Face(2,6,7,3);Face(0,1,5,4);
  }
  public Transform Build(string name,Material mat,Transform parent){
   var obj=new GameObject(name);obj.transform.SetParent(parent,false);
   var m=new Mesh();m.SetVertices(v);m.SetTriangles(ids,0);m.SetColors(c);m.RecalculateNormals();
   obj.AddComponent<MeshFilter>().sharedMesh=m;obj.AddComponent<MeshRenderer>().sharedMaterial=mat;
   v.Clear();ids.Clear();c.Clear();return obj.transform;
  }
 }
 Transform crossing,train,gate1,gate2,bridge;
 float railClock;
 bool closed;
 Material works;
 void MakeRail(){
  const int dark=0x26282a,steel=0x87898a,red=0xc63826,white=0xf6ede1;
  crossing=new GameObject("Переезд • 256 м").transform;
  crossing.position=new Vector3(Verge.Bend(256),TrailLayout.RailY,256);
  var b=new Assembly();
  for(int j=-130;j<=130;j++)b.Box(j*.72f,.009f,0,.24f,.043f,2.52f,0x443c32);
  for(int s=-1;s<=1;s+=2){
   b.Box(0,.044f,.762f*s,190,.089f,.092f,steel);
   b.Box(s*7.9f,1.35f,-s*5,.17f,2.7f,.17f,white);
   b.Box(s*7.9f,2.27f,-s*5,1.1f,.56f,.31f,dark);
   for(int n=-1;n<=1;n+=2)b.Box(s*7.9f+n*.27f,2.27f,-s*5,.31f,.31f,.34f,red);
  }
  b.Box(0,.018f,0,15.8f,.042f,1.4f,0x69625b);
  b.Build("Рельсы и шпалы",works,crossing);
  for(int i=0;i<16;i++)b.Box(-.25f-i*.5f,0,0,.5f,.14f,.12f,i%2==0?red:white);
  gate1=b.Build("Шлагбаум",works,crossing);gate1.localPosition=new Vector3(7.9f,1,-5);
  gate2=Instantiate(gate1,crossing);gate2.localPosition=new Vector3(-7.9f,1,5);
  for(int j=0;j<10;j++){
   float x=-j*13;
   int color=j==0?red:j%3==1?0x416051:j%3==2?0x894637:0x51667a;
   b.Box(x,.76f,0,12.95f,.38f,2.56f,dark);
   b.Box(x,2,0,12.38f,2.35f,2.97f,color);
   b.Box(x,3.21f,0,12.55f,.13f,3.12f,steel);
   for(int s=-1;s<=1;s+=2){
    b.Box(x+s*4.25f,.54f,0,2.72f,.88f,2.29f,dark);
    if(j==0){
     b.Box(x+s*4.64f,3.26f,0,2.85f,1.68f,2.95f,red);
     b.Box(x+s*4.64f,3.49f,0,2.39f,.75f,3.06f,0x374458);
     b.Box(x+s*6.09f,3.48f,0,.1f,.75f,2.5f,0x273b4c);
     b.Box(x+s*6.2f,1.56f,0,.13f,.46f,2.62f,white);
    }
    for(int k=0;k<12;k++)b.Box(x-5.7f+k*1.03f,2,1.51f*s,.102f,2.34f,.129f,j==0?steel:dark);
    b.Box(x,1.1f,1.53f*s,12.4f,.13f,.09f,j==0?white:steel);
   }
  }
  train=b.Build("Грузовой состав",works,crossing);
 }
 void MakeBridge(){
  var b=new Assembly();
  for(int i=-24;i<=24;i++){
   float z=1104+i*.5f,x=Verge.Bend(z)+24;
   b.Box(x,TrailLayout.Water+.38f,z,5.25f,.095f,.48f,i%3==0?0x896e55:0x745a42);
   for(int s=-1;s<=1;s+=2){
    b.Box(x+2.55f*s,TrailLayout.Water+.99f,z,.13f,.13f,.57f,0xaa8764);
    if(i%4==0)b.Box(x+2.55f*s,TrailLayout.Water+.17f,z,.18f,1.74f,.2f,0x514439);
   }
  }
  for(int j=-2;j<=2;j++)for(int s=-1;s<=1;s+=2){
   float wz=1104+j*4,wx=Verge.Bend(wz)+s*2.35f;
   b.Box(wx,TrailLayout.Water,wz,.11f,1.44f,.11f,0xe3dfd1);
   b.Box(wx,TrailLayout.Water+.54f,wz,.13f,.23f,.13f,0xe14a23);
  }
  bridge=b.Build("Мост и вешки брода",works,null);
 }
 void Landmarks(float dt){
  if(!works)works=new Material(Resources.Load<Shader>("RoadWorks"));
  Village();
  if(!garage&&Abs(z-12000)<170)MakeGarage();
  if(!bridge&&Abs(z-1104)<165)MakeBridge();
  if(!crossing&&Abs(z-256)<175)MakeRail();
  if(!crossing)return;
  railClock=Repeat(railClock+dt,32);
  float x=(railClock-6)*14;
  train.localPosition=Vector3.right*x;
  closed=railClock>1&&railClock<16.8f;
  float down=SmoothStep(0,1,InverseLerp(0,1.6f,railClock))*(1-SmoothStep(0,1,InverseLerp(16.8f,18.3f,railClock)));
  gate1.localRotation=Quaternion.Euler(0,0,-84*(1-down));
  gate2.localRotation=Quaternion.Euler(0,180,-84*(1-down));
  Shader.SetGlobalFloat("_Signal",closed?(.6f+.4f*Sin(railClock*11)):0);
 }
 string Waypoint(){
  if(z<140)return "Мельниково   /   выезд в Нылгу";
  if(z>665&&z<780)return "К лесу — прямо по съезду      /      трасса уходит влево";
  if(z>11920)return "Нылга • остановись у мастерской";
  if(stuck)return manual?"Тяни к твёрдой земле…":"Завяз • держи E, чтобы вытолкнуть, или E + S назад";
  if(Abs(z-256)<75)return closed?"Переезд закрыт • пропусти поезд":"Переезд открыт";
  if(z>968&&z<1088)return "Прямо — брод между вешками    /    направо — мост";
  if(Abs(z-1104)<13)return offset>18?"Мост":"Брод • держись между белыми вешками";
  if(Abs(z-3860)<120||Abs(z-5900)<120)return "Прямо — трамплины    /    налево — объезд";
  return "";
 }
}
public partial class Walk {
 Transform garage;
 void MakeGarage(){
  var b=new Assembly();
  int wall=0x775949,roof=0x393e44,lintel=0x352924;
  b.Box(0,1.58f,0,9,3.16f,5,wall);
  for(int j=0;j<20;j++)b.Box(0,.08f+j*.16f,-2.53f,9,.14f,.08f,j%2==0?0x765442:0x805f4a);
  b.Box(0,3.23f,0,9.7f,.19f,5.9f,roof);
  b.Box(0,3.37f,0,9.4f,.11f,5.6f,0x535962);
  for(int j=0;j<2;j++){
   float x=-2.9f+3*j;
   b.Box(x,1.37f,-2.63f,2.95f,2.74f,.16f,lintel);
   for(int k=0;k<15;k++)b.Box(x,.1f+k*.172f,-2.75f,2.72f,.157f,.11f,k%2==0?0x526561:0x435857);
   b.Box(x,2.92f,-2.89f,.83f,.12f,.35f,0xffdb91);
  }
  b.Box(2.94f,1.75f,-2.68f,1.93f,1.38f,.17f,lintel);
  for(int i=0;i<3;i++)for(int j=0;j<2;j++)b.Box(2.35f+.59f*i,1.46f+.58f*j,-2.8f,.55f,.52f,.09f,0xffb258);
  b.Box(3.4f,3.91f,1,.62f,1.6f,.63f,0x65443e);
  for(int i=0;i<9;i++)b.Box(-6,.07f+i*.17f,0,.14f,.15f,6,wall);
  garage=b.Build("Мастерская • 12 км",works,null);
  garage.position=new Vector3(Verge.Bend(12000)+2,Verge.Base(0,12000)+.08f,12009);
 }
 System.Collections.IEnumerator JourneyTest(){
  foreach(int km in new[]{1460,2410,3510}){
   Begin(km,true);Mount(true);testing=true;benchGas=0;hour=11;
   orbit=0;elevation=12;range=3.6f;
   yield return new WaitForSeconds(.8f);Capture("flowers"+km);
  }
  Begin(727,true);Mount(true);testing=true;benchGas=0;hour=11;
  orbit=87;range=2.2f;elevation=9;yield return new WaitForSeconds(.7f);Capture("newpilot");
  orbit=180;range=.64f;elevation=4;yield return new WaitForSeconds(.3f);Capture("nativefront");
  orbit=103;yield return new WaitForSeconds(.3f);Capture("nativeprofile");
  orbit=0;elevation=18;range=4;yield return new WaitForSeconds(.35f);Capture("turnoff");
  firstPerson=true;yield return new WaitForSeconds(.3f);Capture("jacket");
  firstPerson=false;orbit=168;range=2.6f;elevation=6;yield return new WaitForSeconds(.65f);Capture("seatfront");
  benchGas=1;orbit=-89;yield return new WaitForSeconds(2.6f);Capture("seatside");
  orbit=0;benchGas=0;Begin(11988,true);Mount(true);hour=11;yield return new WaitForSeconds(.65f);Capture("yard");
  Debug.Log("TEST rider and road");yield return TumbleTest();
 }
}
