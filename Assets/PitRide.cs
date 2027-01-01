using UnityEngine;
using static UnityEngine.Mathf;
public partial class Walk {
 PitModel pit;
 ParticleSystem dirt;
 AudioSource motor;
 bool pullUp,testPull;
 float pitchAssist;
 bool riding,testing,lockTest;
 float velocity,spin,slide,steer,orbit,slip;
 void Mount(bool on){
  if(on&&scm==null)scm=new ChronoGround();
  if(on&&pit==null){
   pit=new PitModel();
   var g=new GameObject("Брызги");g.layer=2;
   dirt=g.AddComponent<ParticleSystem>();dirt.Stop();
   var m=dirt.main;m.simulationSpace=ParticleSystemSimulationSpace.World;m.gravityModifier=1.6f;m.startLifetime=.54f;m.startColor=new Color(.18f,.103f,.072f);
   var em=dirt.emission;em.enabled=false;var sh=dirt.shape;sh.enabled=false;
   g.GetComponent<ParticleSystemRenderer>().sharedMaterial=new Material(Resources.Load<Shader>("Clods"));
   dirt.Play();
   engineSound=pit.root.gameObject.AddComponent<SingleCylinder>();motor=engineSound.Init();
  }
  kickTime=2;launchCrash=false;if(on){pit.kick=0;pit.Livery(outfit);}
  carriedSpeed=previousAngular=Vector3.zero;StartBalance();LeaveSeat();throttle=bars=0;ResetPosture();scm?.Reset();debt=0;pitchAssist=0;
  if(on){lift=launchY=0;heading=camYaw=yaw;momentum=Vector2.zero;compression=Verge.Alt(offset,z);heave=0;}
  riding=on;auto=false;velocity=spin=slide=steer=orbit=slip=0;
  if(pit!=null){pit.root.gameObject.SetActive(on);if(on){pit.ResetMotion();engineSound.StartRide();}}
  if(!on)yaw=heading;pitch=0;
 }
 float heading,testTurn,camYaw,compression,heave;
 Vector2 rearPoint,momentum;
 static Vector2 Axis(float degrees)=>new Vector2(Sin(degrees*Deg2Rad),Cos(degrees*Deg2Rad));
 static float Soft(Vector2 p,float rain)=>MudBed.Sample(p,rain);
 void Ride(float dt){
  hit=false;KickInput(dt);
  float input=(Input.GetKey(KeyCode.W)?1:0)-(Input.GetKey(KeyCode.S)?1:0);
  bool brake=lockTest||(!checkMode&&Input.GetKey(KeyCode.Space));
  frontHeld=checkMode?frontTest:Input.GetKey(KeyCode.LeftShift)||Input.GetKey(KeyCode.RightShift);
  pullUp=!frontHeld&&!brake&&(checkMode?testPull:Input.GetKey(KeyCode.LeftControl)||Input.GetKey(KeyCode.RightControl));
  if(!checkMode&&Input.GetKeyDown(KeyCode.Tab))firstPerson=!firstPerson;
  if(input!=0||brake||frontHeld)auto=false;
  float gas=testing?benchGas:auto?1:input;
  float turn=testing?testTurn:Input.GetAxisRaw("Horizontal");
  bars=DriveAxis(bars,turn,dt);
  turn=bars*Lerp(1,.72f,InverseLerp(4,17,velocity));
  throttle=MoveTowards(throttle,gas,dt*(Abs(gas)<Abs(throttle)||gas*throttle<0?10:4.7f));
  gas=brake?0:throttle*(steady?.54f:1);
  var p=new Vector2(offset+Verge.Bend(z),z);
  float mud=Soft(p,storm);RiderInput(dt,ref gas,mud,p);if(manual)brake=false;
  if(scm.Ready){PhysicalRide(dt,p,gas,turn,brake,ref mud);}else{
  if(brake){gas=0;spin=0;}
  int steps=Max(1,CeilToInt(dt*120));float h=dt/steps;
  for(int n=0;n<steps;n++){
   steer=MoveTowards(steer,turn,h*2.9f);
   var f=Axis(heading);
   float previousSide=Vector2.Dot(momentum,Axis(heading+90));
   float speedNow=Vector2.Dot(momentum,f);
   bool stopping=gas*speedNow<-.25f;
   float depth=Max(0,earth.Depth(p-f*.59f));
   mud=Soft(p-f*.59f,storm);
   float demand=gas>0?16*gas:gas<0?3.2f*gas:speedNow;
   if(!brake)spin=MoveTowards(spin,stopping?0:demand,h*(gas==0?32:5.1f+7*mud));
   if(!frontHeld&&!brake&&lift<.04f)spin=MoveTowards(spin,speedNow,h*4*(1-mud));
   slip=Abs(spin-speedNow);
   float slope=(earth.Height(p+f*.59f)-earth.Height(p-f*.59f))/1.18f;
   float next=MudBed.Advance(speedNow,spin,mud,depth,slope,h,brake,lift<.04f);
   next=Clamp(next,-4,16);
   if(stuck)next=manual?pushSign:0;
   if(frontHeld)next=MoveTowards(speedNow,0,h*5);
   heading+=steer*Clamp(next*25,-88,88)*h/(1+.032f*Abs(next));
   var right=Axis(heading+90);
   float side=Vector2.Dot(momentum,right);
   float lateral=Max(1.45f,12-7*mud-slip*.25f*mud);
   slide=MoveTowards(side,0,h*lateral);
   f=Axis(heading);
   momentum=Vector2.ClampMagnitude(f*next+right*slide,Sqrt(next*next+previousSide*previousSide));
   p+=momentum*h;
   int section=FloorToInt(p.y/32);
   for(int j=section-1;j<=section+1;j++)if(obstacles.TryGetValue(j,out var list))
    foreach(var tree in list){
     Vector2 delta=p-new Vector2(tree.x,tree.z);
     float radius=.43f+tree.y;
     if(delta.sqrMagnitude>=radius*radius)continue;
     var normal=delta.normalized;p+=normal*(radius-delta.magnitude);
     if(Vector2.Dot(momentum,normal)<-6.5f)hit=true;
     momentum-=normal*Min(0,Vector2.Dot(momentum,normal))*1.12f;
    }
   rearPoint=p-f*.59f;
   float roll=momentum.magnitude*h;
   if(!scm.Ready&&RouteSurface.Kind(offset,z)!=RouteSurface.Asphalt&&lift<.04f&&roll>.00001f)earth.Press(p+f*.59f,f,Soft(p+f*.59f,storm),roll*.32f,false);
   if(!scm.Ready&&RouteSurface.Kind(offset,z)!=RouteSurface.Asphalt&&lift<.04f&&(roll>.00001f||slip>.3f))earth.Press(rearPoint,f,Soft(rearPoint,storm),roll*.54f+slip*h*.024f,true);
   pit.rear.Rotate(Vector3.right,spin*h*Rad2Deg/.3f);
   pit.front.Rotate(Vector3.right,frontHeld?0:next*h*Rad2Deg/.3f);
  }
  velocity=momentum.magnitude;z=p.y;offset=p.x-Verge.Bend(z);
  var root=pit.root;
  if(lift<.04f&&velocity>.1f&&RouteSurface.Kind(offset,z)!=RouteSurface.Asphalt)
   earth.Imprint(rearPoint,Axis(heading),slip);
  float back=earth.Height(rearPoint),front=earth.Height(p+Axis(heading)*.59f);
  float target=(front+back)*.5f;
  float tilt=Atan((back-front)/1.18f)*Rad2Deg;
  float previous=root.position.y-.59f*Sin(pitchAssist*Deg2Rad);
  if(dt>0&&Abs(previous-target)<4&&Vector2.Distance(new Vector2(root.position.x,root.position.z),p)<2){
   launchY-=dt*12;
   lift=Max(0,previous+launchY*dt-target);
   if(lift<=0){if(launchY< -8.5f)hit=true;launchY=Clamp((target-previous)/dt,-6,6);}
  }else lift=launchY=0;
  pitchAssist=MoveTowards(pitchAssist,pullUp?27*InverseLerp(.8f,4,velocity):0,dt*44);
  tilt-=pitchAssist;
  root.position=new Vector3(p.x,target+lift+.59f*Sin(pitchAssist*Deg2Rad),z);
  float lean=-steer*Min(velocity*2,22);
  root.rotation=Quaternion.Euler(tilt,heading,0);
  pit.fork.localRotation=Quaternion.AngleAxis(steer*13,new Vector3(0,1,-.5f));
  pit.body.localRotation=Quaternion.Euler(0,0,lean);
  compression=SmoothDamp(compression,target,ref heave,.095f,50,dt);
  pit.body.localPosition=Vector3.up*(Clamp(compression-target,-.068f,.065f)+Sin(Time.time*38)*.003f);
  }
  var rigRoot=pit.root;
  WeightStep(dt,turn,frontHeld||brake||gas<0);
  pit.Animate(dt,turn,Vector2.Dot(momentum,Axis(heading)),slide,scm.Ready?scm.state[13]:0,scm.Ready?scm.state[7]:0,standing,weight,effort,walkPhase,dab,bodyDip);
  camYaw=LerpAngle(camYaw,heading,1-Exp(-dt*8));
  Motor(gas,mud,dt);
  float churn=Clamp01(slip*.066f+Max(0,earth.Depth(rearPoint))*3);
  int kind=RouteSurface.Kind(offset,z);
  TyreSmoke(dt,kind==RouteSurface.Asphalt);
  float spray=lift>.04f||kind==RouteSurface.Asphalt?0:(slip*34+velocity*9)*mud*mud*dt;
  for(int j=0;j<FloorToInt(spray+Random.value);j++){
   var e=new ParticleSystem.EmitParams{position=pit.rear.position-Vector3.up*.19f-rigRoot.forward*.18f+rigRoot.right*Random.Range(-.06f,.06f),
    velocity=Vector3.Lerp(Vector3.zero,rigRoot.forward*velocity,.34f)-Sign(spin)*rigRoot.forward*Random.Range(.6f,1.8f+slip*.18f)+rigRoot.right*Random.Range(-1.15f,1.15f)+Vector3.up*Random.Range(.4f,1.8f+churn*2.7f),
    rotation=Random.Range(0,360),angularVelocity=Random.Range(-640,640),startSize=.009f+.066f*Pow(Random.value,3)};
   dirt.Emit(e,1);
  }
  if(!testing){
   if(firstPerson){
    lookX=Clamp(lookX+Input.GetAxisRaw("Mouse X")*sensitivity,-112,112);
    lookY=Clamp(lookY-Input.GetAxisRaw("Mouse Y")*sensitivity,-60,53);
    if(Input.GetKeyDown(KeyCode.C))lookX=lookY=0;
    return;
   }
   orbit+=Input.GetAxisRaw("Mouse X")*sensitivity;
   elevation=Clamp(elevation-Input.GetAxisRaw("Mouse Y")*sensitivity,-23,81);
   range=Clamp(range-Input.mouseScrollDelta.y*.28f,.49f,8);
   if(Input.GetKeyDown(KeyCode.C)){orbit=0;elevation=16;range=3.9f;}
  }
 }
 float elevation=16,range=3.9f;
 void Chase(){
  if(firstPerson){HelmetView();return;}
  if(seatedView)LeaveSeat();
  float close=1-InverseLerp(.68f,2.4f,range);
  var p=pit.root.position+Vector3.up*Lerp(.89f,1.473f,close);
  var dir=Quaternion.Euler(elevation,camYaw+orbit,0)*Vector3.forward;
  var pos=p-dir*range;
  pos.y=Max(pos.y,earth.Height(new Vector2(pos.x,pos.z))+.22f);
  eye.transform.position=pos;eye.transform.LookAt(p);
 }
}

public partial class Walk {
 System.Collections.IEnumerator PostureTest(){
  Begin(91,true);Mount(true);testing=true;benchGas=0;hour=11;orbit=80;range=2.6f;
  yield return new WaitForSeconds(.45f);Capture("sit");
  standingMode=true;testWeight=.54f;benchGas=1;testTurn=.36f;
  yield return new WaitForSeconds(.85f);Capture("rideStanding");
  Debug.Log($"TEST stand {standing} speed {velocity} head {pit.parts[9].position}");
  testTurn=0;standingMode=false;testWeight=0;benchGas=-1;
  yield return new WaitForSeconds(2.5f);Capture("back");
  Debug.Log($"TEST reverse {Vector2.Dot(momentum,Axis(heading))} head {pit.parts[9].position}");
  Debug.Log("DONE");Application.Quit();
 }
}
