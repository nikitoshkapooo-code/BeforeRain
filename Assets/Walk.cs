using System.Collections.Generic;
using UnityEngine;
using static UnityEngine.Mathf;

public partial class Walk:MonoBehaviour {
 [Header("Route • metres")]
 public float forest=1400,finish=12000,speed=1.65f;
 [Range(.2f,4f)]public float sensitivity=1.6f;
 public bool lightning=true;
 Camera eye;
 float z,offset,yaw,pitch,bob,stride,storm,flash,cooldown=1,checkpoint;
 bool auto,paused=true,started,trial,arrived,showInfo,mute;
 const string SaveKey="BeforeRain.Walk";
 readonly Dictionary<int,GameObject> sections=new();
 int last=-999;
 readonly Material[] mats=new Material[10];
 readonly Dictionary<int,Span> wires=new();
 Weather weather;
 SoftEarth earth;
 Dictionary<int,List<Vector3>> obstacles=new();
 public float windStrength=1;
 ChronoGround scm;
 void OnDestroy(){Disconnect();RoadTile.Clear();TrailMarker.points=System.Array.Empty<TrailMarker>();scm?.Dispose();if(reflection)reflection.Release();weather?.Close();}
 AudioSource wind,rain,step,thunder;
 ParticleSystem drops;
 Font font;
 Texture2D Tex(string id)=>Resources.Load<Texture2D>(id);
 AudioSource Sound(string name,bool loop){
  var audio=gameObject.AddComponent<AudioSource>();audio.clip=Resources.Load<AudioClip>(name);audio.loop=loop;
  audio.volume=0;if(loop)audio.Play();return audio;
 }
 public void Setup(){
  if(eye)return;
  if(Application.isPlaying){RoadTile.Bind();TrailMarker.Load();}
  Application.targetFrameRate=60;
  eye=new GameObject("Взгляд").AddComponent<Camera>();eye.tag="MainCamera";
  eye.gameObject.AddComponent<AudioListener>();
  weather=new Weather();eye.fieldOfView=64;eye.farClipPlane=270;eye.nearClipPlane=.045f;eye.clearFlags=CameraClearFlags.Skybox;
  var sky=new Material(Resources.Load<Shader>("Clouds"));sky.mainTexture=Tex("Sky");RenderSettings.skybox=sky;
  string[] names={"grass_ground","grass_medium_01","grass_medium_02","fern_02","Parsley","BerezaFar","SosnaFar","SosnaFar",null,"Bark"};
  for(int j=0;j<names.Length;j++){
   var m=mats[j]=new Material(Resources.Load<Shader>("Field"));m.SetFloat("_Mode",j==9?4:j==0?0:j==8?3:j<5?1:2);
   if(names[j]!=null)m.mainTexture=Tex(names[j]);
  }
  Shader.SetGlobalTexture("_Splatter",Tex("Mud"));
  Shader.SetGlobalTexture("_VisorSky",Tex("Sky"));
  Shader.SetGlobalTexture("_Peat",Tex("Peat"));Shader.SetGlobalTexture("_PeatN",Tex("PeatN"));
  MudBed.Bind();earth=new SoftEarth(mats[0]);
  mats[9].SetTexture("_A",Tex("Bark_N"));
  foreach(string id in new[]{"Asphalt","Asphalt_N","AsphaltR_N"})Shader.SetGlobalTexture("_"+id,Tex(id));
  mats[0].SetTexture("_Sky",Tex("Sky"));
  foreach(string key in new[]{"Ballast","Chips","Chips_N"})mats[0].SetTexture("_"+key,Tex(key));
  mats[0].SetTexture("_Soil",Tex("Mud"));mats[0].SetTexture("_Floor",Tex("forest_ground_04"));
  mats[0].SetTexture("_A",Tex("grass_ground_N"));mats[0].SetTexture("_B",Tex("Mud_N"));mats[0].SetTexture("_C",Tex("forest_ground_04_N"));
  font=Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
  if(Application.isPlaying){
   wind=Sound("Wind",true);rain=Sound("Rain",true);step=Sound("Step",false);thunder=Sound("Thunder",false);
   Rainfall();
  }
  Place(0);
 }
 void Start(){
  if(!Application.isEditor&&System.Array.IndexOf(System.Environment.GetCommandLineArgs(),"-chrono-probe")>=0){
   enabled=false;
   using(var probe=new ChronoGround()){
    bool ok=probe.Probe();
    Debug.Log("CHRONO_PROBE "+(ok?"PASS":"FAIL"));
    Application.Quit(ok?0:1);
   }
   return;
  }
  outfit=Clamp(PlayerPrefs.GetInt("Jersey",0),0,4);
  checkMode=System.Array.IndexOf(System.Environment.GetCommandLineArgs(),"-raincheck")>=0;
  if(!checkMode&&!Application.isEditor)StartCoroutine(CheckRelease());
  Setup();LoadDisplay();
  if(System.Array.IndexOf(System.Environment.GetCommandLineArgs(),"-raincheck")>=0)StartCoroutine(Check());
 }
 bool checkMode;
 System.Collections.IEnumerator Check(){
  checkMode=true;Application.runInBackground=true;
  if(System.Array.IndexOf(System.Environment.GetCommandLineArgs(),"-ultracheck")>=0){adaptive=false;detail=3;scalePct=100;ApplyDisplay();}
  if(System.Array.IndexOf(System.Environment.GetCommandLineArgs(),"-modelcheck")>=0){yield return ModelCheck();yield break;}
  if(System.Array.IndexOf(System.Environment.GetCommandLineArgs(),"-spraycheck")>=0){yield return SprayCheck();yield break;}
  if(System.Array.IndexOf(System.Environment.GetCommandLineArgs(),"-freightcheck")>=0){yield return FreightCheck();yield break;}
  if(System.Array.IndexOf(System.Environment.GetCommandLineArgs(),"-bogtour")>=0){yield return Tour();yield break;}
  if(System.Array.IndexOf(System.Environment.GetCommandLineArgs(),"-marshcheck")>=0){yield return MarshProbe();yield break;}
  foreach(string arg in System.Environment.GetCommandLineArgs())if(arg=="-leader"||arg=="-guest"){yield return CoopTest(arg=="-leader");yield break;}
  if(System.Array.IndexOf(System.Environment.GetCommandLineArgs(),"-opening")>=0){yield return OpeningCheck();yield break;}
  if(System.Array.IndexOf(System.Environment.GetCommandLineArgs(),"-surfacecheck")>=0){yield return SurfaceCheck();yield break;}
  if(System.Array.IndexOf(System.Environment.GetCommandLineArgs(),"-weight")>=0){yield return WeightTest();yield break;}
  if(System.Array.IndexOf(System.Environment.GetCommandLineArgs(),"-journey")>=0){yield return JourneyTest();yield break;}
  if(System.Array.IndexOf(System.Environment.GetCommandLineArgs(),"-tumble")>=0){yield return TumbleTest();yield break;}
  if(System.Array.IndexOf(System.Environment.GetCommandLineArgs(),"-posture")>=0){yield return PostureTest();yield break;}
  if(System.Array.IndexOf(System.Environment.GetCommandLineArgs(),"-highway")>=0){yield return HighwayTest();yield break;}
  if(System.Array.IndexOf(System.Environment.GetCommandLineArgs(),"-helmet")>=0){yield return HelmetTest();yield break;}
  if(System.Array.IndexOf(System.Environment.GetCommandLineArgs(),"-expedition")>=0){yield return ExpeditionTest();yield break;}
  if(System.Array.IndexOf(System.Environment.GetCommandLineArgs(),"-roadtest")>=0){yield return RoadTest();yield break;}
  if(System.Array.IndexOf(System.Environment.GetCommandLineArgs(),"-ridebench")>=0){yield return RideBench();yield break;}
  if(System.Array.IndexOf(System.Environment.GetCommandLineArgs(),"-wheeltest")>=0){
   Begin(0,true);Mount(true);testing=true;
   yield return new WaitForSeconds(2);
   testPull=true;yield return new WaitForSeconds(1.6f);
   Debug.Log($"WHEEL pitch {scm.state[7]*Rad2Deg} speed {velocity} load {scm.state[16]}");
   orbit=72;Capture("wheelie");lockTest=true;
   yield return new WaitForSeconds(.65f);
   Debug.Log($"BRAKE pitch {scm.state[7]*Rad2Deg} speed {velocity} wheels {scm.state[14]} {scm.state[15]}");
   yield return new WaitForSeconds(3);Debug.Log("STOP "+velocity);
   Application.Quit();yield break;
  }
  foreach(float softness in new[]{.12f,.9f}){
   float speedTest=0,spinTest=0;
   for(int j=0;j<360;j++){
    spinTest=Min(22,spinTest+(10+9*softness)/120);
    spinTest=MoveTowards(spinTest,speedTest,4*(1-softness)/120);
    speedTest=MudBed.Advance(speedTest,spinTest,softness,0,0,1f/120,false,true);
   }
   Debug.Log("Traction "+softness+" speed "+speedTest);
  }
  if(System.Array.IndexOf(System.Environment.GetCommandLineArgs(),"-retinacheck")>=0){
   DisplayMode(true);yield return new WaitForSecondsRealtime(2);
   Debug.Log("RETINA "+Screen.width+"x"+Screen.height+" "+Screen.fullScreenMode);
   DisplayMode(false);yield return new WaitForSecondsRealtime(1);
  }
  Debug.Log("MAP start "+RoadTile.Surface(0,0)+" forest "+RoadTile.Surface(Verge.Bend(forest)+.8f,forest)+" markers "+TrailMarker.points.Length);
  Begin(0,true);
  yield return new WaitForSeconds(.65f);
  Capture("meadow");
  Debug.Log("Cable A "+wires[0].Displacement);
  yield return new WaitForSeconds(1.3f);
  Debug.Log("Cable B "+wires[0].Displacement);
  Capture("gust");
  Place(forest+56);auto=true;cooldown=10;
  int keep=detail,keptScale=scalePct;
  auto=false;
  for(int k=0;k<4;k++){
   detail=k;scalePct=new[]{70,85,100,100}[k];ApplyDisplay();
   yield return new WaitForSeconds(1);
   int f=Time.frameCount;float t=Time.realtimeSinceStartup;
   yield return new WaitForSeconds(2);
   Debug.Log("PROFILE "+k+" FPS "+(Time.frameCount-f)/(Time.realtimeSinceStartup-t)+" scale "+activeScale+" screen "+Screen.width+"x"+Screen.height);
  }
  detail=keep;scalePct=keptScale;ApplyDisplay();auto=true;
  int fromFrame=Time.frameCount;float startTime=Time.realtimeSinceStartup;
  yield return new WaitForSeconds(3);
  Debug.Log("Forest FPS "+(Time.frameCount-fromFrame)/(Time.realtimeSinceStartup-startTime));
  Capture("forest");
  Debug.Log("CHECK position="+z+" storm="+storm+" rain="+drops.particleCount);
  Mount(true);testing=lockTest=true;offset=.8f;
  yield return new WaitForSeconds(2);Capture("skid");Debug.Log("DEPTH "+earth.Depth(rearPoint));Debug.Log("Slip "+slip+" speed "+velocity);
  lockTest=false;yield return new WaitForSeconds(3);Capture("bike");orbit=38;elevation=24;range=2.8f;yield return new WaitForSeconds(.4f);Capture("mud");orbit=0;elevation=16;range=3.9f;Debug.Log("Speed "+velocity);
  var track=pit.root.position;var course=pit.root.forward;
  yield return new WaitForSeconds(2);
  eye.transform.position=track+Vector3.up*1.72f-course*2.4f+Vector3.Cross(Vector3.up,course)*.44f;
  eye.transform.LookAt(track+course*1.5f);
  Capture("rut");Debug.Log("Travel "+Vector3.Distance(track,pit.root.position));
  Debug.Log("SCM cells="+scm.cells+" load="+scm.load+" force="+scm.pull+" sink="+scm.burial);
  var rut=rearPoint;float initial=earth.Depth(rut);
  Place(5);Mount(true);heading=camYaw=90;
  yield return new WaitForSeconds(2);Debug.Log("FIELD x="+offset+" z="+z);Capture("field");
  testTurn=1;yield return new WaitForSeconds(4);Debug.Log("TURN "+heading);
  Debug.Log("RETURN depth "+earth.Depth(rut)+" was "+initial);
  testTurn=0;Place(rut.y);offset=rut.x-Verge.Bend(z);Mount(true);heading=camYaw=90;
  yield return new WaitForSeconds(.85f);Debug.Log("CROSS depth "+earth.Depth(rut));
  Place(0);Mount(true);heading=camYaw=90;offset=34;
  yield return new WaitForSeconds(.45f);Capture("loop");orbit=180;elevation=1;range=.5f;lockTest=true;
  yield return new WaitForSeconds(.4f);Capture("portrait");orbit=108;range=2.2f;elevation=9;
  yield return new WaitForSeconds(.3f);Capture("side");Fall();
  yield return new WaitForSeconds(.92f);Capture("crash");
  yield return new WaitForSeconds(.6f);Debug.Log("STAND "+walkingBack+" distance "+DistanceToBike());
  if(walkingBack){z=parked.z;offset=parked.x-Verge.Bend(z);Recover();}
  Debug.Log($"BIKE stroke {minFront} {maxFront} rear {minRear} {maxRear} drift {maxSlide}");
  Debug.Log("REMOUNT "+riding);Application.Quit();
 }
 void Capture(string name){
  var rt=RenderTexture.GetTemporary(960,540,24);eye.targetTexture=rt;CameraPass.Draw(eye);
  RenderTexture.active=rt;var tex=new Texture2D(960,540,TextureFormat.RGB24,false);
  tex.ReadPixels(new Rect(0,0,960,540),0,0);tex.Apply();
  System.IO.File.WriteAllBytes(System.IO.Path.Combine(Application.temporaryCachePath,name+".jpg"),tex.EncodeToJPG(94));
  Debug.Log("CAPTURE "+Application.temporaryCachePath);
  RenderTexture.active=null;eye.targetTexture=null;RenderTexture.ReleaseTemporary(rt);Destroy(tex);
 }
 void Rainfall(){
  drops=new GameObject("Косой дождь").AddComponent<ParticleSystem>();drops.gameObject.layer=2;drops.Stop(true,ParticleSystemStopBehavior.StopEmittingAndClear);
  var main=drops.main;main.simulationSpace=ParticleSystemSimulationSpace.World;main.maxParticles=6800;main.startLifetime=.84f;main.startSize=.016f;main.startSpeed=0;
  var emission=drops.emission;emission.rateOverTime=0;
  var shape=drops.shape;shape.shapeType=ParticleSystemShapeType.Box;shape.scale=new Vector3(22,.1f,22);
  var vel=drops.velocityOverLifetime;vel.enabled=true;vel.space=ParticleSystemSimulationSpace.World;vel.y=-18;vel.x=-3;vel.z=1;
  var r=drops.GetComponent<ParticleSystemRenderer>();r.renderMode=ParticleSystemRenderMode.Stretch;r.lengthScale=1;r.velocityScale=.029f;
  r.sharedMaterial=new Material(Resources.Load<Shader>("Water"));drops.Play();
 }
 readonly Dictionary<int,GameObject> blades=new();
 void RemoveMesh(GameObject obj){
  var mesh=obj.GetComponent<MeshFilter>().sharedMesh;
  if(Application.isPlaying){Destroy(mesh);Destroy(obj);}
  else{DestroyImmediate(mesh);DestroyImmediate(obj);}
 }
 int bladeSection=int.MinValue;
 void Stream(){
  int n=FloorToInt((z+9)/32);
  if(n!=bladeSection){
  bladeSection=n;
  foreach(int i in new List<int>(blades.Keys))if(Abs(n-i)>1){
   RemoveMesh(blades[i]);blades.Remove(i);
  }
  for(int j=n-1;j<=n+1;j++)if(!blades.ContainsKey(j)){
   var close=blades[j]=new GameObject("Травинки "+j);close.transform.parent=transform;close.layer=2;
   close.AddComponent<MeshFilter>().sharedMesh=new Verge(j,forest,true).mesh;
   close.AddComponent<MeshRenderer>().sharedMaterial=mats[8];
  }
  }
  n=FloorToInt(z/32);if(n==last){WoodNear(n,false);return;}last=n;
  foreach(int i in new List<int>(sections.Keys))if(Abs(n-i)>7){
   RemoveMesh(sections[i]);sections.Remove(i);wires.Remove(i);obstacles.Remove(i);forests.Remove(i);
  }
  for(int j=n-7;j<=n+7;j++)if(!sections.ContainsKey(j)){
   var o=sections[j]=new GameObject("Участок "+j);o.transform.parent=transform;
   Pool(o,j);var sector=new Verge(j,forest);obstacles[j]=sector.trunks;forests[j]=sector.grove;
   o.AddComponent<MeshFilter>().sharedMesh=sector.mesh;
   o.AddComponent<MeshRenderer>().sharedMaterials=mats;
   if((j+1)*32<forest)wires[j]=new Span(o,j,mats[8]);
  }
  WoodNear(n,true);
 }
 public void Place(float at){
  z=at;offset=0;pitch=0;stride=bob=0;auto=false;cooldown=1;flash=0;
  yaw=Rad2Deg*Atan((Verge.Bend(z+12)-Verge.Bend(z))/12);
  Stream();View();weather.Tick(eye,0,storm,true);
 }
 void View(){
  DayLight();Shader.SetGlobalFloat("_MapLight",exposure);
  storm=rainOverride>=0?rainOverride:SmoothStep(0,1,InverseLerp(forest-4,forest+25,z));
  Shader.SetGlobalFloat("_Storm",storm);Shader.SetGlobalFloat("_Flash",lightning?flash:0);
  eye.transform.position=Verge.Point(offset,z)+Vector3.up*(1.59f+.027f*Sin(stride*2)*bob);
  eye.transform.rotation=Quaternion.Euler(pitch,yaw,.38f*Sin(stride)*bob);
  Grass();earth.Draw(offset+Verge.Bend(z),z,forest);
  if(riding)Chase();DrawWet();
  if(!drops)return;
  drops.transform.position=eye.transform.position+new Vector3(1.7f,9,0);
  var emission=drops.emission;emission.rateOverTime=storm*6800;
  rain.volume=mute?0:storm*.82f;
 }
 void Wind(float dt){
  weather.Tick(eye,dt*windStrength,storm,false);
  foreach(var span in wires.Values)span.Step(dt*windStrength,weather.gust);
  if(drops){var vel=drops.velocityOverLifetime;vel.x=-1.85f-weather.gust*1.48f;}
  if(wind){
   float rush=riding?InverseLerp(2,20,velocity):0;
   wind.volume=mute?0:Clamp01(.26f+weather.gust*.21f+.43f*rush);
   wind.pitch=Lerp(wind.pitch,1+.32f*rush,1-Exp(-6*Time.deltaTime));
  }
 }
 void Save(){if(!started||trial)return;PlayerPrefs.SetFloat(SaveKey,z);PlayerPrefs.Save();}
 void OnApplicationQuit()=>Save();
 void OnDisable(){Cursor.lockState=CursorLockMode.None;Cursor.visible=true;}
 void OnApplicationFocus(bool focus){if(!checkMode&&!focus&&started&&!paused)Pause(true);}
 void Pause(bool state){
  if(cars!=null)foreach(var car in cars){if(state)car.pass.Pause();else car.pass.UnPause();}
  if(riding){engineSound.PauseRide(state);}
  Time.timeScale=state?0:1;paused=state;Cursor.lockState=state?CursorLockMode.None:CursorLockMode.Locked;Cursor.visible=state;
  if(state)Save();
 }
 void Begin(float at,bool preview){
  if(hauling)DropVan();vanPull=vanSpeed=0;mireTip=null;
  NewRun();marshId=-1;marshHint=null;visits=0;hold=sprintStart=sprintResult=0;prevRoad=at;options=false;ClearCrash();Mount(false);trial=preview;started=true;arrived=false;Place(at);Pause(false);
 }
 // One short swept contact per tyre every 0.1 s, including the current frame.
 readonly Vector4[] stemPath=new Vector4[48],stemForce=new Vector4[48];
 readonly bool[] stemTouch=new bool[2];
 readonly int[] stemSlot={0,24};
 float stemClock;
 void LateUpdate(){
  if(paused||pit==null)return;
  stemClock+=Time.deltaTime;
  for(int k=0;k<2;k++){
   var wheel=k==0?pit.front:pit.rear;
   Vector3 p=wheel.position;
   bool grounded=(riding||crash!=null)&&(riding&&scm.Ready?scm.state[16+k]>5:p.y-earth.Height(new Vector2(p.x,p.z))<.34f);
   if(!grounded){stemTouch[k]=false;continue;}
   int i=stemSlot[k];
   var path=stemPath[i];
   Vector2 here=new Vector2(p.x,p.z),last=new Vector2(path.z,path.w);
   bool reset=!stemTouch[k]||(here-last).sqrMagnitude>16;
   if(reset||stemClock-stemForce[i].w>=.10f){
    i=stemSlot[k]=24*k+(i+1)%24;
    var start=reset?here:last;
    path=new Vector4(start.x,start.y,p.x,p.z);
    stemForce[i]=new Vector4(pit.root.forward.x,pit.root.forward.z,1,stemClock);
   }
   var dir=here-new Vector2(path.x,path.y);
   if(dir.sqrMagnitude>.0001f){
    dir.Normalize();stemForce[i].x=dir.x;stemForce[i].y=dir.y;
   }
   path.z=p.x;path.w=p.z;stemPath[i]=path;stemForce[i].z=stemClock+1;stemTouch[k]=true;
  }
  Shader.SetGlobalFloat("_StemTime",stemClock+1);
  Shader.SetGlobalVectorArray("_StemPath",stemPath);
  Shader.SetGlobalVectorArray("_StemForce",stemForce);
 }
 void Update(){
  NetworkTick();
  if(lobby){if(Input.GetKeyDown(KeyCode.Escape))lobby=false;return;}
  if(prologue){if(!checkMode)OpeningTick();return;}
  BalanceFPS();
  avgFrame=Lerp(avgFrame,Time.unscaledDeltaTime,.06f);
  if(options){if(Input.GetKeyDown(KeyCode.Escape))CloseDisplay();return;}
  if(!checkMode&&Input.GetKeyDown(KeyCode.Escape)&&started&&!arrived)Pause(!paused);
  if(paused){if(!started)Wind(Min(.05f,Time.deltaTime));return;}
  float dt=Min(Time.deltaTime,.08f);departure=Max(0,departure-dt);Landmarks(dt);Stops(dt);Highway(dt);DayTick(dt);
  if(Input.GetKeyDown(KeyCode.H))showInfo=!showInfo;
  if(!checkMode&&Input.GetKeyDown(KeyCode.F))auto=!auto;
  MarshTick(dt);BackwaterTick(dt);LastRun(dt,!checkMode&&Input.GetKeyDown(KeyCode.J),!checkMode&&Input.GetKey(KeyCode.X));
  if(crash)TrackBike();
  if(crash&&!walkingBack){Shader.SetGlobalFloat("_BeamPower",0);CrashView(dt);Wind(dt);return;}
  if(!checkMode&&Input.GetKeyDown(KeyCode.B)){if(walkingBack)Recover();else Mount(!riding);}
  if(!checkMode&&riding&&Input.GetKeyDown(KeyCode.G)){Fall();return;}
  if(riding){
   approach=new Vector3(momentum.x,scm.Ready?scm.state[5]:launchY,momentum.y);
   carriedSpeed=Vector3.Lerp(carriedSpeed,approach,1-Exp(-dt*8));
   var before=pit.root.rotation;
   Ride(dt);
   var change=pit.root.rotation*Quaternion.Inverse(before);
   change.ToAngleAxis(out float angle,out Vector3 axis);
   if(angle>180)angle-=360;
   if(angle!=0&&axis.sqrMagnitude>0)previousAngular=Vector3.ClampMagnitude(axis*(angle*Deg2Rad/Max(.001f,dt)),7);
   else previousAngular=Vector3.zero;
   Duel();if(!riding)return;
   if(launchCrash||(hit&&!testing)){launchCrash=false;Fall();return;}}else{
  yaw+=Input.GetAxisRaw("Mouse X")*sensitivity;
  pitch=Clamp(pitch-Input.GetAxisRaw("Mouse Y")*sensitivity,-79,79);
  Vector2 input=new Vector2(Input.GetAxisRaw("Horizontal"),Input.GetAxisRaw("Vertical"));
  if(checkMode)input=Vector2.zero;
  if(input.sqrMagnitude>.01f)auto=false;
  float dist=dt*speed*(Input.GetKey(KeyCode.LeftShift)?1.78f:1);
  float old=z,x=offset;
  if(auto){
   z+=dist;offset=MoveTowards(offset,0,dt);
  }else{
   var v=Quaternion.Euler(0,yaw,0)*Vector3.ClampMagnitude(new Vector3(input.x,0,input.y),1)*dist;
   z=Max(0,z+v.z);offset+=v.x+Verge.Bend(old)-Verge.Bend(z);
  }
  z=RailLimit(old,z,offset+Verge.Bend(z));
  if(z>12005.6f&&z<12012.4f&&Abs(offset+Verge.Bend(z)-Verge.Bend(12000)-2)<4.9f){z=old;offset=x;}
  float moved=Vector2.Distance(new Vector2(old,x+Verge.Bend(old)),new Vector2(z,offset+Verge.Bend(z)));
  bob=MoveTowards(bob,moved>.001f?1:0,dt*6);
  stride+=moved*4.25f;
  if(FloorToInt(stride/PI)!=FloorToInt((stride-moved*4.25f)/PI)&&!mute){
   step.pitch=Random.Range(.84f,1.1f);step.volume=.33f;step.Play();
  }
  }
  flash=MoveTowards(flash,0,dt*3);
  if(storm>.18f&&(cooldown-=dt)<=0){
   cooldown=Random.Range(12,33);flash=Random.Range(.48f,.86f);
   if(!mute){thunder.pitch=Random.Range(.82f,1.06f);thunder.volume=.83f;if(lightning)rumbleAt=Time.time+Random.Range(330,1680)/343f;}
  }
  Stream();Wind(dt);View();
  if((checkpoint+=dt)>15){checkpoint=0;Save();}
  if((z>=finish-5&&z<finish+10&&Abs(offset)<9&&(!riding||velocity<.48f))||z>finish+85){arrived=true;Pause(true);}
 }
 void OnGUI(){
  if(checkMode)return;
  float s=Min(Screen.width/1280f,Screen.height/720f);
  GUI.matrix=Matrix4x4.Scale(new Vector3(s,s,1));
  float w=Screen.width/s,h=Screen.height/s;
  void Text(string a,float x,float y,int size,Color c){
   var st=new GUIStyle(GUI.skin.label){font=font,fontSize=size};st.normal.textColor=c;
   GUI.Label(new Rect(x,y,680,size+14),a,st);
  }
  var cream=new Color(1,.92f,.77f);
  if(lobby){LobbyGUI(w,h);return;}
  if(prologue){OpeningGUI(w,h);return;}
  if(!paused&&departure>0)OpeningGUI(w,h);
  if(fpsOn)Text($"{1/Max(.001f,avgFrame):0} FPS    {activeScale}%",w-190,24,18,cream);
  if(options){DisplayPanel(h);return;}
  if(!paused){
   if(runHint!=null)Text(runHint,24,201,18,shock>.2f?new Color(1,.4f,.22f):Color.white);
   if(mireTip!=null)Text(mireTip,24,171,17,cream);
   if(marshHint!=null)Text(marshHint,24,171,18,cream);
   if(link!=null)Text(Status(),24,76,17,cream);
   if(stopHint!="")Text(stopHint,24,106,20,Color.white);
   if(visits!=0)Text("Точки   "+((visits&1)+((visits>>1)&1)+((visits>>2)&1)+((visits>>3)&1))+"/4"+((visits&10)==2?"    Посылка → башня на 2,34 км":""),24,137,17,cream);
   Text($"{(int)hour:00}:{(int)(hour*60)%60:00}   {Waypoint()}",24,22,17,cream);
   if(showInfo)Text("↑ ↓  вес    R  стойка    V  протереть    T  +3 часа",24,52,16,cream);
   if(crash)Text(walkingBack?(CanRecover()?"B   поднять и сесть":$"До питбайка {DistanceToBike():0.0} м"):CanStand()?"E   встать":"",34,h-100,21,cream);
   if(riding)Text(RouteSurface.Names[RouteSurface.Stage(z)],w-240,h-90,17,cream);
   if(riding)Text($"{velocity*3.6f:0} км/ч    {(slip>6?"БУКС":"")} ",w-240,h-60,21,cream);
   if(showInfo&&riding)Text(scm.Ready?$"SCM    Заднее колесо   {scm.burial*100:0.0} см    Нагрузка   {scm.load:0} Н    Тяга   {scm.pull:0} Н":"Упрощённая модель грунта",34,h-94,17,cream);
   if(Online&&riding&&peerMode==1){
    if(towRole!=0)Text($"Y  Отцепить  ·  {ropeLength:0.0} м  ·  {tension:0} Н  {(towRole==(hosting?1:2)?"U тянуть   I ослабить":"")}",34,h-154,18,cream);
    else if(Vector3.Distance(pit.root.position,targetPos)<6.5f)Text("Y   Буксировать напарника · остановитесь рядом",34,h-154,18,cream);
   }
   if(showInfo&&riding&&scm.Ready)Text($"Вилка {scm.state[12]*100:+0.0;-0.0;0} см    Задняя {scm.state[13]*100:+0.0;-0.0;0} см    Снос {Abs(slide):0.0} м/с",34,h-122,17,cream);
   if(showInfo)Text($"{z/1000:0.00}  /  {finish/1000:0.#} км     {(auto?"АВТОХОД":"")}    {(trial?"ПРОБНАЯ ПРОГУЛКА":"")}",34,h-58,19,Color.white);
   return;
  }
  GUI.color=new Color(.025f,.034f,.064f,.77f);GUI.DrawTexture(new Rect(0,0,514,h),Texture2D.whiteTexture);GUI.color=Color.white;
  ReleasePanel();
  float y=h*.5f-325;
  Text("Д О Р О Г А     /     1 2   К М",54,y,16,cream);
  Text(arrived?"Доехали.":"До грозы",50,y+32,66,Color.white);
  Text(started?$"{z/1000:0.00} км     ·     "+(trial?"Пробная прогулка":"Просёлочная дорога"):"Магистраль, грязь, гравий и болото.",54,y+126,21,Color.white);
  y+=153;
  bool Button(string a){
   Rect r=new Rect(55,y,399,33);bool hover=r.Contains(Event.current.mousePosition);
   GUI.color=hover?cream:new Color(1,1,1,.11f);GUI.DrawTexture(r,Texture2D.whiteTexture);GUI.color=Color.white;
   Text(a,70,y+5,19,hover?Color.black:Color.white);y+=35;return GUI.Button(r,"",GUIStyle.none);
  }
  if(Button("Куртка   ·   "+outfits[outfit]+"    ›")){
   outfit=(outfit+1)%outfits.Length;PlayerPrefs.SetInt("Jersey",outfit);PlayerPrefs.Save();pit?.Livery(outfit);
  }
  if(Button(link==null?"Заезд вдвоём   ·   локальная сеть":"Заезд вдвоём   ·   соединение"))lobby=true;
  if(link!=null){
   if(Button("Продолжить"))Pause(false);
   if(Button("Выйти из заезда")){Disconnect();started=false;Mount(false);ClearCrash();}
   return;
  }
  if(!started||arrived){if(Button("Новая игра   ·   Мельниково → Нылга"))PlayOpening();}
  if(Button("Графика    ·    "+tiers[detail]))options=true;
  float saved=PlayerPrefs.GetFloat(SaveKey,0);
  if(started&&!arrived){if(Button("Продолжить"))Pause(false);}
  else if(saved>0&&saved<finish&&Button($"Продолжить с {saved/1000:0.00} км"))Begin(saved,false);
  if(Button("Старт   ·   "+RouteSurface.Names[routeStart]+"    ›"))routeStart=(routeStart+1)%RouteSurface.Names.Length;
  if(Button("Ехать   ·   "+RouteSurface.Names[routeStart]))StartSection(routeStart);
  if(Button("Мотокросс   ·   кольца")){Begin(0,true);offset=30;yaw=90;Mount(true);}
  var spawn=System.Array.Find(TrailMarker.points,m=>m.kind==TrailMarker.Kind.Start);
  if((started&&!arrived||spawn)&&Button(spawn?"Питбайк   ·   моя точка":"Питбайк   ·   со старта")){
   if(spawn)MapStart(spawn);else{Begin(0,false);Mount(true);}
  }
  if(Button("Пешком   ·   от магистрали"))Begin(0,false);
  if(Button("У кромки леса   ·   без сохранения"))Begin(forest-5,true);
  if(Button(lightning?"Вспышки молний   ·   вкл":"Вспышки молний   ·   выкл"))lightning=!lightning;
  if(Button(mute?"Включить звук":"Выключить звук")){mute=!mute;AudioListener.volume=mute?0:1;}
  Text("Shift  передний    Пробел  задний    Ctrl  дыбы",54,h-94,17,cream);
  Text("Q / E  пинки     Tab  вид    B  байк    H  путь",54,h-64,17,cream);
 }
}
