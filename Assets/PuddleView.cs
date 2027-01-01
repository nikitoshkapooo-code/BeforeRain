using UnityEngine;
public partial class Walk {
 Camera mirror;
 RenderTexture reflection;
 float reflectAt,grime,dryMud;
 [Min(5)]public float dryingSeconds=90;
 void DrawWet(){
  TrailLights();Wake();
  Vector3 foot=Verge.Point(offset,z);
  float soak=Mathf.Clamp01(storm+TrailLayout.Depth(offset,z)*6);

  dryMud=Mathf.MoveTowards(dryMud,1-soak,Time.deltaTime*(soak>.1f?.24f:(1+velocity*.045f+weather.gust*.13f)/Mathf.Max(5,dryingSeconds)));
  float wash=.022f*storm+(TrailLayout.Depth(offset,z)>.1f?.09f:0);
  grime=Mathf.Max(0,grime-Time.deltaTime*wash);
  if(riding){
   float dirt=Mathf.InverseLerp(.16f,.9f,Soft(new Vector2(foot.x,z),storm));
   float fresh=Time.deltaTime*dirt*Mathf.Min(slip+velocity,15)*.013f*(lift<.08f?1:0);
   if(fresh>0)dryMud*=grime/(grime+fresh);
   grime=Mathf.Clamp01(grime+fresh);
   var f=pit.root.forward;
   Shader.SetGlobalVector("_BikeAxis",new Vector4(f.x,f.z,f.z,-f.x));
   Shader.SetGlobalVector("_BikeCenter",pit.root.position);
  }else Shader.SetGlobalVector("_BikeCenter",crash?parked:new Vector3(0,-5000,0));
  Shader.SetGlobalFloat("_Grime",grime);Shader.SetGlobalFloat("_DryMud",dryMud);
  if(!mirror){
   mirror=new GameObject("Отражение леса").AddComponent<Camera>();mirror.enabled=false;
  }
  if(!reflection||reflection.width!=MirrorWidth){
   if(reflection){mirror.targetTexture=null;reflection.Release();Destroy(reflection);}
   reflection=new RenderTexture(MirrorWidth,MirrorWidth*9/16,24,RenderTextureFormat.ARGB32);
   reflection.wrapMode=TextureWrapMode.Clamp;mirror.targetTexture=reflection;
   mirror.cullingMask=1;mirror.allowMSAA=false;mirror.allowHDR=false;
   mirror.farClipPlane=60;mirror.nearClipPlane=.05f;mirror.clearFlags=CameraClearFlags.Skybox;
  }
  if(z<785&&Mathf.Abs(offset)<7)return;
  if(Time.time<reflectAt||(weather.LastShadowFrame==Time.frameCount&&reflectAt>0&&Time.time-reflectAt<.07f))return;
  reflectAt=Time.time+((Mathf.Abs(z-1104)<25||z>=7200)?.046f:storm>.25f?.092f:.19f)*(detail==0?3f:detail==1?1.6f:detail==3?.55f:1f);
  mirror.aspect=eye.aspect;mirror.fieldOfView=eye.fieldOfView+12;
  var tr=eye.transform;var v=tr.position;v.y=2*(Mathf.Abs(z-1104)<25?TrailLayout.Water:z>=7200?RouteSurface.Level(z):foot.y)-v.y;
  mirror.transform.SetPositionAndRotation(v,Quaternion.LookRotation(Vector3.Reflect(tr.forward,Vector3.up),-Vector3.Reflect(tr.up,Vector3.up)));
  Shader.SetGlobalTexture("_PoolView",Texture2D.blackTexture);
  Shader.SetGlobalFloat("_Mirroring",1);
  try{CameraPass.Draw(mirror);}
  finally{
   Shader.SetGlobalFloat("_Mirroring",0);
   Shader.SetGlobalMatrix("_MirrorVP",mirror.projectionMatrix*mirror.worldToCameraMatrix);
   Shader.SetGlobalTexture("_PoolView",reflection);
  }
 }
}
