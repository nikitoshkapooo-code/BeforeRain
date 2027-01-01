using UnityEngine;
using System.Collections.Generic;
using System.IO;

public partial class Verge {
 public readonly List<(int first,int count,Vector3 foot,float height,int species)> grove=new();
}
public partial class Walk {
 readonly Dictionary<int,List<(int first,int count,Vector3 foot,float height,int species)>> forests=new();
 readonly List<Transform>[] trees={new(),new()};
 readonly Mesh[] treeMeshes=new Mesh[2];
 readonly Material[] needles=new Material[2];
 int WoodRange=>detail switch{0=>10,1=>16,2=>22,_=>32};
 Vector3 groveEye=new Vector3(0,0,-50000);
 int lastRange;
 void LoadTree(int kind){
  string name=kind==0?"Bereza":"Sosna";
  using var reader=new BinaryReader(new MemoryStream(Resources.Load<TextAsset>(name).bytes));
  int count=reader.ReadInt32();var ids=new int[reader.ReadInt32()];
  var points=new Vector3[count];var norm=new Vector3[count];var uv=new Vector2[count];
  Vector3 Read()=>new(reader.ReadSingle(),reader.ReadSingle(),reader.ReadSingle());
  for(int i=0;i<count;i++){
   points[i]=Read();norm[i]=Read();uv[i]=new Vector2(reader.ReadSingle(),reader.ReadSingle());
  }
  for(int i=0;i<ids.Length;i++)ids[i]=reader.ReadInt32();
  var mesh=treeMeshes[kind]=new Mesh{name=name,vertices=points,normals=norm,uv=uv,triangles=ids};
  mesh.RecalculateBounds();mesh.UploadMeshData(true);
  var mat=needles[kind]=new Material(Resources.Load<Shader>("Grove")){enableInstancing=true};
  mat.mainTexture=Tex(name+"Crown");
  mat.SetTexture("_Trunk",Tex(name+"Woody"));
 }
 void WoodNear(int section,bool force){
  Vector3 center=new Vector3(Verge.Bend(z)+offset,0,z);
  if(!force&&(center-groveEye).sqrMagnitude<.49f&&lastRange==WoodRange)return;
  groveEye=center;lastRange=WoodRange;
  Shader.SetGlobalVector("_Grove",new Vector4(center.x,z,WoodRange*WoodRange,0));
  for(int k=0;k<2;k++){
   int slot=0;
   for(int a=section-2;a<=section+2;a++){
    if(!forests.TryGetValue(a,out var points))continue;
    foreach(var tree in points){
     if(k!=tree.species)continue;
     var p=tree.foot;float x=p.x-center.x,d=p.z-z;
     if(x*x+d*d>WoodRange*WoodRange)continue;
     if(slot==trees[k].Count){
      if(!treeMeshes[k])LoadTree(k);
      var g=new GameObject(k==0?"Берёза":"Сосна");
      g.transform.SetParent(transform,false);
      g.AddComponent<MeshFilter>().sharedMesh=treeMeshes[k];
      g.AddComponent<MeshRenderer>().sharedMaterial=needles[k];
      trees[k].Add(g.transform);
     }
     var tr=trees[k][slot++];
     tr.SetPositionAndRotation(p,Quaternion.Euler(0,p.x*83+p.z*31,0));
     tr.localScale=Vector3.one*tree.height;
     if(!tr.gameObject.activeSelf)tr.gameObject.SetActive(true);
    }
   }
   for(;slot<trees[k].Count&&trees[k][slot].gameObject.activeSelf;slot++)trees[k][slot].gameObject.SetActive(false);
  }
 }
}
public partial class Walk {
 System.Collections.IEnumerator ModelCheck(){
  hour=14;testing=true;benchGas=0;rainOverride=0;
  Begin(91,true);Mount(true);pit.Livery(0);orbit=112;range=2.1f;elevation=6;
  yield return new WaitForSeconds(.7f);Capture("crf");
  orbit=65;benchGas=1;
  yield return new WaitForSeconds(1.7f);Capture("drive");
  firstPerson=true;
  yield return new WaitForSeconds(.45f);Capture("grip");firstPerson=false;
  Begin(48,true);Mount(true);benchGas=0;orbit=-66;range=3.65f;elevation=7;
  yield return new WaitForSeconds(.55f);Capture("izba");
  Begin(forest+56,true);Mount(true);pit.Livery(1);orbit=31;range=3.25f;elevation=12;
  yield return new WaitForSeconds(.8f);Capture("grove");Fall();
  yield return new WaitForSeconds(.82f);Capture("tumbleCRF");
  Debug.Log("DONE");Application.Quit();
 }
}
