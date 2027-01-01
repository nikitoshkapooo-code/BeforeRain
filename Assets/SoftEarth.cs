using UnityEngine;
using System.Collections.Generic;
using static UnityEngine.Mathf;

// Signed terrain displacement on a persistent 5 cm world lattice.
class SoftEarth {
 const int N=225,H=112;
 readonly Dictionary<long,float> cuts=new();
 readonly Vector3[] points=new Vector3[N*N];
 readonly Vector2[] uv=new Vector2[N*N];
 readonly Color32[] colors=new Color32[N*N];
 readonly Mesh mesh=new Mesh();
 readonly int[] grid=new int[N];
 int cx=int.MinValue,cz;
 bool dirty;
 readonly Dictionary<Vector2Int,Mesh> tiles=new();
 readonly HashSet<Vector2Int> touched=new();
 readonly Dictionary<Vector2Int,GameObject> objects=new();
 readonly Dictionary<Vector2Int,float[]> bases=new();
 readonly HashSet<Vector2Int> changed=new();
 readonly Texture2D coverage=new Texture2D(32,32,TextureFormat.RGBA32,false,true){filterMode=FilterMode.Point};
 readonly Color32[] mask=new Color32[1024];
 readonly Material ground;
 readonly Texture2D trackMap=new Texture2D(256,256,TextureFormat.R8,false,true){wrapMode=TextureWrapMode.Clamp};
 readonly byte[] pixels=new byte[256*256];
 float tick;
 void Flatten(int x,int y){
  if(Time.time<tick)return;
  tick=Time.time+.13f;
  System.Array.Clear(pixels,0,pixels.Length);
  foreach(var cell in tiles.Keys){
   int left=cell.x*S-x+256,top=cell.y*S-y+256;
   if(left>=512||top>=512||left+S<=0||top+S<=0)continue;
   for(int j=Max(0,(top+1)/2);j<Min(256,(top+S+1)/2);j++)
    for(int i=Max(0,(left+1)/2);i<Min(256,(left+S+1)/2);i++)
     pixels[j*256+i]=(byte)Clamp(Abs(D(x+2*i-256,y+2*j-256))*5800,0,255);
  }
  trackMap.LoadRawTextureData(pixels);trackMap.Apply();
  Shader.SetGlobalVector("_TrackCenter",new Vector4(x*.05f,y*.05f,0,0));
  Shader.SetGlobalTexture("_TrackMap",trackMap);
 }
 const int S=80;
 const int W=S+1;
 readonly Vector4[] weights=new Vector4[W*W],wide=new Vector4[N*N];
 // Store wheel coordinates separately from the solver's load-bearing surface.
 // A stale stamp can fade away without keeping its terrain mesh resident.
 readonly Dictionary<long,Vector4> print=new();
 readonly Queue<(long key,float born)> recentPrints=new();
 readonly Vector4[] stamp=new Vector4[W*W];
 Vector2 lastPrint;
 float odometer;
 public void Imprint(Vector2 p,Vector2 axis,float slip){
  while(recentPrints.Count>0 && (recentPrints.Count>40000 || recentPrints.Peek().born<Time.time-96)){
   var old=recentPrints.Dequeue();
   if(print.TryGetValue(old.key,out var mark)&&mark.z<=old.born)print.Remove(old.key);
  }
  float travel=Vector2.Distance(p,lastPrint);
  if(travel<.025f)return;
  if(travel<1)odometer+=Vector2.Dot(p-lastPrint,axis);
  lastPrint=p;
  int x=RoundToInt(p.x*20),y=RoundToInt(p.y*20);
  float tread=Clamp01(1-Abs(slip)*.083f);
  for(int a=x-3;a<=x+3;a++)for(int b=y-3;b<=y+3;b++){
   Vector2 d=new Vector2(a*.05f,b*.05f)-p;
   float lateral=d.x*axis.y-d.y*axis.x;
   float along=Vector2.Dot(d,axis);
   if(Abs(lateral)>.137f||Abs(along)>.085f)continue;
   recentPrints.Enqueue((Key(a,b),Time.time));
   print[Key(a,b)]=new Vector4(lateral,odometer+along,Time.time,tread);
  }
 }
 readonly Vector3[] xyz=new Vector3[W*W];
 readonly Vector2[] tex=new Vector2[W*W];
 readonly Color32[] tint=new Color32[W*W];
 readonly int[] faces=new int[6*S*S];
 Vector2Int origin=new(-9999,-9999);
 public SoftEarth(Material surface){
  ground=surface;
  Shader.SetGlobalTexture("_RutTiles",coverage);
  int f=0;
  for(int j=1;j<=S;j++)for(int i=1;i<=S;i++){
   int a=j*W+i;
   faces[f++]=a-W-1;faces[f++]=a-1;faces[f++]=a;
   faces[f++]=a;faces[f++]=a-W;faces[f++]=a-W-1;
  }
  var obj=new GameObject("Грунт • 5 см");
  obj.AddComponent<MeshRenderer>().sharedMaterial=surface;
  obj.AddComponent<MeshFilter>().sharedMesh=mesh;
  mesh.MarkDynamic();
  int[] tris=new int[6*(N-1)*(N-1)];
  int k=0;
  for(int j=0;j<N;j++){
   int h=j-H;
   grid[j]=h*5+(int)Sign(h)*RoundToInt(Pow(Max(0,Abs(h)-104),3)*12.5f);
   if(j==0)continue;
   for(int i=1;i<N;i++){
    int p=j*N+i;
    tris[k++]=p-N-1;tris[k++]=p-1;tris[k++]=p;
    tris[k++]=p;tris[k++]=p-N;tris[k++]=p-N-1;
   }
  }
  mesh.vertices=points;mesh.SetUVs(1,wide);mesh.triangles=tris;
 }
 static long Key(int x,int y)=>((long)(x*73856093)<<32)|(uint)y;
 float D(int x,int y){cuts.TryGetValue(Key(x,y),out float d);return d;}
 public float Depth(Vector2 p){
  p*=20;int x=FloorToInt(p.x),y=FloorToInt(p.y);
  return Lerp(Lerp(D(x,y),D(x+1,y),p.x-x),Lerp(D(x,y+1),D(x+1,y+1),p.x-x),p.y-y);
 }
 public float Height(Vector2 p)=>Verge.Alt(p.x-Verge.Bend(p.y),p.y)-Depth(p);
 // The contact patch is narrow along the travel axis. Displaced soil
 // goes to the sides only, never directly ahead of the tyre.
 public void Press(Vector2 p,Vector2 forward,float softness,float amount,bool rear){
  p*=20;int x=RoundToInt(p.x),y=RoundToInt(p.y);
  float cap=.046f+.215f*softness;
  float width=2.1f+2.6f*softness;
  for(int a=x-9;a<=x+9;a++)for(int b=y-9;b<=y+9;b++){
   float dx=a-p.x,dy=b-p.y;
   float along=Abs(dx*forward.x+dy*forward.y);
   if(along>=3.8f)continue;
   float across=Abs(dx*forward.y-dy*forward.x);
   float grit=Sin(a*1.17f+b*.72f)*Cos(b*1.61f-a*.31f);
   float r=across/(width+.19f*grit);
   if(r>1.92f)continue;
   float d=D(a,b),old=d;
   float force=amount*(.24f+.76f*softness)*SmoothStep(1,0,along/3.8f);
   if(r<1){
    float profile=1-SmoothStep(0,1,InverseLerp(.32f,1,r));
    float baseDepth=cap*profile*(1+.06f*grit);
    if(baseDepth>d)d+=Min(baseDepth-d,force*profile*(rear?1.27f:.69f));
   }else if(d<=0){
    float ridge=SmoothStep(1,0,Abs(r-1.42f)/.5f);
    d=Max(-.108f,d-force*ridge*(.54f+.14f*grit));
   }
   if(d==old)continue;
   cuts[Key(a,b)]=d;
   int tx=FloorToInt(a/(float)S),tz=FloorToInt(b/(float)S);
   changed.Add(new Vector2Int(tx,tz));
   if(a%S==0)changed.Add(new Vector2Int(tx-1,tz));
   if(b%S==0)changed.Add(new Vector2Int(tx,tz-1));
   if(a%S==0&&b%S==0)changed.Add(new Vector2Int(tx-1,tz-1));
  }
 }
 public void FromSCM(int a,int b,float level){
  if(!float.IsFinite(level))return;
  float d=Clamp(-level,-.16f,.25f);
  if(Abs(D(a,b)-d)<.0008f)return;
  cuts[Key(a,b)]=d;
  int i=FloorToInt(a/(float)S),j=FloorToInt(b/(float)S);
  changed.Add(new Vector2Int(i,j));
  if(a%S==0)changed.Add(new Vector2Int(i-1,j));
  if(b%S==0)changed.Add(new Vector2Int(i,j-1));
  if(a%S==0&&b%S==0)changed.Add(new Vector2Int(i-1,j-1));
 }
 void RefreshTiles(float x,float z,float forest){
  Vector2Int next=new(FloorToInt(x/4),FloorToInt(z/4));
  bool remap=next!=origin;
  origin=next;
  if(remap){
   foreach(var key in new List<Vector2Int>(tiles.Keys)){
    if(Abs(key.x-next.x)<=10&&Abs(key.y-next.y)<=10)continue;
    Object.Destroy(objects[key]);Object.Destroy(tiles[key]);
    bases.Remove(key);tiles.Remove(key);objects.Remove(key);
   }
   for(int j=-10;j<=10;j++)for(int i=-10;i<=10;i++){
    var key=next+new Vector2Int(i,j);
    if(touched.Contains(key)&&!tiles.ContainsKey(key))changed.Add(key);
   }
  }
  foreach(var key in changed){
   bool create=!tiles.TryGetValue(key,out Mesh m);
   if(create){
    tiles[key]=m=new Mesh();m.MarkDynamic();remap=true;
    touched.Add(key);var o=objects[key]=new GameObject("Колея "+key);
    o.AddComponent<MeshRenderer>().sharedMaterial=ground;
    o.AddComponent<MeshFilter>().sharedMesh=m;
   }
   if(create)bases[key]=new float[W*W];
   var bed=bases[key];
   for(int j=0;j<W;j++){
    int b=key.y*S+j;float wz=b*.05f,bend=Verge.Bend(wz);
    for(int i=0;i<W;i++){
     int a=key.x*S+i,k=j*W+i;float wx=a*.05f,u=wx-bend,d=D(a,b);
     if(create){
     float h=Verge.Alt(u,wz);
     if(i==0||i==S){
      float z0=Floor(wz*4)*.25f;
      h=Lerp(Verge.Alt(wx-Verge.Bend(z0),z0),Verge.Alt(wx-Verge.Bend(z0+.25f),z0+.25f),(wz-z0)*4);
     }else if(j==0||j==S){
      float x0=Floor(wx*4)*.25f;
      h=Lerp(Verge.Alt(x0-bend,wz),Verge.Alt(x0+.25f-bend,wz),(wx-x0)*4);
     }
     weights[k]=RoadTile.Surface(wx,wz);bed[k]=h;
     tex[k]=new Vector2(u,Clamp01((wz-forest+35)/52));
     }
     if(d<=.0008f||!print.TryGetValue(Key(a,b),out stamp[k]))stamp[k]=default;
     xyz[k]=new Vector3(wx,bed[k]-d,wz);
     tint[k]=new Color32((byte)Clamp(d*1770,0,255),(byte)Clamp(-d*3100,0,255),255,255);
    }
   }
   m.vertices=xyz;m.colors32=tint;m.SetUVs(2,stamp);if(create){m.SetUVs(1,weights);m.uv=tex;}
   if(create)m.triangles=faces;
   m.RecalculateNormals();m.RecalculateBounds();
  }
  changed.Clear();
  if(!remap)return;
  Shader.SetGlobalVector("_RutOrigin",new Vector4(next.x-16,next.y-16,0,0));
  for(int j=0;j<32;j++)for(int i=0;i<32;i++)
   mask[j*32+i]=tiles.ContainsKey(new Vector2Int(next.x+i-16,next.y+j-16))?new Color32(255,0,0,255):default;
  coverage.SetPixels32(mask);coverage.Apply();
 }
 public void Draw(float x,float z,float forest){
  RefreshTiles(x,z,forest);
  int ix=RoundToInt(x*4)*5,iz=RoundToInt(z*4)*5;
  if(touched.Count>0)Flatten(ix,iz);
  // Keep the 25 cm lattice aligned with the rut mesh while recentering only every 4 m.
  if(cx!=int.MinValue&&Abs(ix-cx)<80&&Abs(iz-cz)<80&&!dirty)return;
  int dx=cx==int.MinValue?N:(ix-cx)/5,dz=cx==int.MinValue?N:(iz-cz)/5;
  cx=ix;cz=iz;dirty=false;
  // Move shared rows before filling the newly exposed edges. Center has uniform spacing.
  int first=Max(8,8-dx),end=Min(N-8,N-8-dx);
  if(first<end&&Abs(dz)<N-16){
   for(int row=8;row<N-8;row++){
    int j=dz<0?N-1-row:row;
    if(j+dz<8||j+dz>=N-8)continue;
    int dst=j*N+first,src=dst+dz*N+dx;
    System.Array.Copy(points,src,points,dst,end-first);
    System.Array.Copy(wide,src,wide,dst,end-first);
    System.Array.Copy(uv,src,uv,dst,end-first);
   }
  }
  for(int j=0;j<N;j++){
   int b=cz+grid[j];float wz=b*.05f,bend=Verge.Bend(wz);
   float path=Clamp01((wz-forest+35)/52);
   for(int i=0;i<N;i++){
    if(i==first&&first<end&&j>=8&&j<N-8&&j+dz>=8&&j+dz<N-8){i=end-1;continue;}
    int a=cx+grid[i],k=j*N+i;float wx=a*.05f,u=wx-bend;
    float d=0;
    wide[k]=RoadTile.Surface(wx,wz);points[k]=new Vector3(wx,Verge.Alt(u,wz)-d,wz);
    uv[k]=new Vector2(u,path);
    colors[k]=new Color32((byte)Clamp(d*3600,0,255),(byte)Clamp(-d*7400,0,255),0,255);
   }
  }
  mesh.vertices=points;mesh.SetUVs(1,wide);mesh.uv=uv;mesh.colors32=colors;
  mesh.bounds=new Bounds(new Vector3(x,0,z),new Vector3(700,100,700));
 }
}
