using UnityEngine;
using static UnityEngine.Mathf;
public partial class Walk {
 [Header("Камера водителя")]
 public bool firstPerson;
 [Range(62,90)] public float helmetFov=80;
 [Range(0,1)] public float horizonLock=.91f;
 [Range(.04f,.3f)] public float suspensionFilter=.145f;
 float bars,throttle,lookX,lookY,headX,headY,headHeight,verticalRate,headPitch,headYaw,headRoll;
 bool seatedView;
 float DriveAxis(float current,float target,float dt){
  float rate=target*current<0?8:Abs(target)<Abs(current)?6.8f:Lerp(4.5f,2.85f,InverseLerp(2,15,velocity));
  return MoveTowards(current,target,dt*rate);
 }
 void ShowShoulders(bool visible)=>pit.SuitVisible(visible);
 void LeaveSeat(){
  if(seatedView){ShowShoulders(true);eye.fieldOfView=64;}
  seatedView=false;lookX=lookY=headX=headY=verticalRate=0;
 }
 void HelmetView(){
  float dt=Min(.08f,Time.deltaTime);
  var root=pit.root;
  var anchor=root.TransformPoint(0,1.43f+.125f*standing,-.133f+.05f*weight+.06f*standing+.067f*surge*inertiaView);
  float slope=-Asin(Clamp(root.forward.y,-1,1))*Rad2Deg;
  float roll=Asin(Clamp(root.right.y,-1,1))*Rad2Deg;
  if(!seatedView){
   ShowShoulders(false);
   seatedView=true;headHeight=anchor.y;headPitch=headRoll=0;headYaw=heading;
  }
  headHeight=SmoothDamp(headHeight,anchor.y,ref verticalRate,suspensionFilter,25,dt);
  headHeight=Clamp(headHeight,anchor.y-.095f,anchor.y+.095f);
  anchor.y=headHeight-inertiaView*(bodyDip*.065f+.024f*Max(surge,0));
  float k=1-Exp(-dt*12);
  headYaw=LerpAngle(headYaw,heading,1-Exp(-dt*20));
  headRoll=Lerp(headRoll,Clamp(roll*(1-horizonLock),-5,5),k);
  headPitch=Lerp(headPitch,Clamp(slope*.35f,-10,11),1-Exp(-dt*7));
  headX=Lerp(headX,lookX,1-Exp(-dt*24));headY=Lerp(headY,lookY,1-Exp(-dt*24));
  eye.fieldOfView=helmetFov;
  eye.transform.SetPositionAndRotation(anchor,Quaternion.Euler(15+headPitch+headY+inertiaView*(surge*2.7f+bodyDip*1.6f),headYaw+headX,headRoll));
 }
 System.Collections.IEnumerator HelmetTest(){
  Begin(100,true);offset=1.8f;Mount(true);testing=true;benchGas=0;firstPerson=true;hour=12;
  yield return new WaitForSeconds(.65f);Capture("helmet");
  hour=0;yield return new WaitForSeconds(.35f);Capture("lamp");
  lights=false;yield return new WaitForSeconds(.3f);Capture("blackout");
  lights=true;standingMode=true;benchGas=1;testTurn=.2f;
  yield return new WaitForSeconds(1);testTurn=0;
  yield return new WaitForSeconds(1);Capture("stand");
  Debug.Log($"TEST cockpit {seatedView} steer {bars} speed {velocity} height {eye.transform.position.y-pit.root.position.y} fov {eye.fieldOfView}");
  firstPerson=false;yield return new WaitForSeconds(.25f);
  Debug.Log($"TEST chase {eye.fieldOfView} visible {pit.SuitShown}");Debug.Log("DONE");Application.Quit();
 }
}
