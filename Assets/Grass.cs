using UnityEngine;
using System.Collections.Generic;
using static UnityEngine.Mathf;
public partial class Walk {
 readonly Dictionary<Vector2Int,GameObject> patches=new();
 Vector2Int prev=new(-999,-999);
 readonly Queue<Vector2Int> pendingGrass=new();
 void Grass(){
  Vector2Int center=new(FloorToInt((offset+Verge.Bend(z))/10),FloorToInt(z/10));
  bool jump=Abs(center.x-prev.x)>1||Abs(center.y-prev.y)>1;
  if(prev!=center){
  pendingGrass.Clear();
  prev=center;
  foreach(var k in new List<Vector2Int>(patches.Keys)){
   if(Abs(k.x-center.x)<=GrassRange&&Abs(k.y-center.y)<=GrassRange)continue;
   RemoveMesh(patches[k]);patches.Remove(k);
  }
  for(int x=center.x-GrassRange;x<=center.x+GrassRange;x++)for(int y=center.y-GrassRange;y<=center.y+GrassRange;y++){
   Vector2Int key=new(x,y);if(patches.ContainsKey(key))continue;
   pendingGrass.Enqueue(key);
  }
  }
  int budget=jump?pendingGrass.Count:1;
  while(pendingGrass.Count>0&&budget-->0){
   var key=pendingGrass.Dequeue();
   int x=key.x,y=key.y;
   var o=patches[key]=new GameObject("Луг");o.layer=2;
   o.AddComponent<MeshFilter>().sharedMesh=new Verge(x,y,mats[1]).mesh;
   o.AddComponent<MeshRenderer>().sharedMaterial=mats[1];
  }
 }
}
