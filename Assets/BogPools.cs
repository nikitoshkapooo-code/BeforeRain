using UnityEngine;
using static UnityEngine.Mathf;
public partial class Walk {
 Material bog;
 readonly Vector4[] rings=new Vector4[10];
 int ring;
 float nextWake;
 void Pool(GameObject sector,int index){
  bool river=index==34;if(index==374||index==375)return; if(index<225&&!river)return;
  int c=Backwater.Zone(index*32+16);
  if(c>=0){
   if(index*32+16!=Backwater.Z(c))return;
   Basin(sector,index);
  }
  if(!bog){
   bog=new Material(Resources.Load<Shader>("Bog"));
   bog.SetTexture("_Mat",Tex("DuckMat"));
   bog.SetTexture("_CloudMap",Tex("Sky"));
   for(int i=0;i<rings.Length;i++)rings[i].z=-10;
  }
  var o=GameObject.CreatePrimitive(PrimitiveType.Quad);
  o.name="Стоячая вода";o.layer=2;
  Destroy(o.GetComponent<Collider>());
  o.transform.SetParent(sector.transform,false);
  float z=index*32+16;
  o.transform.SetPositionAndRotation(new Vector3(Verge.Bend(z),river?TrailLayout.Water:RouteSurface.Level(z),z),Quaternion.Euler(90,0,0));
  o.transform.localScale=new Vector3(c>=0?82:river?400:34,c>=0?96:river?21:28,1);
  o.GetComponent<MeshRenderer>().sharedMaterial=bog;
 }
 void Wake(){
  if(!bog||(z<7150&&Abs(z-1104)>24))return;
  if(riding&&Time.time>=nextWake&&velocity+slip>.28f){
   nextWake=Time.time+.107f;
   void Hit(Transform wheel){
    Vector3 p=wheel.position;
    if((Backwater.Zone(p.z)<0&&Abs(Repeat(p.z,32)-16)>13)||p.y-.27f>(z<7150?TrailLayout.Water:RouteSurface.Level(p.z)))return;
    float level=z<7150?TrailLayout.Water:RouteSurface.Level(p.z);
    WaterFan(new Vector3(p.x,level,p.z),pit.root,velocity+slip,22,false);
    rings[ring++%rings.Length]=new Vector4(p.x,p.z,Time.time,Clamp01(.3f+(velocity+slip)*.08f));
   }
   Hit(pit.front);Hit(pit.rear);
  }
  bog.SetVectorArray("_Wake",rings);
 }
}
