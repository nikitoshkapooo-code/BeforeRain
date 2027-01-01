using UnityEngine;
using static UnityEngine.Mathf;
public partial class Walk {
 const int beads=56;
 Mesh film;
 readonly Vector4[] bead=new Vector4[beads];
 readonly Vector3[] corners=new Vector3[beads*4];
 readonly Color[] tones=new Color[beads*4];
 void Glass(float dt){
  if(!film){
   var obj=new GameObject("Стекло",typeof(MeshFilter),typeof(MeshRenderer));
   obj.layer=2;obj.transform.SetParent(eye.transform,false);obj.transform.localPosition=Vector3.forward*.32f;
   var renderer=obj.GetComponent<MeshRenderer>();renderer.sharedMaterial=new Material(Resources.Load<Shader>("Visor"));
   renderer.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
   film=new Mesh();film.MarkDynamic();obj.GetComponent<MeshFilter>().sharedMesh=film;
   var uv=new Vector2[4*beads];var tri=new int[6*beads];
   for(int j=0;j<beads;j++){
    for(int k=0;k<4;k++)uv[4*j+k]=new Vector2(k%2,k/2);
    int q=6*j,v=4*j;tri[q]=v;tri[q+1]=tri[q+4]=v+1;tri[q+2]=tri[q+3]=v+2;tri[q+5]=v+3;
   }
   film.vertices=corners;film.uv=uv;film.triangles=tri;
  }
  bool wipe=Input.GetKeyDown(KeyCode.V);
  float spray=riding&&lift<.09f?Clamp01(Soft(rearPoint,storm)*(slip+.22f*velocity)*.12f)*(firstPerson?.21f:Clamp01(Cos(orbit*Deg2Rad))):0;
  for(int j=0;j<beads;j++){
   bool soil=j>=44;var b=bead[j];
   b.w-=dt*(soil?.029f+.088f*storm:.32f);
   if(wipe)b.w=0;
   else if(b.w<=0&&Random.value<dt*(soil?spray*.47f:storm*.84f))
    b=new Vector4(Random.Range(-1f,1f),Random.Range(-1f,1f),Random.Range(.006f,.029f)*(soil?2.3f:1),1);
   float stretch=1;
   if(!soil && b.w>0){
    float flow=.12f+.88f*SmoothStep(0,1,.5f+.5f*Sin(4*Time.time+j));
    float speed=b.z*(3+410*b.z+.13f*Abs(velocity))*flow;
    b.y-=dt*speed;
    b.x+=dt*speed*.048f*Sin(31*b.y+j);
    stretch+=Min(1.7f,speed*4);
   }
   if(!soil&&b.w>0 && detail>=2){
    b.x+=dt*Abs(velocity)*b.x*.016f;
    for(int h=j+1;h<44;h++){
     var other=bead[h];
     if(other.w<=0)continue;
     float dx=(b.x-other.x)*eye.aspect,dy=b.y-other.y,r=(b.z+other.z)*.46f;
     if(dx*dx+dy*dy>=r*r)continue;
     b.z=Min(.043f,Sqrt(b.z*b.z+other.z*other.z));
     b.w=Max(b.w,other.w);other.w=0;bead[h]=other;
    }
   }
   bead[j]=b;
   for(int k=0;k<4;k++){
    corners[4*j+k]=new Vector3(b.x+(2*(k%2)-1)*b.z/eye.aspect,b.y+(2*(k/2)-1)*b.z*stretch,0);
    tones[4*j+k]=new Color(soil?1:0,j*.017f,soil?Clamp01((1-b.w)*(1-storm)):0,Clamp01(b.w*3));
   }
  }
  film.vertices=corners;film.colors=tones;film.bounds=new Bounds(Vector3.zero,Vector3.one*3);
 }
}
