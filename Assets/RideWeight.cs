using UnityEngine;
using static UnityEngine.Mathf;
public partial class Walk {
 [Range(0,1.5f)]public float inertiaView=.8f;
 float surge,bodyDip,dab,lastLong,lastVertical,tipTime,fastStop;
 void StartBalance(){
  surge=bodyDip=dab=lastLong=lastVertical=tipTime=fastStop=0;
 }
 void WeightStep(float dt,float turn,bool braking){
  float along=Vector2.Dot(momentum,Axis(heading));
  float accel=(along-lastLong)/Max(.001f,dt);lastLong=along;
  surge=Lerp(surge,Clamp(-accel/7,-1,1),1-Exp(-dt*8));
  var a=scm.state;
  bool grounded=scm.Ready?a[16]+a[17]>55:lift<.045f;
  float impact=0;
  if(scm.Ready){
   float dv=a[5]-lastVertical;lastVertical=a[5];
   if(grounded)impact=Clamp01((dv-.55f)/4.3f);
  }
  bodyDip=Max(bodyDip*Exp(-dt*7),impact);
  var root=pit.root;
  Vector2 across=Axis(heading+90);
  Vector2 center=new Vector2(root.position.x,z);
  float slope=(earth.Height(center+across*.42f)-earth.Height(center-across*.42f))/.84f;
  float lean=scm.Ready?a[8]:turn*.12f;
  float side=lean+.16f*turn-.54f*slope;
  float support=grounded&&!manual&&!standingMode&&!stuck?1-InverseLerp(.25f,2.1f,velocity):0;
  float leg=Abs(side)>.055f?Sign(side):Abs(dab)>.15f?Sign(dab):-1;
  dab=MoveTowards(dab,leg*support,dt*3.6f);
  if(braking&&velocity>2.7f)fastStop=.95f;
  else fastStop=Max(0,fastStop-dt);
  bool tipping=grounded&&!manual&&!stuck&&velocity<.95f&&fastStop>0&&Abs(slope)>.42f&&Abs(side)>.16f;
  tipTime=MoveTowards(tipTime,tipping?1:0,dt*(tipping?3.7f:6));
  if(tipTime>=1)hit=true;
 }
 System.Collections.IEnumerator WeightTest(){
  Begin(328,true);offset=1.85f;Mount(true);testing=true;benchGas=0;hour=12;orbit=145;
  yield return new WaitForSeconds(.65f);Capture("foot");
  Debug.Log($"TEST foot {dab} chrono {scm.Ready}");
  benchGas=1;firstPerson=true;
  yield return new WaitForSeconds(2.4f);
  Debug.Log($"TEST power {velocity} load {surge} dab {dab}");
  frontTest=true;benchGas=0;yield return new WaitForSeconds(.23f);
  Debug.Log($"TEST brake {velocity} load {surge} fork {scm.state[12]}");Capture("forkDive");
  frontTest=false;firstPerson=false;orbit=0;
  yield return ExpeditionTest();
 }
}
