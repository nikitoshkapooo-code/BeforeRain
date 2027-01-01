using UnityEngine;
using static UnityEngine.Mathf;

// Moving 52 m shadow footprint. The foliage uses the same vertex deformations
// and cutouts in both camera passes. Depth values are in metres.
public sealed class Weather {
 readonly Camera sun;
 public Vector3 Direction=new Vector3(-.73f,.79f,.48f);
 RenderTexture depth;
 public int LastShadowFrame{get;private set;}=-1;
 float interval;
 public int Size=>depth.width;
 float elapsed,shadowTimer;
 public float gust {get;private set;}
 public Weather(){
  sun=new GameObject("Свет через кроны").AddComponent<Camera>();
  sun.enabled=false;sun.orthographic=true;sun.orthographicSize=26;
  sun.aspect=1;sun.nearClipPlane=.1f;sun.farClipPlane=105;
  sun.clearFlags=CameraClearFlags.SolidColor;sun.backgroundColor=Color.white;
  sun.cullingMask=1<<0;sun.allowMSAA=false;sun.allowHDR=false;
  sun.transform.rotation=Quaternion.LookRotation(new Vector3(.73f,-.79f,-.48f));
  Configure(2);
 }
 public void Configure(int level){
  int size=new[]{1024,1536,2048,4096}[level];
  interval=new[]{.16f,.12f,.079f,.033f}[level];
  if(depth&&Size==size)return;
  if(depth){sun.targetTexture=null;depth.Release();Object.Destroy(depth);}
  shadowTimer=0;
  depth=new RenderTexture(size,size,24,RenderTextureFormat.RFloat,RenderTextureReadWrite.Linear);
  depth.filterMode=FilterMode.Point;depth.wrapMode=TextureWrapMode.Clamp;
  sun.targetTexture=depth;
 }
 public void Tick(Camera eye,float dt,float storm,bool force){
  elapsed+=dt;shadowTimer-=dt;
  gust=(.78f+.52f*Sin(elapsed*1.16f)+.23f*Sin(elapsed*2.35f)+.25f*Cos(elapsed*.53f))*(1+storm*.67f);
  Shader.SetGlobalFloat("_Breeze",gust);Shader.SetGlobalFloat("_Clock",elapsed);
  if(!force&&shadowTimer>0)return;
  sun.transform.rotation=Quaternion.LookRotation(-Direction);
  LastShadowFrame=Time.frameCount;shadowTimer=interval;
  var tr=sun.transform;
  var p=eye.transform.position+eye.transform.forward*9-tr.forward*51;
  var q=Quaternion.Inverse(tr.rotation)*p;
  float snap=52f/Size;
  q.x=Round(q.x/snap)*snap;q.y=Round(q.y/snap)*snap;
  tr.position=tr.rotation*q;
  Shader.SetGlobalMatrix("_ShadeView",tr.worldToLocalMatrix);
  Shader.SetGlobalTexture("_Canopy",Texture2D.whiteTexture);
  Shader.SetGlobalFloat("_DepthOnly",1);
  try{CameraPass.Draw(sun);}finally{Shader.SetGlobalFloat("_DepthOnly",0);Shader.SetGlobalTexture("_Canopy",depth);}
 }
 public void Close(){depth.Release();}
}

// Transverse waves on a damped string with fixed endpoints.
public sealed class Span {
 const int N=32;
 readonly float[] x=new float[N+1],v=new float[N+1];
 readonly Vector3[] nodes=new Vector3[N+1];
 readonly LineRenderer line;
 readonly Vector3 start,end;
 float time,carry;
 public Span(GameObject owner,int i,Material material){
  start=TrailMarker.Pole(i);
  end=TrailMarker.Pole(i+1);
  time=i*.82f;
  var cable=new GameObject("Провод");cable.transform.parent=owner.transform;
  line=cable.AddComponent<LineRenderer>();line.sharedMaterial=material;
  line.positionCount=N+1;line.widthMultiplier=.039f;line.useWorldSpace=true;
  line.startColor=line.endColor=new Color(.065f,.052f,.06f);
  Step(0,0);
 }
 public void Step(float dt,float wind){
  const float step=1f/90;
  carry+=dt;
  while(carry>=step){
   carry-=step;time+=step;
   for(int i=1;i<N;i++){
    float force=1.13f*wind+.72f*Sin(2.05f*time-.13f*i)+.6f*Sin(3.2f*time+.27f*i);
    v[i]+=step*(480*(x[i-1]+x[i+1]-2*x[i])-1.9f*v[i]-6*x[i]*x[i]*x[i]+force);
   }
   for(int i=1;i<N;i++)x[i]+=step*v[i];
  }
  for(int i=0;i<=N;i++){
   float t=i/(float)N;
   nodes[i]=Vector3.Lerp(start,end,t)+Vector3.right*x[i]-Vector3.up*(3.74f*t*(1-t)-.38f*x[i]*x[i]);
  }
  line.SetPositions(nodes);
 }
 public float Displacement=>x[N/2];
}
