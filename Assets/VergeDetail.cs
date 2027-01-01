using UnityEngine;
using static UnityEngine.Mathf;

public partial class Verge {
 // Keep cosmetic variation independent of layout and multiplayer collisions.
 void Detail(int index,float forest){
  int begin=index*32;
  if(begin>=forest-32 && begin<7200){
   foreach(var trunk in trunks){
    float x=trunk.x-Bend(trunk.z);
    if(Abs(x)>13 || trunk.y>.31f || trunk.y<.09f)continue;
    var foot=Point(x,trunk.z);
    for(int k=0;k<4;k++){
     float a=trunk.z+k*2.4f;
     Vector3 dir=new Vector3(Cos(a),0,Sin(a))*trunk.y*R(3,6);
     var tip=foot+dir;tip.y=Alt(tip.x-Bend(tip.z),tip.z)-.04f;
     var knuckle=Vector3.Lerp(foot,tip,.41f)+Vector3.up*.067f;
     Limb(foot+Vector3.up*.16f,knuckle,trunk.y*.59f,.059f);
     Limb(knuckle,tip,.059f,.012f);
    }
   }
   for(int k=0;k<24;k++){
    float z=begin+R(1,30), x=(k%2==1?-1:1)*R(3.2f,14);
    if(Trail(x,z)<4||RouteSurface.Clear(x,z)||RoadTile.Block(x+Bend(z),z))continue;
    var p=Point(x,z);
    if(k%7==0){
     var b=Point(x+Sign(x)*1.25f,z+1.6f);
     Limb(p+Vector3.up*.105f,b+Vector3.up*.06f,.135f,.073f);
     Limb(Vector3.Lerp(p,b,.42f),p+Vector3.up*.39f+Vector3.forward*.85f,.045f,.017f);
    }
    for(int j=0;j<4;j++)Plant(3,x+R(-.6f,.6f),z+R(-.6f,.6f),R(.19f,.65f),1.7f,2);
   }
  }
  if(index<0||index>4)return;
  for(int j=0;j<14;j++){
   int side=j%2==0?-1:1;float z=9+20*(j/2)+4*side;
   if(FloorToInt(z/32)!=index||j%3==2)continue;
   float x=side*(15.9f+Sin(j*4)*1.25f);
   var yaw=Quaternion.Euler(0,Atan((Bend(z+5)-Bend(z-5))/10)*Rad2Deg-90*side+Sin(j)*6,0);
   var p=Point(x,z)+yaw*new Vector3(5.25f,0,3.55f);
   p.y=Alt(p.x-Bend(p.z),p.z);
   Vector3 axis=yaw*Vector3.forward;
   for(int row=0;row<5;row++)for(int k=0;k<9-row;k++){
    var a=p+yaw*new Vector3((k+row*.5f-4)*.166f,.079f+.142f*row,R(-.1f,.02f));
    var end=a+axis*R(.68f,.78f);
    Limb(a,end,.083f,.081f);
    int start=pos.Count;
    var grain=new Color(.64f,.45f,.27f)*R(.7f,1.08f);
    V(end,0,0,grain);
    for(int b=0;b<=9;b++){
     float f=2*PI*b/9;
     V(end+yaw*new Vector3(.081f*Cos(f),.081f*Sin(f),0),0,0,grain*.78f);
     if(b>0){tri[8].Add(start);tri[8].Add(start+b);tri[8].Add(start+b+1);}
    }
   }
   for(int k=-1;k<=1;k++){var c=p+yaw*new Vector3(k*.53f,0,.33f);trunks.Add(new Vector3(c.x,.31f,c.z));}
  }
 }
}
