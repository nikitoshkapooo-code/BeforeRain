using UnityEngine;
using static UnityEngine.Mathf;

// Wheel contact drives recording levels and splash triggers.
public sealed class TyreAudio {
 public float road,earth,mud,stones,water,grass,wood,skid,pace;
 public int entries;
 public float impact;
 bool wet;
 public void Contact(Vector3 p,float speed,float spinSlip,float side,float contact,float softness){
  float x=p.x-Verge.Bend(p.z),z=p.z;
  int kind=RouteSurface.Kind(x,z);
  bool bridge=Abs(z-1104)<12&&Abs(x-24)<2.64f;
  bool ford=Abs(z-1104)<10.5f;
  bool pool=(z<11968||z>=12032)&&z>=7200&&Abs(x+Verge.Bend(z)-Verge.Bend(Floor(z/32)*32+16))<17&&Abs(Repeat(z,32)-16)<14;
  float depth=bridge||!(ford||pool)?0:(ford?TrailLayout.Water:RouteSurface.Level(z))-(p.y-.29f);
  float flow=Clamp01((depth-.005f)*11);
  float motion=Max(0,speed-.12f);
  float scrub=Max(0,spinSlip-.5f)+Abs(side)*.8f;
  pace=Clamp01((motion+scrub*.7f)/14);
  float strength=Sqrt(Clamp01((motion+scrub*.64f)/9));
  if(!wet&&depth>.028f&&strength>.06f){impact=strength;entries++;}
  wet=depth>(wet?.006f:.028f);
  water=strength*flow;
  float dry=strength*contact*(1-.82f*flow);
  bool branch=Abs(x-TrailLayout.Branch(z))<2.8f;
  bool verge=kind==0&&!branch&&Verge.Trail(x,z)>2.5f;
  float damp=InverseLerp(.37f,.94f,softness);
  wood=bridge?dry:0;
  road=kind==8?dry:0;
  skid=kind==8?contact*Clamp01(scrub*.15f):0;
  stones=kind==16?dry:0;
  grass=verge&&!bridge?dry*(1-.65f*damp):0;
  float ground=bridge||kind==8||kind==16?0:dry;
  earth=ground*(1-.78f*damp)*(verge?.36f:1);
  mud=ground*damp;
 }
}
public partial class Walk {
 [Range(0,2)]public float tyreVolume=1;
 void Tyres(){
  for(int j=0;j<2;j++){
   var pos=(j==0?pit.front:pit.rear).position;
   float load=scm.Ready?Clamp01(scm.state[16+j]/165):lift<.055f?1:0;
   var wheel=j==0?engineSound.front:engineSound.rear;
   wheel.Contact(pos,velocity,j==0?(frontHeld?velocity:0):slip,slide,load,Soft(new Vector2(pos.x,pos.z),storm));
  }
  engineSound.tyreGain=tyreVolume;
 }
 System.Collections.IEnumerator SurfaceCheck(){
  testing=true;benchGas=1;
  foreach(float at in new[]{80f,1460f,3640f,1096f}){
   Begin(at,true);Mount(true);var w=engineSound.front;
   float maxRoad=0,maxMud=0,maxStone=0,maxWater=0,maxEarth=0;
   for(float end=Time.time+3;Time.time<end;){
    maxRoad=Max(maxRoad,w.road);maxMud=Max(maxMud,w.mud);maxStone=Max(maxStone,w.stones);maxWater=Max(maxWater,w.water);maxEarth=Max(maxEarth,w.earth);
    yield return null;
   }
   Debug.Log($"TEST {at} road {maxRoad} earth {maxEarth} mud {maxMud} gravel {maxStone} water {maxWater} entries {w.entries}/{engineSound.rear.entries} mixer {engineSound.level}");
  }
  Debug.Log("DONE");Application.Quit();
 }
}
