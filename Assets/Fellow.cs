using UnityEngine;
using static UnityEngine.Mathf;
partial class PitModel {
 public void OnFoot(Vector3 feet,float yaw,float phase,float amount){
  Vector3 Local(Vector3 p)=>body.InverseTransformPoint(feet+Quaternion.Euler(0,yaw,0)*p);
  var up=Quaternion.Inverse(body.rotation)*Quaternion.Euler(0,yaw,0);
  float wave=Sin(phase)*amount;
  var waist=Local(P(0,.955f+.035f*Abs(wave),0));
  var torso=up*Quaternion.Euler(5*amount,wave*8,0);
  Pose(8,P(0,.84f,-.15f),waist,torso);
  Pose(9,P(0,1.379f,-.103f),waist+torso*P(0,.534f,.05f),up);
  for(int j=0;j<2;j++){
   int i=j*4;float s=j*2-1;
   var leg=up*Quaternion.Euler(s*wave*29,0,0);
   var shin=leg*Quaternion.Euler(38*amount*Max(0,s*Cos(phase)),0,0);
   var hip=waist+up*P(.14f*s,-.015f,0);
   var knee=hip+leg*P(.023f*s,-.351f,0);
   Pose(i,P(.14f*s,.825f,-.155f),hip,leg*Quaternion.Euler(50,0,0));
   Pose(i+1,P(.206f*s,.603f,.11f),knee,shin*Quaternion.Euler(-25,0,0));
   var shoulder=waist+torso*P(.166f*s,.452f,.082f);
   var arm=torso*Quaternion.Euler(-s*wave*22,0,s*9);
   Pose(i+2,P(.166f*s,1.292f,-.068f),shoulder,arm*Quaternion.Euler(11,0,-s*36));
   Pose(i+3,P(.326f*s,1.074f,-.024f),shoulder+arm*P(0,-.274f,0),arm*Quaternion.Euler(57,0,0));
  }
 }
}
public partial class Walk {
 Transform peerHead,peerTail;
 Vector3 walkerTarget,walkerFeet;
 float walkerYaw,walkerLook,walkerPhase,walkerMotion;
 int peerSignals,lastPose=-1;
 void OtherLights(){
  if(!peerHead){
   peerHead=Lamp(companion.fork,"Фара напарника",new Vector3(0,-.041f,.131f),new Vector3(.162f,.088f,.061f),new Color(1,.93f,.73f));
   peerTail=Lamp(companion.body,"Стоп напарника",new Vector3(0,.811f,-.759f),new Vector3(.118f,.038f,.065f),Color.red);
  }
  bool on=peerMode==1&&(peerSignals&1)!=0,stop=(peerSignals&2)!=0;
  peerHead.gameObject.SetActive(on);peerTail.gameObject.SetActive(peerMode==1);
  peerTail.GetComponent<Renderer>().sharedMaterial.SetColor("_Tint",new Color(stop?2.3f:.65f,.04f,.01f));
  Shader.SetGlobalVector("_PeerOrigin",peerHead.position);
  Shader.SetGlobalVector("_PeerDir",(companion.root.forward-.116f*Vector3.up).normalized);
  Shader.SetGlobalFloat("_PeerPower",on?.48f+storm*.43f+nightLevel*1.35f:0);
 }
 void WalkPeer(float dt,float f){
  if(lastPose!=0){walkerFeet=walkerTarget;walkerLook=walkerYaw;walkerMotion=0;}
  var old=walkerFeet;
  walkerFeet=Vector3.Lerp(old,walkerTarget,f);
  float d=Vector3.Distance(old,walkerFeet);
  walkerPhase+=d*4.25f;
  walkerMotion=MoveTowards(walkerMotion,Clamp01(d/Max(.001f,dt)/1.5f),dt*6);
  walkerLook=LerpAngle(walkerLook,walkerYaw,f);
  companion.OnFoot(walkerFeet,walkerLook,walkerPhase,walkerMotion);
 }
}
