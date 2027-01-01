using UnityEngine;
using System.Collections.Generic;
using static UnityEngine.Mathf;
partial class PitModel {
 public List<Transform> parts=new();
 public Transform root=new GameObject("Питбайк 125").transform,front,rear,body;
 Material paint=new Material(Resources.Load<Shader>("Enduro"));
 List<Vector3> v=new(); List<int> t=new(); List<Color> c=new();
 static Vector3 P(float x,float y,float z)=>new(x,y,z);
 Vector3 X=Vector3.right,Y=Vector3.up,Z=Vector3.forward;
 const int black=0x171622,steel=0xa3a5ab,red=0xff3914,white=0xedece3,blue=0x303549;
 void Tube(Vector3 a,Vector3 b,float r,int rgb,float end=-1,int n=12,float ratio=1){
  var d=(b-a).normalized;var u=Vector3.Cross(d,Abs(d.x)>.95f?Y:X).normalized;var w=Vector3.Cross(d,u);
  int k=v.Count;
  for(int j=0;j<n;j++){
   float f=j*2*PI/n;var e=u*Cos(f)+w*(Sin(f)*ratio);
   v.Add(a+r*e);v.Add(b+(end<0?r:end)*e);
   Color col=new Color32((byte)(rgb>>16),(byte)(rgb>>8),(byte)rgb,255);c.Add(col);c.Add(col);
   int p=k+j*2,q=k+(j+1)%n*2;t.AddRange(new[]{p,q,p+1,q,q+1,p+1});
   if(n!=20&&n!=24&&j>0&&j<n-1)t.AddRange(new[]{k,q,p,k+1,p+1,q+1});
  }
 }
 Transform Finish(string name,Vector3 pivot){
  var m=new Mesh();m.SetVertices(v);m.SetTriangles(t,0);m.SetColors(c);m.RecalculateNormals();
  var ns=m.normals;
  var sums=new Dictionary<Vector3Int,Vector3>();
  for(int j=0;j<v.Count;j++){
   var key=Vector3Int.RoundToInt(v[j]*10000);
   sums.TryGetValue(key,out var sum);sums[key]=sum+ns[j];
  }
  for(int j=0;j<v.Count;j++)ns[j]=sums[Vector3Int.RoundToInt(v[j]*10000)].normalized;
  m.normals=ns;
  var g=new GameObject(name);g.transform.SetParent(root,false);g.transform.localPosition=pivot;
  g.AddComponent<MeshFilter>().sharedMesh=m;g.AddComponent<MeshRenderer>().sharedMaterial=paint;
  v.Clear();t.Clear();c.Clear();return g.transform;
 }
 public Transform fork;
 Texture2D Map(string key,int w,int h){
  var a=new Texture2D(w,h,TextureFormat.RGBA32,false);a.LoadRawTextureData(Resources.Load<TextAsset>(key).bytes);a.Apply();a.wrapMode=TextureWrapMode.Clamp;return a;
 }
 Transform Node(string name,Vector3 position,Transform parent){
  var g=new GameObject(name).transform;g.SetParent(parent,false);g.localPosition=position;return g;
 }
 void Bike(){
  body=Node("Рама",Vector3.zero,root);
  fork=Node("Вилка",P(0,.871f,.269f),body);
  front=Node("Переднее",P(0,.281f,.59f)-fork.localPosition,fork);
  rear=Node("Заднее",P(0,.2754f,-.601f),body);

  var parents=new[]{body,front,rear,fork};
  var r=new System.IO.BinaryReader(new System.IO.MemoryStream(Resources.Load<TextAsset>("CRF").bytes));
  Vector3 V()=>P(r.ReadSingle(),r.ReadSingle(),r.ReadSingle());
  while(r.BaseStream.Position<r.BaseStream.Length){
   Transform parent=parents[r.ReadInt32()];int id=r.ReadInt32(),n=r.ReadInt32(),len=r.ReadInt32();
   var pos=new Vector3[n];var normals=new Vector3[n];var uv=new Vector2[n];var colors=new Color[n];var indices=new int[len];
   Color tint=new Color32((byte)(id>>16),(byte)(id>>8),(byte)id,255);
   for(int i=0;i<n;i++){pos[i]=V()-parent.position;normals[i]=V();uv[i]=new Vector2(r.ReadSingle(),r.ReadSingle());colors[i]=tint;}
   for(int i=0;i<len;i++)indices[i]=r.ReadInt32();
   var mesh=new Mesh{vertices=pos,normals=normals,uv=uv,colors=colors,triangles=indices};
   var obj=Node("CRF",Vector3.zero,parent).gameObject;
   obj.AddComponent<MeshFilter>().sharedMesh=mesh;obj.AddComponent<MeshRenderer>().sharedMaterial=paint;
  }
 }
 public PitModel(string actor=null){
  if(actor==null)Bike();else body=Node(actor,Vector3.zero,root);
  for(int j=0;j<10;j++)parts.Add(Node("Rider "+j,Vector3.zero,body));
  LoadTrailRider(actor);if(actor==null){TrailHelmet();ForkDetails();}
 }
}
partial class PitModel {
 SkinnedMeshRenderer suit,gloves;
 void LoadTrailRider(string actor){
  var mat=new Material(paint);mat.SetFloat("_Skin",1);if(actor!=null){mat.shader=Resources.Load<Shader>("RoomLight");mat.SetFloat("_Actor",1);}
  mat.mainTexture=Resources.Load<Texture2D>(actor==null?"RaceCloth":actor=="Mother"?"Mother":"TrailJacket");
  using var reader=new System.IO.BinaryReader(new System.IO.MemoryStream(Resources.Load<TextAsset>(actor==null?"RaceSuit":actor=="Mother"?"Mother":"TrailRider").bytes));
  int n=reader.ReadInt32();
  var pos=new Vector3[n];var uv=new Vector2[n];var weights=new BoneWeight[n];
  float F()=>reader.ReadSingle();
  for(int j=0;j<n;j++){
   pos[j]=P(F(),F(),F());uv[j]=new Vector2(F(),F());
   weights[j]=new BoneWeight{boneIndex0=reader.ReadByte(),boneIndex1=reader.ReadByte(),boneIndex2=reader.ReadByte(),weight0=F(),weight1=F(),weight2=F()};
  }
  var bind=new Matrix4x4[10];for(int j=0;j<10;j++)bind[j]=Matrix4x4.identity;
  SkinnedMeshRenderer Skin(string label){
   int[] tri=new int[reader.ReadInt32()];for(int j=0;j<tri.Length;j++)tri[j]=reader.ReadInt32();
   var mesh=new Mesh{name=label,vertices=pos,uv=uv,uv2=new Vector2[n],colors=new Color[n],triangles=tri,bindposes=bind,boneWeights=weights};mesh.RecalculateNormals();
   var skin=Node(label,Vector3.zero,body).gameObject.AddComponent<SkinnedMeshRenderer>();
   skin.bones=parts.ToArray();skin.rootBone=parts[8];skin.sharedMesh=mesh;skin.sharedMaterial=mat;skin.updateWhenOffscreen=true;
   return skin;
  }
  suit=Skin("Куртка и ботинки");gloves=actor=="Mother"?suit:Skin("Рукава и перчатки");
 }
 public void ShowGloves(bool value)=>gloves.enabled=value;
 public bool SuitShown=>suit.enabled;
 public void SuitVisible(bool show){suit.enabled=show;if(shell)shell.gameObject.SetActive(show);}
 public void RagdollSkin(Rigidbody[] loose){
  Transform[] rig=loose==null?parts.ToArray():System.Array.ConvertAll(loose,b=>b.transform);
  foreach(var skin in new[]{suit,gloves}){skin.bones=rig;skin.rootBone=rig[8];skin.enabled=true;}
 }
 public void HideSkin(){if(shell)shell.gameObject.SetActive(false);suit.enabled=gloves.enabled=false;}
}
