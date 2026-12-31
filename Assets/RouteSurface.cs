using UnityEngine;
using static UnityEngine.Mathf;
public static class RouteSurface {
 public const int Asphalt=8,Gravel=16,Swamp=32;
 public static readonly string[] Names={"Магистраль","Грязь","Гравий","Болото","Переезд","Брод","Трамплины","Дальний объезд","Затопленный кордон","Лесосплав","Размытый мост"};
 public static readonly float[] Starts={0,1460,3640,7240,226,977,3764,5776,7728,9328,10928};
 public static float Main(float z){float d=Max(0,z-700);return -.0038f*d*d;}
 public static float Scale(float z){float d=Max(0,z-700)*.0076f;return Sqrt(1+d*d);}
 public static float Lane(float x,float z)=>Main(z)+Scale(z)*x;
 public static float Across(float u,float z)=>Abs(u-Main(z))/Scale(z);
 public static float Yard(float u,float z)=>Vector2.Distance(new Vector2(u,z),new Vector2(0,12000));
 public static int Stage(float z)=>z<800?0:z<3600?1:z<7200?2:3;
 public static int Kind(float u,float z){
  float t=Abs(u);
  return (z<1000&&Across(u,z)<7.69f||z>=723&&z<770&&t<3.1f)?Asphalt:z>=3600&&z<7200&&t<3.6f?Gravel:z>=7200&&t<11?Swamp:0;
 }
 public static bool Forecourt(float u,float z){
  if(Abs(z-391)<14)return Abs(u+Verge.Bend(z)-Verge.Bend(391)-16)<6.5f;
  if(Abs(z-626)<6)return Abs(u+Verge.Bend(z)-Verge.Bend(626)+13)<4;
  if(Abs(z-2340)<18)return u>0&&u<18;
  return false;
 }
 public static bool Clear(float u,float z)=>(Abs(u)<8&&Marsh.Course(z)>=0)||Forecourt(u,z)||TrailLayout.Clear(u,z)||(z<1000&&Across(u,z)<8.7f)||(z>725&&z<807&&Abs(u)<4.4f)||(z>11970&&Yard(u,z)<16)||Abs(u)<(z<800?0:z>=3600&&z<7200?3.9f:z>=7200?2.3f:0);
 public static float Level(float z)=>Backwater.Zone(z)>=0?Backwater.Level(Backwater.Zone(z)):Verge.Base(0,Floor(z/32)*32+16)+.035f;
 public static float Shape(float u,float z,float h){
  int basin=Backwater.Zone(z);if(basin>=0)return Backwater.Ground(u,z,h,basin);
  if(Abs(z-391)<18||Abs(z-626)<9||Abs(z-2340)<10){
   bool fuel=z<500,tower=z>1000;
   float center=fuel?391:tower?2340:626;
   float x=u+Verge.Bend(z)-Verge.Bend(center)-(fuel?16:tower?10:-13);
   float edge=Max(Abs(x)-(fuel?5:tower?4:3),Abs(z-center)-(fuel?11:tower?4:5));
   if(edge<4)h=Lerp(h,Verge.Base(0,center)+.12f,(1-SmoothStep(0,1,InverseLerp(0,4,edge)))*InverseLerp(tower?2:8,tower?5:11,Abs(u)));
  }
  float t=Abs(u);
  if(z<1000){
   float side=Across(u,z);
   float exit=SmoothStep(0,1,InverseLerp(720,740,z))*(1-SmoothStep(0,1,InverseLerp(766,819,z)));
   if(t<6&&exit>0)h=Lerp(h,Verge.Base(0,z)+.08f,exit*(1-SmoothStep(0,1,InverseLerp(3,6,t))));
   if(side<14)h=Lerp(h,Verge.Base(0,z)+.14f-.012f*side,(1-SmoothStep(0,1,InverseLerp(7.7f,14,side)))*(1-InverseLerp(962,1000,z)));
   return h;
  }
  if(z>11940&&z<12056){
   float apron=1-SmoothStep(0,1,InverseLerp(12,21,Yard(u,z)));
   if(apron>0)return Lerp(h,Verge.Base(0,12000)+.09f,apron);
  }
  if(z>=3600&&z<7200&&t<4){
   float w=Clamp01(4-t)*Clamp01((z-3600)*.1f)*Clamp01((7200-z)*.1f);
   return Lerp(h,Verge.Base(0,z)+.07f-.021f*t+.043f*(PerlinNoise(u*1.5f+6,z*1.6f)-.5f)-.028f*Exp(-Pow((t-.86f)*3,2)),w);
  }
  if(z>=7200&&t<11){
   float along=Abs(Repeat(z,32)-16);
   float noise=PerlinNoise(u*.48f+16,z*.35f);
   float bank=SmoothStep(0,1,InverseLerp(8,13,along+noise*2));
   float shore=SmoothStep(0,1,InverseLerp(2,7,t+2.6f*noise));
   float bed=Level(z)-.098f+.17f*(noise-.4f)+.23f*Max(bank,shore);
   int c=Marsh.Course(z);if(c>=0)bed=Marsh.Bed(c,u,z,bed,bank);
   return Lerp(bed,h,Max(SmoothStep(0,1,InverseLerp(13,16,along)),SmoothStep(0,1,InverseLerp(7,11,t))));
  }
  return h;
 }
}
public partial class Walk {
 bool frontHeld,frontTest;
 ParticleSystem smoke;
 int routeStart;
 void StartSection(int index){
  Begin(RouteSurface.Starts[index],true);offset=index==0?1.85f:.8f;
  if(index>=8){
   int c=index-8;offset=Verge.Bend(Backwater.Z(c))-Verge.Bend(z)+(c==0?-5:c==1?-8:0);yaw=0;
  }
  Mount(true);View();
 }
 void TyreSmoke(float dt,bool asphalt){
  if(!asphalt||!frontHeld||spin<3||lift>.09f)return;
  if(!smoke){
   var obj=new GameObject("Дым резины");obj.layer=2;
   smoke=obj.AddComponent<ParticleSystem>();smoke.Stop();
   var main=smoke.main;main.simulationSpace=ParticleSystemSimulationSpace.World;
   main.maxParticles=110;main.startLifetime=1.6f;
   var e=smoke.emission;e.enabled=false;var sh=smoke.shape;sh.enabled=false;
   var size=smoke.sizeOverLifetime;size.enabled=true;
   size.size=new ParticleSystem.MinMaxCurve(1,AnimationCurve.Linear(0,.15f,1,1.65f));
   var fade=smoke.colorOverLifetime;fade.enabled=true;
   var grad=new Gradient();
   grad.SetKeys(new[]{new GradientColorKey(Color.white,0),new GradientColorKey(Color.white,1)},
    new[]{new GradientAlphaKey(.75f,0),new GradientAlphaKey(.33f,.45f),new GradientAlphaKey(0,1)});
   fade.color=grad;
   obj.GetComponent<ParticleSystemRenderer>().sharedMaterial=new Material(Resources.Load<Shader>("Rubber"));
   smoke.Play();
  }
  int count=FloorToInt(dt*Min(58,spin*5)+Random.value);
  for(int i=0;i<count;i++){
   var e=new ParticleSystem.EmitParams{position=pit.rear.position-Vector3.up*.23f,
    velocity=-pit.root.forward*Random.Range(.45f,1.6f)+Vector3.up*Random.Range(.45f,1.32f)+pit.root.right*Random.Range(-.57f,.57f),
    startSize=Random.Range(.78f,1.52f),rotation=Random.Range(0,360),angularVelocity=Random.Range(-48,48)};
   smoke.Emit(e,1);
  }
 }
}
