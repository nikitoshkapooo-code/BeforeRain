using System.Collections.Generic;
using UnityEngine;
using static UnityEngine.Mathf;

// Each 32 m section is generated from its fixed kilometre position.
public partial class Verge {
 public static float Bend(float z)=>9*Sin(z*.019f)+4*Sin(z*.043f)+1.55f*Sin(z*.089f);
 public static float Alt(float x,float z){
  return TrailLayout.Shape(x,z,RouteSurface.Shape(x,z,RoadTile.Height(x+Bend(z),z,Base(x,z))));
 }
 public static float Base(float x,float z){
  float t=Abs(x);
  return .84f*Sin(z*.036f)+2.4f*Sin(z*.011f)+.21f*Sin(z*.073f)
    +Clamp01((t-1.6f)*.1f)*(.77f*Sin(x*.5f+z*.13f)+.055f*Min(t,30)+1.6f*Sin(z*.033f+x*.14f))
    +Clamp01((t-14)*.04f)*(2.6f*Sin(.065f*t+.04f*z)+1.85f*Sin(z*.088f)+1.3f*Cos(t*.12f-z*.056f))
    +Max(0,1-Abs(t-39-8*Sin(z*.059f))*.22f)*Max(0,1-Abs(Repeat(z+15,55)-30)*.24f)*1.32f
    -.059f*Exp(-Pow((t-.8f)*3.1f,2));
 }
 public static float Trail(float x,float z){
  float t=Abs(x);
  return Min(Abs(t-39-8*Sin(z*.059f)),Min(Abs(Sqrt(Pow(t-84,2)+Pow((Repeat(z+80,160)-80)*.8f,2))-45),Abs(Repeat(z+6*Sin(t*.077f)+80,160)-80)+Max(0,t-135)));
 }
 public static Vector3 Point(float x,float z)=>new Vector3(Bend(z)+x,Alt(x,z),z);
 readonly List<Vector3> pos=new();
 readonly List<Color32> colors=new();
 readonly List<(int start,Vector3 root,float height)> flowers=new();
 readonly List<Vector2> uv=new();
 readonly List<int>[] tri=new List<int>[10];
 readonly System.Random rng;
 float R(float a,float b)=>a+(float)rng.NextDouble()*(b-a);
 void V(Vector3 v,float u,float t,Color c){pos.Add(v);colors.Add(c);uv.Add(new Vector2(u,t));}
 void Face(int m,int a,int b,int c,int d){var l=tri[m];l.Add(a);l.Add(b);l.Add(c);l.Add(c);l.Add(d);l.Add(a);}
 void Panel(int m,Vector3 p,Vector3 w,Vector3 h,Color c){
  var i=pos.Count;V(p-w,0,0,c);V(p+w,1,0,c);V(p+w+h,1,1,c);V(p-w+h,0,1,c);Face(m,i,i+1,i+2,i+3);
 }
 void Plant(int m,float x,float z,float h,float aspect,int count){
  var p=Point(x,z)-Vector3.up*(h*.042f);
  float a=R(0,PI),light=R(.69f,1f);
  Color c=new Color(light*R(.8f,1),light,light*R(.8f,1));
  if(RouteSurface.Clear(x,z)||RoadTile.Block(p.x,z))return;
  if(m==4)flowers.Add((pos.Count,p,h));
  for(int j=0;j<count;j++,a+=PI/count)
    Panel(m,p,new Vector3(Cos(a),0,Sin(a))*h*aspect*.5f,Vector3.up*h,c);
 }
 void Rod(Vector3 start,Vector3 end,float rad,Color c,int sides=6){
  var axis=(end-start).normalized;var a=Vector3.Cross(axis,Abs(axis.x)>.95f?Vector3.forward:Vector3.right).normalized*rad;
  var b=Vector3.Cross(axis,a);int i=pos.Count;
  for(int j=0;j<=sides;j++){
   float t=j*2*PI/sides;var r=Cos(t)*a+Sin(t)*b;
   var col=c*(.74f+.22f*Cos(t));V(start+r,0,0,col);V(end+r,0,1,col);
   if(j>0)Face(8,i-2,i-1,i+1,i);i+=2;
  }
 }
 void Limb(Vector3 a,Vector3 b,float r,float endR){
  var axis=(b-a).normalized;
  var u=Vector3.Cross(axis,Vector3.forward).normalized;var v=Vector3.Cross(u,axis);
  int n=pos.Count;
  for(int j=0;j<=9;j++){
   float f=j/9f;var radial=u*Cos(2*PI*f)+v*Sin(2*PI*f);
   Color c=Color.white*(.65f+.35f*Vector3.Dot(radial,new Vector3(-.8f,.3f,.45f)));
   V(a+radial*r,f,0,c*.74f);V(b+radial*endR,f,Vector3.Distance(a,b)/1.8f,c);
   if(j>0)Face(9,n-2,n-1,n+1,n);n+=2;
  }
 }
 Vector3 Pole(float z)=>Point(2.94f,z)+Vector3.up*6.8f;
 public readonly List<Vector3> trunks=new();
 public readonly Mesh mesh;
 public Verge(int tx,int tz,Material grass){
  rng=new System.Random(unchecked(tx*73677+tz*789977));
  tri[1]=new List<int>();
  for(int i=0;i<960;i++){
   float z=tz*10+R(0,10),u=tx*10+R(0,10),x=u-Bend(z);
   if(Abs(x)<2.1f||Trail(x,z)<2.55f)continue;
   float h=R(.13f,.53f)*(.66f+.56f*PerlinNoise(u*.26f,z*.26f));
   Plant(1,x,z,h,1.35f,2);
  }
  mesh=new Mesh();mesh.SetVertices(pos);mesh.SetColors(colors);mesh.SetUVs(0,uv);mesh.SetTriangles(tri[1],0);mesh.UploadMeshData(true);
 }
 public Verge(int index,float forest,bool close=false){
  rng=new System.Random(unchecked(index*39433+67));
  for(int i=0;i<tri.Length;i++)tri[i]=new List<int>();
  float begin=index*32;
  if(close){
  // Bent ribbons instead of a repeating tuft in the middle of the road.
  for(int j=0;j<3100;j++){
   float z=begin+R(0,32),x=(j%2==0?1:-1)*(j%5<3?R(.01f,.55f):R(1.02f,2.4f));
   float patch=PerlinNoise(x*1.7f+22,z*.58f+13);
   if(RouteSurface.Clear(x,z)||patch<.23f||RoadTile.Block(x+Bend(z),z))continue;
   var foot=Point(x,z)-Vector3.up*.016f;
   float h=R(.13f,.28f)*(.29f+patch*1.3f)*(Abs(x)<1?.83f:Clamp01((Abs(x)-1)*2.5f)*2.3f+.28f);
   float green=R(.23f,.47f);
   var color=new Color(R(.61f,1.05f)*green,green,.48f*green);
   for(int blade=0;blade<4;blade++){
    float angle=R(0,6.28f);
    var normal=new Vector3(Cos(angle),0,Sin(angle));
    var dx=Vector3.Cross(normal,Vector3.up)*R(.009f,.021f);
    var p=foot+normal*R(0,.046f);
    var up=Vector3.up*(h*R(.4f,1.18f));
    var lean=(normal*R(.13f,.78f)+Vector3.right*.17f)*h;
    int n=pos.Count;
    var mid=p+up*.64f+lean*.22f;
    V(p-dx,0,0,color*.38f);V(p+dx,1,0,color*.38f);
    V(mid+dx*.6f,1,.5f,color*.85f);V(mid-dx*.6f,0,.5f,color*.85f);
    V(p+up+lean,.5f,1,color);
    Face(8,n,n+1,n+2,n+3);tri[8].Add(n+3);tri[8].Add(n+2);tri[8].Add(n+4);
   }
  }
   mesh=new Mesh{name="Blades "+index,indexFormat=UnityEngine.Rendering.IndexFormat.UInt32};
   mesh.SetVertices(pos);mesh.SetColors(colors);mesh.SetUVs(0,uv);mesh.SetTriangles(tri[8],0);
   mesh.UploadMeshData(true);
   return;
  }
  for(int side=-1;side<=1;side+=2){
   for(int j=0;j<1750;j++){
    float z=begin+R(0,32),x=1.05f+Pow(R(0,1),1.85f)*14;
    float f=Clamp01((z-forest+16)/32);
    if(R(0,1)<f*.65f)continue;
    int m=rng.Next(2)+1;
    float h=R(.37f,1.07f)*Clamp(.22f+(x-1.12f)*1.3f,.23f,1.1f);

    Plant(m,x*side,z,h,m==1?1.39f:1.56f,2);
   }
   for(int j=0;j<190;j++){
    float z=begin+R(0,32),x=R(1.48f,9)*side;
    if(z<forest&&Sin(z*.47f+x*.8f)+Sin(x*3+z*.23f)>.04f)
      Plant(4,x,z,R(.7f,1.38f),.61f,2);
    if(z>forest-24)Plant(3,x,z,R(.32f,.83f),1.95f,2);
   }
   for(int j=0;j<150;j++){
    float z=begin+R(0,32),x=R(2.9f,58);
    bool woods=z>forest-R(0,55);
    if(Trail(x,z)<3.2f)continue;
    if(woods&&x<14&&Sin(z*.024f+side)*.55f+Sin(z*.007f)*.45f>.45f)continue;
    if(!woods&&x<34&&Sin(z*.087f+x*.15f+side)<.66f)continue;
    if(!woods&&x<11&&z<32)continue;
    if(!woods&&R(0,1)<.47f)continue;
    int m=rng.Next(5,8);
    float h=R(6,14)*(woods?1.38f:.8f);
    if(j%4==0)h*=.36f;
    if(x<6&&z<forest-25)h*=.54f;
    if((z<145&&x<23)||RouteSurface.Clear(x*side,z)||RoadTile.Block(Bend(z)+x*side,z))continue;
    if(h>4)trunks.Add(new Vector3(Bend(z)+x*side,h*.012f,z));
    Plant(m,x*side,z,h,m==5?.84f:m==6?.6f:.48f,3);
    if(woods&&x<23&&h>8){
      Vector3 p=Point(x*side,z);
      var middle=p+Vector3.up*h*.29f;
      Limb(p-Vector3.up*.29f,middle,h*.014f,h*.009f);
      Limb(middle,p+Vector3.up*h*.73f,h*.009f,.04f);
      for(int k=0;k<8;k++){
       float angle=k*2.4f+z;
       var root=p+Vector3.up*h*(.22f+.042f*k);
       var tip=root+new Vector3(Cos(angle),.54f,Sin(angle))*h*.116f;
       Limb(root,tip,h*.003f,.009f);
      }
    }
   }
  }
  for(int side=-1;side<=1;side+=2)for(int j=0;j<810;j++){
   float z=begin+R(0,32),x=R(14,230);
   if(RouteSurface.Forecourt(x*side,z)||(z<145&&x<23)||Trail(x,z)<2.65f||TrailLayout.Clear(x*side,z))continue;
   if(j<140&&x>58&&(Sin(x*.089f+z*.052f)>.18f||x>146)){
    float h=R(5,15);
    Plant(rng.Next(5,8),side*x,z,h,.6f,2);
    if(!RoadTile.Block(Bend(z)+x*side,z))trunks.Add(new Vector3(Bend(z)+x*side,h*.013f,z));
   }else Plant(j%6==0?4:1,x*side,z,R(.32f,.92f),1.5f,2);
  }
  for(int j=0;j<620;j++){
   float z=begin+R(0,32),x=R(-.5f,.5f);
   float mass=PerlinNoise(x*1.6f+9,z*.38f);
   if(mass>.32f)Plant(1,x,z,R(.115f,.29f)*(.5f+mass),1.25f,2);
  }
  if(begin>=3600&&begin<7200){
   // Loose chips sit on the shoulder and between the compacted wheel paths.
   for(int j=0;j<620;j++){
    float z=begin+R(0,32),x=R(-3.78f,3.78f);
    if(Abs(Abs(x)-.85f)<.29f&&R(0,1)<.86f)continue;
    var p=Point(x,z)-Vector3.up*.006f;
    float radius=R(.019f,.068f)*(Abs(x)>2.6f?1.26f:1);
    float h=radius*R(.31f,.8f);
    float a=R(0,6.28f),tone=R(.22f,.52f);
    var c=new Color(tone,tone*.94f,tone*.94f);
    int top=pos.Count;
    V(p+new Vector3(radius*.17f,h,radius*.14f),.5f,.5f,c*1.14f);
    for(int k=0;k<5;k++){
     float ang=a+k*1.256637f;
     V(p+new Vector3(Cos(ang)*radius*R(.7f,1.22f),0,Sin(ang)*radius*.76f),0,0,c*R(.38f,.76f));
    }
    for(int k=0;k<5;k++){tri[8].Add(top);tri[8].Add(top+1+k);tri[8].Add(top+1+(k+1)%5);}
   }
  }
  if(begin<960){
   for(int s=-1;s<=1;s+=2)for(int i=0;i<32;i+=8){
    if(s>0&&begin+i>=724&&begin+i<=768)continue;
    var a=Point(RouteSurface.Lane(s*8.15f,begin+i),begin+i);
    Rod(a,a+Vector3.up*(.85f),.055f,new Color(.68f,.7f,.73f));
    Rod(a+Vector3.up*(.65f),a+Vector3.up*(.82f),.065f,s==1?new Color(.97f,.28f,.12f):Color.white);
   }
  }
  foreach(var mark in TrailMarker.points)if(mark.kind==TrailMarker.Kind.Tree){var p=mark.transform.position;if(FloorToInt(p.z/32)==index)trunks.Add(new Vector3(p.x,.16f,p.z));}
  if(begin<forest){
   var top=TrailMarker.Pole(index);trunks.Add(new Vector3(top.x,.105f,top.z));var grey=new Color(.54f,.49f,.45f);
   Rod(top-Vector3.up*7,top+Vector3.up*.24f,.105f,grey,9);
   Rod(top-Vector3.right*.23f,top+Vector3.right*.23f,.044f,grey);

  }
  // Sow after the trees so their seed sequence and collisions stay unchanged.
  if(begin<3600 && begin+32>800){
   for(int side=-1;side<=1;side+=2)for(int patch=0;patch<18;patch++){
    float center=begin+(patch+R(.15f,.85f))*32/18;
    float edge=side*R(1.75f,3.8f);
    float size=R(.75f,1.15f);
    for(int k=0;k<8;k++){
     float z=center+R(-.88f,.88f);
     if(z<forest-8||z>=3600)continue;
     float x=edge+R(-.52f,.52f);
     Plant(4,x,z,size*R(.72f,1.25f),.61f,2);
    }
    if(side==1&&center>815&&center<3590&&patch%3==0)
     for(int k=0;k<3;k++)Plant(4,R(-.22f,.22f),center+R(-.51f,.51f),R(.25f,.46f),.61f,2);
   }
  }
  Walk.VillageLots(index,trunks,null);
  if(index==73)trunks.Add(new Vector3(Bend(2340)+10,1.9f,2340));
  if(index==19)for(int a=-3;a<=3;a++)trunks.Add(new Vector3(Bend(626)-14.6f,.37f,626+a));
  if(index==34)trunks.Add(new Vector3(Bend(1098)-5,.69f,1098));
  if(index==375)for(int k=-9;k<=9;k++)for(int l=-6;l<=6;l++)
   if(Abs(k)==9||Abs(l)==6)trunks.Add(new Vector3(Bend(12000)+2+k*.5f,.32f,12009+l*.5f));
  MarshProps(index);FloodedWood(index);
  mesh=new Mesh{name="Verge "+index,indexFormat=UnityEngine.Rendering.IndexFormat.UInt32};
  mesh.SetVertices(pos);mesh.SetColors(colors);mesh.SetUVs(0,uv);mesh.subMeshCount=tri.Length;
  for(int j=0;j<tri.Length;j++)mesh.SetTriangles(tri[j],j,false);
  if(flowers.Count>0){
   var roots=new Vector4[pos.Count];
   foreach(var f in flowers)for(int j=0;j<8;j++)
    roots[f.start+j]=new Vector4(f.root.x,f.root.z,f.height,1);
   mesh.SetUVs(1,roots);
  }
  mesh.RecalculateBounds();mesh.UploadMeshData(true);
 }
}
