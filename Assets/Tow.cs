using UnityEngine;
using static UnityEngine.Mathf;
public partial class Walk {
 const int Links=64;
 float ropeLength=6;
 void Winch(float speed,float dt){
  if(speed<0&&tension>=2450)return;
  ropeLength=Clamp(ropeLength+speed*dt,1.15f,6);
 }
 readonly Vector3[] rope=new Vector3[Links+1],prior=new Vector3[Links+1];
 LineRenderer cord;
 int towStamp,towRole;
 float tension,overload;
 bool threaded;
 void SetTow(int role,int stamp){
  ropeLength=6;towStamp=stamp;towRole=role;threaded=false;tension=overload=0;
  if(cord)cord.enabled=false;
 }
 void TowTick(float dt){
  if(hauling)return;
  bool together=Online&&peerMode==1&&riding&&Time.realtimeSinceStartup-lastPacket<.6f;
  if(!together){
   if(towRole!=0)SetTow(0,towStamp+1);
   return;
  }
  float gap=Vector3.Distance(pit.root.position,targetPos);
  if(!checkMode&&!paused&&Input.GetKeyDown(KeyCode.Y)){
   if(towRole!=0)SetTow(0,towStamp+1);
   else if(gap<6.5f&&Abs(velocity)<2&&Abs(peerSpeed)<2)SetTow(hosting?1:2,towStamp+1);
  }
  if(towRole==0||paused||dt<=0)return;
  if(gap>10){SetTow(0,towStamp+1);return;}
  bool lead=(towRole==1)==hosting;
  if(lead&&!checkMode)Winch((Input.GetKey(KeyCode.I)?1:0)-(Input.GetKey(KeyCode.U)?1:0),dt);
  var hook=new Vector3(0,.64f,-.7f);var hitch=new Vector3(0,.55f,.52f);
  var a=lead?pit.root.TransformPoint(hook):companion.root.TransformPoint(hook);
  var b=lead?companion.root.TransformPoint(hitch):pit.root.TransformPoint(hitch);
  SolveTow(a,b,lead,dt);
 }
 void SolveTow(Vector3 a,Vector3 b,bool lead,float dt){
  if(!cord){
   cord=new GameObject("Буксировочный трос").AddComponent<LineRenderer>();
   cord.sharedMaterial=new Material(Resources.Load<Shader>("TowLine"));
   cord.positionCount=Links+1;cord.widthMultiplier=.032f;cord.numCornerVertices=2;
   cord.textureMode=LineTextureMode.Tile;
  }
  cord.enabled=true;
  if(!threaded){
   for(int i=0;i<=Links;i++)prior[i]=rope[i]=Vector3.Lerp(a,b,(float)i/Links);
   threaded=true;
  }
  int steps=Clamp(CeilToInt(dt*75),1,6);
  float h=dt/steps;
  for(int step=0;step<steps;step++){
   for(int i=1;i<Links;i++){
    var p=rope[i];
    rope[i]+=Vector3.ClampMagnitude((p-prior[i])*Exp(-3*h),.24f)+Physics.gravity*(h*h);
    prior[i]=p;
   }
   rope[0]=a;rope[Links]=b;
   for(int pass=0;pass<12;pass++){
    for(int k=0;k<Links;k++){
     int i=pass%2==0?k:Links-1-k;
     var diff=rope[i+1]-rope[i];float len=diff.magnitude;
     if(len<=ropeLength/Links)continue;
     var correction=diff*(1-ropeLength/Links/len)*(i==0||i==Links-1?1:.5f);
     if(i>0)rope[i]+=correction;
     if(i<Links-1)rope[i+1]-=correction;
    }
    if(pass%3==2)ConstrainCable();
   }
  }
  cord.SetPositions(rope);
  float length=0;
  for(int i=0;i<Links;i++)length+=Vector3.Distance(rope[i],rope[i+1]);
  var da=Flat((rope[2]-a).normalized);var db=Flat((rope[Links-2]-b).normalized);
  var pull=lead?da:db;
  float rate=-Vector2.Dot(momentum,pull)-Vector2.Dot(hauling?Vector2.up*vanSpeed:peerVel,lead?db:da);
  float stretch=length-ropeLength;
  float force=stretch>.01f?Clamp(stretch*3200+rate*360,0,3200):0;
  tension=Lerp(tension,force,1-Exp(-dt*18));
  overload=stretch>1.45f?overload+dt:0;
  if(overload>.23f){hauling=false;SetTow(0,towStamp+1);return;}
  if(tension>1){
   var delta=pull*(tension*dt/154);
   scm?.Contact(Vector2.zero,delta);momentum+=delta;
   if(stuck&&tension>650){
    freed+=dt*tension/1000;
    if(freed>1.25f){stuck=manual=false;grace=5;dig=0;}
   }
  }
 }
 void ConstrainCable(){
  for(int i=1;i<Links;i++){
   var p=rope[i];
   p.y=Max(p.y,Verge.Alt(p.x-Verge.Bend(p.z),p.z)+.025f);
   for(int j=FloorToInt((p.z-2)/32);j<=FloorToInt((p.z+2)/32);j++){
    if(!obstacles.TryGetValue(j,out var list))continue;
    foreach(var tree in list){
     float r=tree.y+.047f;
     if(Abs(tree.z-p.z)>r||Abs(tree.x-p.x)>r)continue;
     var v=Flat(p-tree);
     if(v.sqrMagnitude>=r*r)continue;
     v=v.sqrMagnitude<.000001f?Vector2.right:v.normalized;
     p.x=tree.x+v.x*r;p.z=tree.z+v.y*r;
    }
   }
   rope[i]=p;
  }
 }
}
