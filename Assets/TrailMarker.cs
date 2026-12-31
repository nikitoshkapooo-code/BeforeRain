using UnityEngine;
public class TrailMarker:MonoBehaviour {
 public enum Kind {Tree,Shrub,Grass,Pole,Start}
 public Kind kind;
 public int span;
 public float cableHeight=6.8f;
 public static TrailMarker[] points=System.Array.Empty<TrailMarker>();
 public static Vector3 Pole(int index){
  if(index==8)return Verge.Point(9.6f,249)+Vector3.up*6.8f;
  if(index*32<800)return Verge.Point(9.6f,index*32)+Vector3.up*6.8f;
  foreach(var m in points)if(m.kind==Kind.Pole&&m.span==index){
   var p=m.transform.position;
   return new Vector3(p.x,Verge.Alt(p.x-Verge.Bend(p.z),p.z)+m.cableHeight,p.z);
  }
  return Verge.Point(2.94f,index*32)+Vector3.up*6.8f;
 }
 public static void Load(){
  points=FindObjectsByType<TrailMarker>(FindObjectsSortMode.None);
  foreach(var m in points){
   var p=m.transform.position;
   m.transform.position=new Vector3(p.x,Verge.Alt(p.x-Verge.Bend(p.z),p.z),p.z);
   if(m.kind==Kind.Pole||m.kind==Kind.Start)m.gameObject.SetActive(false);
  }
 }
}
