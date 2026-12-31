using UnityEngine;
using static UnityEngine.Mathf;
partial class PitModel {
 public float kick;
 public void Livery(int n){
  var c=n switch{1=>new Color(.06f,.48f,1),2=>new Color(.95f,.71f,.04f),3=>new Color(.085f,.085f,.12f),4=>new Color(.12f,.93f,.54f),_=>Color.clear};
  suit.sharedMaterial.SetColor("_Jersey",c);
 }
}
public partial class Walk {
 static readonly string[] outfits={"Красный","Лазурь","Янтарь","Графит","Мята"};
 int outfit,attackId,lastStrike,kickSide,peerSide,peerAttack,contactSeq,remoteSeq;
 float kickTime=2,peerTime=2,nextImpact;
 Vector2 peerVel,sentDv,sentDp;
 bool launchCrash;
 static float Extend(float t)=>SmoothStep(0,1,InverseLerp(.05f,.24f,t))*(1-SmoothStep(0,1,InverseLerp(.33f,.57f,t)));
 void StartKick(int s){
  if(kickTime<.88f||manual||stuck||!riding)return;
  kickSide=s;kickTime=0;attackId++;
 }
 void KickInput(float dt){
  kickTime=Min(2,kickTime+dt);
  if(!checkMode){
   if(Input.GetKeyDown(KeyCode.Q))StartKick(-1);
   else if(Input.GetKeyDown(KeyCode.E))StartKick(1);
  }
  pit.kick=kickSide*Extend(kickTime);
 }
 static Vector2 Flat(Vector3 p)=>new Vector2(p.x,p.z);
 void Deflect(Vector2 dp,Vector2 dv){
  if(!riding||paused)return;
  var pos=Flat(pit.root.position)+dp;
  z=pos.y;offset=pos.x-Verge.Bend(z);
  pit.root.position+=new Vector3(dp.x,0,dp.y);
  if(scm.Ready)scm.Contact(dp,dv);
  momentum+=dv;velocity=momentum.magnitude;
  if(dv.magnitude>5.7f)launchCrash=true;
 }
 void Duel(){
  if(!Online||!riding||peerMode!=1||paused||Time.realtimeSinceStartup-lastPacket>.3f)return;
  var root=pit.root;
  if(Abs(root.position.y-targetPos.y)>.82f)return;
  var delta=Flat(root.position-targetPos);
  var axis=Flat(root.forward);var otherAxis=Flat(targetRot*Vector3.forward);
  var flank=Flat(targetRot*Vector3.right);
  float side=Vector2.Dot(delta,flank)*peerSide;
  if(peerAttack!=lastStrike&&peerTime>=.17f&&peerTime<=.41f&&side>.35f&&side<1.32f&&Abs(Vector2.Dot(delta,otherAxis)-.06f)<.55f){
   lastStrike=peerAttack;hit=false;Fall();
   var shove=targetRot*Vector3.right*(peerSide*2.9f);
   foreach(var rb in bones)rb.linearVelocity+=shove;
   return;
  }
  if(!hosting||Time.unscaledTime<nextImpact)return;
  Vector2 nearest=delta;
  for(int a=-1;a<=1;a++)for(int b=-1;b<=1;b++){
   Vector2 d=delta+.54f*(a*axis-b*otherAxis);
   if(d.sqrMagnitude<nearest.sqrMagnitude)nearest=d;
  }
  if(nearest.sqrMagnitude>.72f*.72f)return;
  var normal=nearest.magnitude>.005f?nearest.normalized:Vector2.right;
  float closing=Max(0,-Vector2.Dot(momentum-peerVel,normal));
  var step=normal*(.5f*(.73f-nearest.magnitude));
  var impulse=normal*Min(15,.66f*closing);
  sentDv=-impulse;sentDp=-step;contactSeq++;nextImpact=Time.unscaledTime+.145f;
  Deflect(step,impulse);
 }
}
