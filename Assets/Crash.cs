using UnityEngine;
using System.Collections.Generic;
using static UnityEngine.Mathf;

public partial class Walk {
 GameObject crash;
 Rigidbody[] bones,wreckWheels,trafficBodies;
 Rigidbody wreck;
 float fallen,launchY,lift;
 bool walkingBack,hit;
 Vector3 carriedSpeed;
 Vector3 parked,approach,previousAngular,followPoint,followVelocity;
 readonly Dictionary<Vector2Int,Mesh> crashTiles=new();
 Transform CrashNode(string label,Vector3 position,Quaternion rotation){
  var obj=new GameObject(label).transform;
  obj.SetParent(crash.transform,false);obj.SetPositionAndRotation(position,rotation);return obj;
 }
 void ClearCrash(){
  if(!crash)return;
  crash.SetActive(false);Destroy(crash);
  foreach(var mesh in crashTiles.Values)Destroy(mesh);
  crashTiles.Clear();crash=null;walkingBack=false;wreck=null;trafficBodies=null;
  foreach(var part in pit.parts)part.gameObject.SetActive(true);
  pit.RagdollSkin(null);
  pit.SuitVisible(true);
 }
 // Extend collision terrain around both moving bodies, even after getting up.
 void GroundNear(Vector3 pos){
  int x=FloorToInt(pos.x/16),z0=FloorToInt(pos.z/16);
  for(int j=z0-1;j<=z0+1;j++)for(int i=x-1;i<=x+1;i++){
   var key=new Vector2Int(i,j);
   if(crashTiles.ContainsKey(key))continue;
   var mesh=new Mesh();crashTiles.Add(key,mesh);
   var verts=new Vector3[33*33];var ids=new int[32*32*6];int k=0;
   for(int v=0;v<=32;v++)for(int u=0;u<=32;u++){
    int a=v*33+u;var p=new Vector2(i*16+u*.5f,j*16+v*.5f);
    verts[a]=new Vector3(p.x,earth.Height(p),p.y);
    if(u*v==0)continue;
    ids[k++]=a-34;ids[k++]=a-1;ids[k++]=a;ids[k++]=a;ids[k++]=a-33;ids[k++]=a-34;
   }
   mesh.vertices=verts;mesh.triangles=ids;
   var tile=CrashNode("Грунт",Vector3.zero,Quaternion.identity);
   tile.gameObject.AddComponent<MeshCollider>().sharedMesh=mesh;
   if(obstacles.TryGetValue(FloorToInt(j*.5f),out var trees))foreach(var t in trees){
    if(FloorToInt(t.x/16)!=i||FloorToInt(t.z/16)!=j)continue;
    var c=tile.gameObject.AddComponent<CapsuleCollider>();
    c.center=new Vector3(t.x,earth.Height(new Vector2(t.x,t.z))+2.6f,t.z);
    c.height=6;c.radius=Max(.085f,t.y);
   }
  }
 }
 static Rigidbody Dynamic(Transform part,float mass,Vector3 velocity){
  var rb=part.gameObject.AddComponent<Rigidbody>();
  rb.mass=mass;rb.solverIterations=20;rb.solverVelocityIterations=7;
  rb.interpolation=RigidbodyInterpolation.Interpolate;rb.maxDepenetrationVelocity=2.2f;
  rb.collisionDetectionMode=CollisionDetectionMode.ContinuousDynamic;
  rb.angularDamping=.48f;rb.linearVelocity=velocity;return rb;
 }
 static BoxCollider Block(Transform part,Vector3 center,Vector3 size){
  var c=part.gameObject.AddComponent<BoxCollider>();c.center=center;c.size=size;return c;
 }
 void LooseBike(Vector3 velocity,float side){
  var r=pit.root;
  var frame=CrashNode("Свободная рама",r.position,r.rotation);
  Block(frame,new Vector3(0,.51f,0),new Vector3(.255f,.39f,.66f));
  Block(frame,new Vector3(0,.735f,-.21f),new Vector3(.18f,.12f,.77f));
  Block(frame,new Vector3(0,.946f,.256f),new Vector3(.68f,.052f,.062f));
  Block(frame,new Vector3(0,.39f,0),new Vector3(.43f,.065f,.13f));
  wreck=Dynamic(frame,65,velocity);wreck.centerOfMass=new Vector3(0,.52f,-.035f);
  wreck.angularVelocity=previousAngular+r.forward*(side*1.65f);
  wreckWheels=new Rigidbody[2];
  for(int i=0;i<2;i++){
   var source=i==0?pit.front:pit.rear;
   var tire=CrashNode("Колесо",source.position,source.rotation);
   // Narrow rounded tyre, so a dropped bike rests on its side rather than on two balls.
   for(int j=0;j<10;j++){
    float angle=j*PI/5;
    var c=tire.gameObject.AddComponent<SphereCollider>();
    c.center=new Vector3(0,Cos(angle),Sin(angle))*.207f;c.radius=.084f;
   }
   var wheel=wreckWheels[i]=Dynamic(tire,i==0?9:12,wreck.GetPointVelocity(tire.position));
   wheel.maxAngularVelocity=100;wheel.angularDamping=.14f;
   float tread=scm.Ready?scm.state[14+i]:i==0?velocity.magnitude:spin;
   wheel.angularVelocity=tire.right*Clamp(tread/.29f,-95,95)+wreck.angularVelocity;
   var joint=tire.gameObject.AddComponent<HingeJoint>();
   joint.connectedBody=wreck;joint.axis=Vector3.right;joint.anchor=Vector3.zero;joint.enableCollision=false;
  }
 }
 void Fall(){
  if(crash||!riding)return;
  LoseBattery();LeaveSeat();riding=false;auto=false;engineSound.StopRide();fallen=0;
  crash=new GameObject("Падение");
  parked=pit.root.position;GroundNear(parked);
  Vector3 velocity=new Vector3(momentum.x,scm.Ready?scm.state[5]:launchY,momentum.y);
  float side=Abs(slide)>.35f?Sign(slide):pit.root.up.x>=0?1:-1;
  LooseBike(velocity,side);
  if(cars!=null&&z<971){
   trafficBodies=new Rigidbody[cars.Length];
   for(int i=0;i<cars.Length;i++){
    var car=cars[i].root;
    var node=CrashNode("Кузов",car.position,car.rotation);
    Block(node,new Vector3(0,.71f,0),new Vector3(1.86f,1.19f,4.35f));
    trafficBodies[i]=node.gameObject.AddComponent<Rigidbody>();trafficBodies[i].isKinematic=true;
    node.gameObject.SetActive(car.gameObject.activeSelf);
   }
  }
  // The rider does not instantly match a sudden change in chassis speed.
  Vector3 carried=hit?approach:velocity;
  carried+=Vector3.ClampMagnitude(carriedSpeed-carried,2.4f)*.7f;
  var inherited=Vector3.ClampMagnitude(carried,35);
  var separation=pit.root.right*side*(.8f+Min(1.5f,Abs(slide)*.35f));
  pit.SuitVisible(true);
  bones=new Rigidbody[10];
  for(int i=0;i<10;i++){
   var source=pit.parts[i];var piece=Instantiate(source,crash.transform,true);
   source.gameObject.SetActive(false);
   BodyShape(piece,i);
   float mass=i==8?31:i==9?5:i%4==0?8:i%4==1?4.6f:i%4==2?2.8f:1.9f;
   var rb=bones[i]=Dynamic(piece,mass,inherited);
   var lever=rb.worldCenterOfMass-(parked+pit.root.up*.81f);
   rb.linearVelocity+=Vector3.ClampMagnitude(Vector3.Cross(previousAngular,lever),4)+separation;
   rb.angularVelocity=previousAngular+pit.root.forward*side*.78f;
  }
  for(int i=0;i<10;i++)if(i!=8)LinkBone(i);
  reflexTime=0;gripping[0]=gripping[1]=true;
  pit.RagdollSkin(bones);
  followPoint=bones[8].worldCenterOfMass;followVelocity=Vector3.zero;
 }
 static Vector3 Anchor(int i){
  float s=i<4?-1:1;
  if(i==9)return new Vector3(0,1.379f,-.103f);
  return (i%4) switch{
   0=>new Vector3(.14f*s,.825f,-.155f),1=>new Vector3(.206f*s,.603f,.11f),
   2=>new Vector3(.166f*s,1.292f,-.068f),_=>new Vector3(.326f*s,1.074f,-.024f)};
 }
 static void BodyShape(Transform p,int i){
  if(i==9){var head=p.gameObject.AddComponent<SphereCollider>();head.center=new Vector3(0,1.507f,-.097f);head.radius=.113f;return;}
  if(i==8){Block(p,new Vector3(0,1.104f,-.11f),new Vector3(.305f,.47f,.231f));return;}
  float s=i<4?-1:1;
  var a=Anchor(i);var b=i%2==0?Anchor(i+1):i%4==1?new Vector3(.171f*s,.26f,-.047f):new Vector3(.312f*s,.968f,.262f);
  var axis=new GameObject("Капсула").transform;axis.SetParent(p,false);
  axis.localPosition=(a+b)*.5f;axis.localRotation=Quaternion.FromToRotation(Vector3.up,b-a);
  var c=axis.gameObject.AddComponent<CapsuleCollider>();c.radius=i%4<2?.069f:.048f;c.height=(b-a).magnitude+.8f*c.radius;
 }
 void LinkBone(int i){
  bool neck=i==9,hinge=!neck&&i%2==1,knee=hinge&&i%4==1;
  var joint=bones[i].gameObject.AddComponent<ConfigurableJoint>();
  joint.connectedBody=bones[hinge?i-1:8];joint.anchor=Anchor(i);
  var parent=joint.connectedBody;
  var child=bones[i];
  var axis=parent.rotation*Vector3.right;
  var dir=Segment(child,i);
  float angle=0,lo=-25,hi=30;
  if(hinge){
   var upper=Segment(parent,i-1);
   axis=Vector3.Cross(upper,dir);
   var preferred=bones[8].rotation*(knee?Vector3.right:Vector3.left);
   if(axis.sqrMagnitude<.015f)axis=preferred;
   if(Vector3.Dot(axis,preferred)<0)axis=-axis;
   angle=Vector3.SignedAngle(upper,dir,axis);
   lo=3;hi=knee?119:136;
  }else if(!neck){
   angle=Vector3.SignedAngle(Vector3.down,Vector3.ProjectOnPlane(Quaternion.Inverse(parent.rotation)*dir,Vector3.right),Vector3.right);
   lo=i%4==0?-92:-148;hi=i%4==0?19:45;
  }else angle=Vector3.SignedAngle(parent.rotation*Vector3.up,child.rotation*Vector3.up,axis);
  joint.axis=Quaternion.Inverse(child.rotation)*axis.normalized;
  joint.secondaryAxis=Vector3.ProjectOnPlane(Abs(joint.axis.y)>.9f?Vector3.forward:Vector3.up,joint.axis).normalized;
  joint.xMotion=joint.yMotion=joint.zMotion=ConfigurableJointMotion.Locked;
  joint.angularXMotion=joint.angularYMotion=joint.angularZMotion=ConfigurableJointMotion.Limited;
  joint.lowAngularXLimit=new SoftJointLimit{limit=Clamp(lo-angle,-175,0),contactDistance=3};
  joint.highAngularXLimit=new SoftJointLimit{limit=Clamp(hi-angle,0,175),contactDistance=3};
  joint.angularYLimit=new SoftJointLimit{limit=neck?34:hinge?5:i%4==0?15:55};
  joint.angularZLimit=new SoftJointLimit{limit=neck?17:hinge?4:i%4==0?19:66};
  joint.projectionMode=JointProjectionMode.PositionAndRotation;joint.projectionDistance=.022f;
  joint.projectionAngle=8;
  joint.rotationDriveMode=RotationDriveMode.Slerp;
  joint.slerpDrive=new JointDrive{positionSpring=neck?18:2,positionDamper=neck?2.8f:1.55f,maximumForce=16};
 }
 static Vector3 EndPoint(int i)=>i%2==0?Anchor(i+1):i%4==1?new Vector3(i<4?-.171f:.171f,.26f,-.047f):new Vector3(i<4?-.312f:.312f,.968f,.262f);
 static Vector3 Segment(Rigidbody rb,int i)=>rb.rotation*(EndPoint(i)-Anchor(i)).normalized;
 readonly bool[] gripping=new bool[2];
 float reflexTime;
 void Reflex(){
  reflexTime+=Time.fixedDeltaTime;
  if(reflexTime>1.45f)return;
  var trunk=bones[8];var c=trunk.worldCenterOfMass;
  var up=trunk.rotation*Vector3.up;
  var right=trunk.rotation*Vector3.right;
  var v=trunk.linearVelocity;
  float clearance=c.y-earth.Height(new Vector2(c.x,c.z));
  float brace=Clamp01((.93f-clearance-.14f*Min(0,v.y))/.55f);
  float energy=1-SmoothStep(0,1,(reflexTime-.53f)/.92f);
  var drift=Vector3.ClampMagnitude(Vector3.ProjectOnPlane(v,Vector3.up)*.08f,.48f);
  for(int j=0;j<2;j++){
   int i=j*4;float side=j==0?-1:1;
   var hand=bones[i+3];
   var palm=hand.position+hand.rotation*EndPoint(i+3);
   var bar=wreck.position+wreck.rotation*EndPoint(i+3);
   var delta=bar-palm;
   var slip=wreck.GetPointVelocity(bar)-hand.GetPointVelocity(palm);
   if(reflexTime>.23f||delta.magnitude>.17f||slip.magnitude>4.5f||brace>.68f)gripping[j]=false;
   if(gripping[j]){
    var pull=Vector3.ClampMagnitude(delta*1450+slip*46,145);
    hand.AddForceAtPosition(pull,palm);wreck.AddForceAtPosition(-pull,bar);
   }else{
    var reach=c+up*.17f+right*(side*.59f)+drift*.36f-Vector3.Cross(trunk.angularVelocity,right*side)*.052f;
    var guard=bones[9].worldCenterOfMass+right*(side*.2f)+drift*.54f-Vector3.up*.29f;
    var target=Vector3.Lerp(reach,guard,brace);
    var force=Vector3.ClampMagnitude((target-palm)*226+(v-hand.GetPointVelocity(palm))*19,85)*energy;
    hand.AddForceAtPosition(force,palm);trunk.AddForceAtPosition(-force,palm);
   }
   // Internal torques exchange angular momentum with the legs, even in free fall.
   var thigh=bones[i];
   var desired=(-up+trunk.rotation*Vector3.forward*(.23f+.62f*brace)+right*side*.17f).normalized;
   var torque=Vector3.ClampMagnitude(Vector3.Cross(Segment(thigh,i),desired)*40+Vector3.Cross(up,Vector3.up)*-14+(trunk.angularVelocity-thigh.angularVelocity)*3,24)*energy;
   thigh.AddTorque(torque);trunk.AddTorque(-torque);
  }
 }
 void FixedUpdate(){
  if(!crash)return;
  GroundNear(wreck.position);
  if(!walkingBack){GroundNear(bones[8].worldCenterOfMass);Reflex();}
  if(trafficBodies!=null)for(int i=0;i<cars.Length;i++){
   var car=cars[i].root;var proxy=trafficBodies[i];
   bool active=car.gameObject.activeSelf&&(car.position-wreck.position).sqrMagnitude<10000;
   if(!active){proxy.gameObject.SetActive(false);continue;}
   if(!proxy.gameObject.activeSelf){proxy.position=car.position;proxy.rotation=car.rotation;proxy.gameObject.SetActive(true);}
   proxy.MovePosition(car.position);proxy.MoveRotation(car.rotation);
  }
  float wet=Soft(new Vector2(wreck.position.x,wreck.position.z),storm);
  wreck.linearDamping=.055f+wet*.45f;
 }
 void TrackBike(){
  parked=wreck.transform.position;
  pit.root.SetPositionAndRotation(parked,wreck.transform.rotation);
  for(int i=0;i<2;i++){
   var t=wreckWheels[i].transform;(i==0?pit.front:pit.rear).SetPositionAndRotation(t.position,t.rotation);
  }
 }
 void CrashView(float dt){
  fallen+=dt;
  var center=bones[8].worldCenterOfMass;
  var focus=Vector3.Lerp(wreck.worldCenterOfMass,center,.64f);
  followPoint=Vector3.SmoothDamp(followPoint,focus,ref followVelocity,.115f,40,dt);
  float distance=Clamp(3.5f+(center-parked).magnitude*.65f,4,10);
  var cameraPos=followPoint-Quaternion.Euler(0,heading-38,0)*Vector3.forward*distance+Vector3.up*(distance*.56f);
  cameraPos.y=Max(cameraPos.y,earth.Height(new Vector2(cameraPos.x,cameraPos.z))+.42f);
  eye.transform.position=cameraPos;eye.transform.LookAt(followPoint);
  if(CanStand()&&(Input.GetKeyDown(KeyCode.E)||testing))Stand();
 }
 bool CanStand()=>fallen>1.15f&&bones[8].linearVelocity.magnitude<2.1f;
 void Stand(){
  var pos=bones[8].worldCenterOfMass;
  z=pos.z;offset=pos.x-Verge.Bend(z);
  yaw=Atan2(parked.x-pos.x,parked.z-pos.z)*Rad2Deg;pitch=12;
  walkingBack=true;pit.HideSkin();foreach(var rb in bones)rb.gameObject.SetActive(false);
 }
 float DistanceToBike()=>Vector2.Distance(new Vector2(Verge.Bend(z)+offset,z),new Vector2(parked.x,parked.z));
 bool CanRecover()=>DistanceToBike()<=2.6f&&wreck.linearVelocity.magnitude<1.6f;
 void Recover(){
  if(!CanRecover())return;
  var f=pit.root.forward;heading=Atan2(f.x,f.z)*Rad2Deg;
  z=parked.z;offset=parked.x-Verge.Bend(z);yaw=heading;ClearCrash();Mount(true);
 }
}
public partial class Walk {
 System.Collections.IEnumerator TumbleTest(){
  Begin(325,true);offset=1.85f;Mount(true);testing=true;benchGas=1;hour=11;
  yield return new WaitForSeconds(3);
  Debug.Log($"TEST approach {velocity}");Fall();var start=parked;
  yield return new WaitForSeconds(.47f);Capture("airfall");
  Debug.Log($"TEST slide {Vector3.Distance(start,parked)} speed {wreck.linearVelocity.magnitude} body {bones[8].linearVelocity.magnitude}");
  yield return new WaitForSeconds(.58f);Capture("landfall");
  for(float end=Time.time+7;Time.time<end&&(!walkingBack||wreck.linearVelocity.magnitude>1.5f);)yield return null;
  Debug.Log($"TEST stood {walkingBack} distance {DistanceToBike()} speed {wreck.linearVelocity.magnitude} travel {Vector3.Distance(start,parked)} tilt {pit.root.up.y}");
  if(walkingBack){z=parked.z;offset=parked.x-Verge.Bend(z);Recover();}
  Debug.Log($"TEST recovered {riding}");
  Begin(355,true);Mount(true);benchGas=1;
  yield return new WaitForSeconds(3);
  // Impose a stopped chassis while keeping the measured incoming velocity.
  var incoming=approach;
  momentum=Vector2.zero;hit=true;Fall();
  var initial=bones[8].worldCenterOfMass;
  var forward=pit.root.forward;
  var probe=wreck.gameObject.AddComponent<ImpactProbe>();probe.rider=bones;
  for(int j=0;j<20;j++)yield return new WaitForFixedUpdate();
  Debug.Log($"TEST impact incoming {incoming.magnitude} rider travel {Vector3.Dot(bones[8].worldCenterOfMass-initial,forward)} bike contacts {probe.touches}");
  Capture("overbars");Debug.Log("DONE");Application.Quit();
 }
}
