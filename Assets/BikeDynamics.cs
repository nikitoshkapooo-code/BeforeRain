using UnityEngine;
using static UnityEngine.Mathf;
public partial class Walk {
 float debt,frontSpin,rearSpin,minFront,maxFront,minRear,maxRear,maxSlide;
 void PhysicalRide(float dt,Vector2 p,float gas,float turn,bool brake,ref float mud){
  const float h=1f/180;
  debt+=dt;
  var a=scm.state;
  if(debt<h)return;
  while(debt>=h){
   debt-=h;
   mud=Soft(p-Axis(heading)*.59f,storm);
   if(!scm.Run(earth,p,heading*Deg2Rad,gas,turn,mud,brake,pullUp,frontHeld,riderFlags,h))return;
   p=new Vector2(a[0],a[1]);momentum=new Vector2(a[3],a[4]);
   CarContact(ref p);VanContact(ref p);
   float stop=RailLimit(z,p.y,p.x)-p.y;
   if(stop!=0){
    if(Abs(momentum.y)>6||Abs(p.y-256)<2)hit=true;
    scm.Bump(Vector2.up*Sign(stop),Abs(stop));p.y+=stop;
   }
   heading=a[6]*Rad2Deg;
   int section=FloorToInt(p.y/32);
   for(int j=section-1;j<=section+1;j++)if(obstacles.TryGetValue(j,out var list))
    foreach(var tree in list){
     Vector2 delta=p-new Vector2(tree.x,tree.z);
     float radius=.43f+tree.y;
     if(delta.sqrMagnitude>=radius*radius)continue;
     var normal=delta.normalized;float penetration=radius-delta.magnitude;
     if(Vector2.Dot(momentum,normal)<-6.5f)hit=true;
     scm.Bump(normal,penetration);p+=normal*penetration;
    }
   frontSpin=Repeat(frontSpin+a[14]*h*Rad2Deg/.29f,360);
   rearSpin=Repeat(rearSpin+a[15]*h*Rad2Deg/.29f,360);
   if(Abs(a[7])>1.1f||Abs(a[8])>1.12f||a[5]<-9&&a[16]+a[17]>4600)hit=true;
   minFront=Min(minFront,a[12]);maxFront=Max(maxFront,a[12]);
   minRear=Min(minRear,a[13]);maxRear=Max(maxRear,a[13]);maxSlide=Max(maxSlide,Abs(a[18]));
  }
  z=p.y;offset=p.x-Verge.Bend(z);
  rearPoint=new Vector2(a[23],a[24]);
  velocity=momentum.magnitude;spin=a[15];slide=a[18];
  slip=Abs(spin-Vector2.Dot(momentum,Axis(heading)));
  lift=Max(0,a[11]-.29f-earth.Height(rearPoint));
  var root=pit.root;
  root.rotation=Quaternion.Euler(-a[7]*Rad2Deg,heading,-a[8]*Rad2Deg);
  root.position=new Vector3(p.x,a[2],p.y)-root.up*.72f;
  pit.body.localPosition=Vector3.zero;pit.body.localRotation=Quaternion.identity;
  pit.fork.localRotation=Quaternion.AngleAxis(a[9]*Rad2Deg,new Vector3(0,1,-.5f));
  pit.front.position=new Vector3(a[21],a[10],a[22]);
  pit.rear.position=new Vector3(a[23],a[11],a[24]);
  pit.front.localRotation=Quaternion.Euler(frontSpin,0,0);
  pit.rear.localRotation=Quaternion.Euler(rearSpin,0,0);
 }
}
