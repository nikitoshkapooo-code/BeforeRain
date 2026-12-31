using UnityEngine;
using static UnityEngine.Mathf;
public partial class Walk {
 SingleCylinder engineSound;
 float weight,standing,dig,freed,effort,pushSign,grace,walkPhase;
 bool stuck,standingMode,manual;
 int riderFlags;
 Vector2 stuckAt;
 void ResetPosture(){
  weight=standing=dig=freed=grace=effort=walkPhase=0;
  manual=standingMode=stuck=false;
 }
 void RiderInput(float dt,ref float gas,float mud,Vector2 p){
  if(!checkMode&&Input.GetKeyDown(KeyCode.R))standingMode=!standingMode;
  float load=checkMode?testWeight:(Input.GetKey(KeyCode.UpArrow)?1:0)-(Input.GetKey(KeyCode.DownArrow)?1:0);
  weight=MoveTowards(weight,load,dt*4);
  grace=Max(0,grace-dt);
  float depth=TrailLayout.Depth(offset,z);
  if(!stuck){
   bool bogged=mud>.82f&&velocity<2.6f&&slip>2.6f&&Abs(gas)>.4f&&lift<.06f;
   bool drowned=depth>.48f&&velocity<4;
   dig=MoveTowards(dig,grace<=0&&!frontHeld&&(bogged||drowned)?1:0,dt*(drowned?1.25f:.54f));
   if(dig>=1){stuck=true;stuckAt=p;auto=false;freed=0;}
  }
  manual=stuck&&(checkMode?testPush:Input.GetKey(KeyCode.E));
  if(stuck){
   if(manual){
    if(effort<.01f)pushSign=gas<0?-1:1;
    gas=pushSign;walkPhase+=dt*6.5f;
    freed+=dt;
    if((p-stuckAt).magnitude>1.65f||freed>4){
     stuck=manual=false;grace=5;dig=0;gas=0;
    }
   }else gas*=.8f;
   pullUp=frontHeld=false;
  }
  effort=MoveTowards(effort,manual?1:0,dt*3);
  standing=MoveTowards(standing,standingMode||manual?1:0,dt*3);
  riderFlags=(RoundToInt(Abs(gustN))<<11)|(gustN<0?262144:0)|(standing>.5f?32:0)|(weight>.25f?64:weight<-.25f?128:0)|(stuck?256:0)|(manual?512:0)|(depth>.12f?1024:0);
 }
 void Motor(float gas,float mud,float dt){
  float rpm=Clamp(1420+Abs(spin)*354+Abs(gas)*1280+slip*72,1420,10400);
  float load=Clamp01(.72f*Abs(gas)+mud*.18f+Abs(scm.pull)*.0004f);
  engineSound.target=manual?1450:rpm;
  engineSound.load=manual?0:load;
  Tyres();engineSound.engineGain=MoveTowards(engineSound.engineGain,manual?.07f:.13f+.27f*load,dt*1.6f);engineSound.Mix(dt,velocity);
 }
 float testWeight;bool testPush;
}
