using UnityEngine;
using static UnityEngine.Mathf;
public partial class Walk {
 [Range(0,24)]public float hour=6.5f;
 [Min(1)]public float dayMinutes=18;
 float rumbleAt;
 float RailLimit(float previous,float next,float worldX){
  if(!closed)return next;
  float side=previous<256?-1:1;
  float x=worldX-Verge.Bend(256),nose=(railClock-6)*14;
  if(Abs(x)<9&&Abs(previous-256)>=6&&Abs(next-256)<6)return 256+side*6;
  if(x>nose-125&&x<nose+7&&Abs(next-256)<2.25f)return 256+side*2.25f;
  return next;
 }
 void DayLight(){
  float sun=Sin((hour-6)*PI/12);
  float daylight=SmoothStep(0,1,InverseLerp(-.26f,.43f,sun));
  float dawn=Exp(-Pow((hour-6.5f)/1.46f,2));
  var tint=Color.Lerp(new Color(.017f,.026f,.054f),new Color(1.09f,1.08f,1.03f),daylight);
  tint=Color.Lerp(tint,new Color(1.18f,.76f,.58f),Exp(-Pow((hour-17.8f)/1.15f,2))*.8f);
  nightLevel=1-daylight;
  Shader.SetGlobalFloat("_Night",nightLevel);
  Shader.SetGlobalVector("_DayTint",(Vector4)tint);
  float phase=(hour-6)*PI/12;
  Vector3 dir=new Vector3(-Cos(phase),Max(.18f,.98f*sun),.48f).normalized;
  Shader.SetGlobalVector("_Solar",new Vector4(dir.x,dir.y,dir.z,daylight*(1-.83f*storm)));
  weather.Direction=dir;
  AdaptLight(daylight);
  Shader.SetGlobalFloat("_MapFog",fogDensity*(1+2.25f*dawn));
 }
 void DayTick(float dt){
  hour=Repeat(hour+dt*.4f/Max(1,dayMinutes)+(Input.GetKeyDown(KeyCode.T)?3:0),24);
  if(rumbleAt>0&&Time.time>=rumbleAt){rumbleAt=0;if(!mute&&lightning)thunder.PlayOneShot(thunder.clip);}
  Glass(dt);
 }
 System.Collections.IEnumerator ExpeditionTest(){
  testing=true;benchGas=0;hour=10;
  Begin(240,true);Mount(true);railClock=6;
  yield return new WaitForSeconds(.65f);Capture("train");
  Debug.Log($"TEST rail {closed} limit {RailLimit(249,251,Verge.Bend(256))} chrono {scm.Ready}");
  Begin(1091,true);Mount(true);standingMode=true;testWeight=.85f;
  yield return new WaitForSeconds(.8f);Capture("ford");
  Debug.Log($"TEST stance {standing} weight {weight} water {TrailLayout.Depth(0,1104)}");
  Begin(1104,true);offset=6;Mount(true);
  yield return new WaitForSeconds(1.6f);Debug.Log($"TEST stuck {stuck} depth {TrailLayout.Depth(offset,z)}");
  testPush=true;yield return new WaitForSeconds(4.5f);
  Debug.Log($"TEST free {!stuck} z {z}");testPush=false;testWeight=0;
  Begin(3828,true);Mount(true);yield return new WaitForSeconds(.6f);Capture("jump");
  Begin(3800,true);Mount(true);heading=camYaw=0;benchGas=1;float highest=0;float flight=0;
  for(float t=Time.time+14;Time.time<t&&z<3855;){if(z>3838&&z<3848){highest=Max(highest,lift);if(scm.state[16]+scm.state[17]<1)flight+=Time.deltaTime;}yield return null;}
  Debug.Log($"TEST lift {highest} air {flight} offset {offset} z {z} speed {velocity} engine {motor.isPlaying}");
  Debug.Log("DONE");Application.Quit();
 }
}
