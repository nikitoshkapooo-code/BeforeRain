using UnityEngine;
public partial class Walk {
 float benchGas=1;
 System.Collections.IEnumerator RoadTest(){
  for(int j=0;j<4;j++){
   StartSection(j);testing=true;frontTest=j==0;
   yield return new WaitForSeconds(2);
   Debug.Log($"ROAD {j} at {z} speed {velocity} wheels {scm.state[14]} {scm.state[15]} wet {Soft(rearPoint,storm)}");
   Capture("stage"+j);
   if(j>=2){
    orbit=43;range=2.5f;elevation=24;
    yield return new WaitForSeconds(.45f);Capture("surface"+j);
    orbit=0;range=3.9f;elevation=16;
   }
   if(j==0){
    frontTest=false;yield return new WaitForSeconds(2);
    Debug.Log("RELEASE "+velocity);frontTest=true;benchGas=0;
    yield return new WaitForSeconds(2);
    Debug.Log("FRONT STOP "+velocity);frontTest=false;benchGas=1;
   }
  }
  Application.Quit();
 }
 System.Collections.IEnumerator RideBench(){
  Begin(forest+56,true);offset=.8f;Mount(true);testing=true;
  yield return new WaitForSeconds(1);
  int f=Time.frameCount;float t=Time.realtimeSinceStartup;
  float worst=0;int slow=0;
  while(Time.realtimeSinceStartup-t<6){
   yield return null;
   worst=Mathf.Max(worst,Time.unscaledDeltaTime);
   if(Time.unscaledDeltaTime>.05f)slow++;
  }
  Debug.Log($"RIDE FPS {(Time.frameCount-f)/(Time.realtimeSinceStartup-t)} slow {slow} worst {worst} speed {velocity} detail {detail} size {Screen.width}x{Screen.height}");
  orbit=143;range=2.3f;testTurn=.68f;
  yield return new WaitForSeconds(.65f);Capture("lean");
  Begin(40,true);Mount(true);testing=true;testTurn=0;benchGas=-1;orbit=43;range=2.2f;
  yield return new WaitForSeconds(2);Capture("reverse");
  Debug.Log("REVERSE "+Vector2.Dot(momentum,Axis(heading)));
  Application.Quit();
 }
}
