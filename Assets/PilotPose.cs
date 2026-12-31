using UnityEngine;
using static UnityEngine.Mathf;

partial class PitModel {
 struct Motion {
  float value,rate;
  public float Follow(float target,float seconds,float dt){
   return value=SmoothDamp(value,target,ref rate,seconds,100,dt);
  }
 }
 Motion sway,lag,lean,reverse,nod,spring,rise,transfer,walking,tuck,look,headTurn,bracing;
 float lastSpeed;
 bool lookingBack;
 public void ResetMotion(){
  sway=lag=lean=reverse=nod=spring=rise=transfer=walking=tuck=look=headTurn=bracing=default;
  lookingBack=false;lastSpeed=0;
 }
 // Round the IK singularity so elbows and knees do not snap at full extension.
 static float BendHeight(float square){
  const float soft=.0016f;
  if(square>=soft)return Sqrt(square);
  float t=Clamp01(square/soft);
  return Sqrt(soft)*t*t*(2.5f-1.5f*t);
 }
 // Mesh vertices are in bind-pose coordinates relative to the frame.
 void Pose(int index,Vector3 pivot,Vector3 anchor,Quaternion rotation){
  parts[index].SetLocalPositionAndRotation(anchor-rotation*pivot,rotation);
 }
 static Vector3 Rot(Vector3 v,Vector3 pivot,Quaternion q)=>pivot+q*(v-pivot);
 public void Animate(float dt,float steer,float forward,float sideways,float stroke,float pitch,float stand,float weight,float push,float phase,float dab,float impact){
  dt=Clamp(dt,.0001f,.08f);
  float accel=Clamp((forward-lastSpeed)/dt,-7,7);
  lastSpeed=forward;
  if(forward<-.55f)lookingBack=true;
  else if(forward>-.08f)lookingBack=false;
  float target=Clamp(steer*InverseLerp(.25f,3,Abs(forward))-.1f*sideways,-1,1);
  float bank=lean.Follow(target,.19f,dt);
  float gaze=headTurn.Follow(target,.115f,dt);
  float backLook=reverse.Follow(lookingBack?1:0,.32f,dt);
  float glance=look.Follow(lookingBack?1:0,.235f,dt);
  float shift=nod.Follow(Clamp(pitch,-.3f,.6f),.15f,dt);
  float compression=spring.Follow(Clamp(stroke,-.04f,.05f),.105f,dt);
  float brace=bracing.Follow(-accel/7,.21f,dt);
  float crouch=tuck.Follow(Min(7,Abs(forward)*.55f),.26f,dt);
  stand=rise.Follow(stand,.16f,dt);
  weight=transfer.Follow(weight,.125f,dt);
  push=walking.Follow(push,.16f,dt);
  float support=Abs(dab);
  float inertia=lag.Follow(brace,.17f,dt);
  float outside=sway.Follow(Clamp((bank-target)*.8f+sideways*.09f,-1,1),.2f,dt);
  var hip=P(0,.84f,-.15f);
  var move=P(outside*.039f-.31f*push+.036f*dab+.027f*bank*(1-push),.073f*(1-push)-.024f*support-.016f*impact+.094f*stand+.025f*push*Sin(phase*2)-compression*(.25f+.54f*stand),-.045f*(1-push)+.073f*weight+.078f*stand+.038f*brace);
  var torso=Quaternion.Euler(10+stand*11+weight*11+push*9+shift*23+compression*72+crouch+8*brace+impact*6-backLook*8,
     bank*7+backLook*23+push*22,-bank*10-backLook*4-outside*7);
  Pose(8,hip,hip+move,torso);
  var neck=P(0,1.379f,-.103f);
  Pose(9,neck,Rot(neck,hip,torso)+move,torso*Quaternion.Euler((inertia-brace)*7-stand*13-weight*9-shift*32-11+backLook*7,gaze*18+glance*78,6*bank));
  for(int j=0;j<2;j++){
   int a=2+j*4;
   float s=j==0?-1:1;
   var thigh=P(s*.14f,.825f,-.155f);
   var knee=P(s*.206f,.603f,.11f);
   var foot=P(s*.171f,.26f,-.047f);
   var boot=Vector3.Lerp(foot,P(-.375f+s*.114f,.085f+.09f*Max(0,s*Cos(phase)),s*.175f*Sin(phase)),push);
   float plant=Clamp01(dab*s);
   var down=P(.285f*s,.105f,-.1f);
   var world=body.TransformPoint(down);
   world.y=Verge.Alt(world.x-Verge.Bend(world.z),world.z)+.108f;
   down.y=Clamp(body.InverseTransformPoint(world).y,.018f,.225f);
   boot=Vector3.Lerp(boot,down,SmoothStep(0,1,plant));
   Vector3 startLeg=thigh+move;
   float strike=Clamp01(s*kick);
   boot=Vector3.Lerp(boot,startLeg+P(s*.707f,-.08f,.095f),strike);
   boot.y+=Sin(strike*PI)*.22f;
   var legAxis=(boot-startLeg).normalized;
   float len=Vector3.Distance(startLeg,boot);
   float l1=Vector3.Distance(knee,thigh),l2=Vector3.Distance(foot,knee);
   len=Min(len,l1+l2-.003f);
   boot=startLeg+legAxis*len;
   float alongLeg=(l1*l1-l2*l2+len*len)/(2*len);
   var bend=startLeg+legAxis*alongLeg+Vector3.ProjectOnPlane(knee-thigh,legAxis).normalized*BendHeight(l1*l1-alongLeg*alongLeg);
   Pose(a-2,thigh,startLeg,Quaternion.FromToRotation(knee-thigh,bend-startLeg));
   Pose(a-1,foot,boot,Quaternion.FromToRotation(knee-foot,bend-boot));
   var shoulder=P(.166f*s,1.292f,-.068f);
   var elbow=P(.326f*s,1.074f,-.024f);
   var hand=P(.312f*s,.968f,.262f);
   var start=Rot(shoulder,hip,torso)+move;
   var grip=Rot(hand,fork.localPosition,fork.localRotation);
   var axis=(grip-start).normalized;
   float upper=(elbow-shoulder).magnitude,lower=(hand-elbow).magnitude;
   float span=Max(.001f,(grip-start).magnitude);
   float along=(upper*upper-lower*lower+span*span)/(2*span);
   var pole=Vector3.ProjectOnPlane(elbow-shoulder+P(.026f*s*Abs(bank),0,0),axis).normalized;
   var joint=start+axis*along+pole*BendHeight(upper*upper-along*along);
   Pose(a,shoulder,start,Quaternion.FromToRotation(elbow-shoulder,joint-start));
   Pose(a+1,elbow,joint,Quaternion.FromToRotation(hand-elbow,grip-joint));
  }
 }
 void Gear(){
  // Rounded panels, webbing, top loop, compression bands and reflective tabs.
  const int nylon=0x202534,edge=0x373f51,tape=0x99acaa,tab=0xf29a39;
  void Bar(float x,float y,float z,float X,float Y,float Z,float radius,int color){
   Tube(P(x,y,z),P(X,Y,Z),radius,color,-1,10);
  }
  void Panel(float x,float y,float z,float width,float height,float depth,int color){
   int start=v.Count;
   for(int ring=0;ring<=10;ring++){
    float a=PI*(ring/10f-.5f);
    float R(float t)=>Sign(t)*Pow(Abs(t),.46f);
    for(int j=0;j<20;j++){
     float b=PI*j/10;
     v.Add(P(x+width*R(Cos(a)*Cos(b)),y+height*R(Sin(a)),z+depth*R(Cos(a)*Sin(b))));
     c.Add(new Color32((byte)(color>>16),(byte)(color>>8),(byte)color,255));
     if(ring==0)continue;
     int u=start+ring*20+j,w=start+ring*20+(j+1)%20;
     t.AddRange(new[]{u,w,w-20,u,w-20,u-20});
    }
   }
  }
  Panel(0,1.112f,-.27f,.158f,.208f,.089f,nylon);
  Panel(0,1.07f,-.348f,.134f,.119f,.036f,edge);
  Panel(0,1.212f,-.349f,.115f,.028f,.012f,black);
  Bar(-.094f,1.212f,-.363f,.094f,1.212f,-.363f,.006f,tape);
  Bar(.092f,1.21f,-.367f,.095f,1.18f,-.373f,.006f,tab);
  for(int s=-1;s<=1;s+=2){
   float x=s*.127f;
   Bar(x,1.22f,-.28f,x,1.345f,-.117f,.024f,nylon);
   Bar(x,1.345f,-.117f,x,1.33f,.027f,.023f,nylon);
   Bar(x,1.33f,.027f,x,1.15f,.088f,.021f,nylon);
   Bar(x,1.15f,.088f,s*.18f,1,-.114f,.016f,black);
   Bar(s*.18f,1,-.114f,x,.987f,-.303f,.015f,nylon);
   Bar(s*.047f,1.29f,-.265f,s*.043f,1.346f,-.253f,.009f,black);
   Bar(s*.09f,.981f,-.379f,s*.09f,1.147f,-.379f,.011f,nylon);
   Panel(s*.09f,1.051f,-.389f,.018f,.018f,.007f,black);
  }
  Bar(-.043f,1.346f,-.253f,.043f,1.346f,-.253f,.009f,black);
  var bag=Finish("Рюкзак • графит",Vector3.zero);bag.SetParent(parts[8],false);
  for(int j=0;j<2;j++){
   float x=(j==0?-1:1)*.201f;
   Panel(x,.584f,.134f,.064f,.084f,.045f,nylon);
   Panel(x,.591f,.172f,.049f,.059f,.018f,edge);
   Bar(x-.035f,.608f,.19f,x+.035f,.608f,.19f,.004f,tape);
   Finish("Наколенник",Vector3.zero).SetParent(parts[1+4*j],false);
  }
 }
}
