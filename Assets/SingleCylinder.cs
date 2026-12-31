using UnityEngine;
using static UnityEngine.Mathf;

// All audible layers are edited field recordings listed in AudioCredits.md.
public sealed class SingleCylinder:MonoBehaviour {
 public TyreAudio front=new TyreAudio(),rear=new TyreAudio();
 public float target=1450,load,engineGain=.1f,tyreGain=1,level;
 readonly string[] names={"Idle125","Drive125","High125","Rubber","DirtRoad","Loose","BogTyre","Meadow","StreamBed","RubberSlip","SplashIn","SplashRear","Deck"};
 AudioSource[] layers;
 float rpm=1450,planks;
 int first,last;
 public AudioSource Init(){
  layers=new AudioSource[names.Length];
  for(int i=0;i<names.Length;i++){
   var a=layers[i]=gameObject.AddComponent<AudioSource>();
   a.playOnAwake=false;a.loop=i<10;a.volume=0;
   a.clip=Resources.Load<AudioClip>(names[i]);
   if(!a.clip)Debug.LogError("Missing clip "+names[i]);
  }
  return layers[0];
 }
 public void StartRide(){
  front=new TyreAudio();rear=new TyreAudio();first=last=0;rpm=1450;planks=0;
  foreach(var a in layers){a.Stop();a.volume=0;if(a.loop)a.Play();}
 }
 public void PauseRide(bool pause){
  foreach(var a in layers)if(pause)a.Pause();else a.UnPause();
 }
 public void StopRide(){foreach(var a in layers)a.Stop();}
 void Loop(int i,float volume,float pitch,float k){
  var a=layers[i];a.pitch=Lerp(a.pitch,pitch,k);
  a.volume=Lerp(a.volume,Clamp01(volume),k);
 }
 void Splash(int i,TyreAudio w,ref int previous){
  if(w.entries==previous)return;
  previous=w.entries;var a=layers[i];a.pitch=Random.Range(.86f,1.1f);
  a.volume=Clamp01(tyreGain*(.48f+.51f*w.impact));a.Play();
 }
 public void Mix(float dt,float speed){
  rpm=Lerp(rpm,target,1-Exp(-dt*9));
  float k=1-Exp(-dt*18),r=InverseLerp(1450,10000,rpm);
  float driving=SmoothStep(0,1,InverseLerp(0,.33f,r+.08f*load));
  float top=SmoothStep(0,1,InverseLerp(.36f,.81f,r));
  float gain=engineGain*1.16f;
  Loop(0,gain*Sqrt(1-driving),.84f+.94f*r,k);
  Loop(1,gain*Sqrt(driving*(1-top)),1.02f+1.24f*r,k);
  Loop(2,gain*Sqrt(top),.75f+.69f*r,k);
  float g=.38f*tyreGain,v=(front.pace+rear.pace)*.5f;
  Loop(3,(front.road+rear.road)*g*.28f,.72f+.57f*v,k);
  Loop(4,(front.earth+rear.earth)*g*.51f,.69f+.65f*v,k);
  Loop(5,(front.stones+rear.stones)*g*.57f,.65f+.76f*v,k);
  Loop(6,(front.mud+rear.mud)*g*1.25f,1.03f+v*.93f,k);
  Loop(7,(front.grass+rear.grass)*g*.53f,.91f+v*.86f,k);
  Loop(8,(front.water+rear.water)*g*.72f,.81f+v*.65f,k);
  Loop(9,(front.skid+rear.skid)*g*.23f,.76f+v*.49f,k);
  Splash(10,front,ref first);Splash(11,rear,ref last);
  if(front.wood>.02f){
   planks+=speed*dt;
   if(planks>=.5f){planks%=.5f;layers[12].volume=Clamp01(.42f*tyreGain*front.wood);layers[12].pitch=Random.Range(.93f,1.24f);layers[12].Play();}
  }
  level=0;for(int i=3;i<layers.Length;i++)if(layers[i].isPlaying)level=Max(level,layers[i].volume);
 }
}
