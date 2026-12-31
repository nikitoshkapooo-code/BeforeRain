using UnityEngine;
using System.Collections.Generic;
using static UnityEngine.Mathf;

[RequireComponent(typeof(Terrain))]
public class RoadTile:MonoBehaviour {
 [Range(0,1)] public float mudSoftness=.85f;
 [Range(.2f,1.5f)] public float grip=1;
 public bool naturalPlants=true;
 public const int Size=128;
 public static Vector2Int Key(float x,float z)=>new(FloorToInt((x+64)/Size),FloorToInt((z+32)/Size));
 public static Vector3 Origin(Vector2Int k)=>new(k.x*Size-64,-16,k.y*Size-32);
 static readonly Dictionary<Vector2Int,RoadTile> tiles=new();
 float[,] heights;
 float[,,] paint;
 Vector3 origin;
 public static void Bind(){
  tiles.Clear();
  foreach(var t in FindObjectsByType<RoadTile>(FindObjectsSortMode.None)){
   var terrain=t.GetComponent<Terrain>();var data=terrain.terrainData;
   t.origin=t.transform.position;
   tiles[Key(t.origin.x+64,t.origin.z+64)]=t;
   t.heights=data.GetHeights(0,0,data.heightmapResolution,data.heightmapResolution);
   t.paint=data.GetAlphamaps(0,0,data.alphamapWidth,data.alphamapHeight);
   terrain.enabled=false;t.GetComponent<TerrainCollider>().enabled=false;
  }
 }
 public static void Clear()=>tiles.Clear();
 public static float Height(float x,float z,float original){
  if(!tiles.TryGetValue(Key(x,z),out var t))return original;
  float u=x-t.origin.x,v=z-t.origin.z;
  var a=t.heights;int n=a.GetLength(0)-1;
  float i=Clamp01(u/Size)*n,j=Clamp01(v/Size)*n;
  int b=Min((int)i,n-1),c=Min((int)j,n-1);
  float h=Lerp(Lerp(a[c,b],a[c,b+1],i-b),Lerp(a[c+1,b],a[c+1,b+1],i-b),j-c);
  float edge=1;
  if(u<1&&!tiles.ContainsKey(Key(x-2,z)))edge=u;
  if(v<1&&!tiles.ContainsKey(Key(x,z-2)))edge=Min(edge,v);
  if(u>127&&!tiles.ContainsKey(Key(x+2,z)))edge=128-u;
  if(v>127&&!tiles.ContainsKey(Key(x,z+2)))edge=Min(edge,128-v);
  return Lerp(original,t.origin.y+32*h,edge);
 }
 static Vector4 Weights(RoadTile t,float x,float z){
  var a=t.paint;int n=a.GetLength(0);
  int i=Clamp((int)((x-t.origin.x)*n/Size),0,n-1),j=Clamp((int)((z-t.origin.z)*n/Size),0,n-1);
  return new Vector4(a[j,i,1],a[j,i,2],a[j,i,3],a[j,i,0]);
 }
 public static Vector4 Surface(float x,float z)=>tiles.TryGetValue(Key(x,z),out var t)?Weights(t,x,z):Vector4.zero;
 public static bool Block(float x,float z){
  if(!tiles.TryGetValue(Key(x,z),out var t))return false;
  return !t.naturalPlants||Weights(t,x,z).w<.46f;
 }
 public static float Wet(Vector2 p,float basic,float storm){
  if(!tiles.TryGetValue(Key(p.x,p.y),out var t))return basic;
  var w=Weights(t,p.x,p.y);
  return Clamp01((w.x*(.12f+.29f*storm)+w.y*t.mudSoftness+w.z+w.w*(.08f+.19f*storm))/t.grip);
 }
}
