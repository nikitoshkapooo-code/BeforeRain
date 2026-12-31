using UnityEngine;
using static UnityEngine.Mathf;

// Periodic moisture map shared with the wheel solver, 8 cm per texel.
public static class MudBed {
 static Texture2D map;
 public static void Bind(){
  if(!map){
   const int N=512;
   var noise=new FastNoiseLite(317);
   noise.SetFractalType(FastNoiseLite.FractalType.FBm);
   noise.SetFractalOctaves(4);noise.SetFrequency(.022f);
   var pixels=new Color32[N*N];
   for(int y=0;y<N;y++)for(int x=0;x<N;x++){
    float u=SmoothStep(0,1,x/(float)N),v=SmoothStep(0,1,y/(float)N);
    float Row(int j)=>Lerp(noise.GetNoise(x,j),noise.GetNoise(x-N,j),u);
    float n=Lerp(Row(y),Row(y-N),v);
    pixels[y*N+x]=new Color32((byte)(255*Clamp01(.5f+n*1.32f)),0,0,255);
   }
   map=new Texture2D(N,N,TextureFormat.RGBA32,true,true);
   map.SetPixels32(pixels);map.Apply();
  }
  Shader.SetGlobalTexture("_SaturationMap",map);
 }
 public static float Sample(Vector2 p,float storm){
  float x=p.x-Verge.Bend(p.y);
  if(p.y>11975&&RouteSurface.Yard(x,p.y)<14)return .28f;
  if(Abs(p.y-1104)<11)return Abs(x-24)<2.65f?.08f:Abs(x)<3?.58f:.98f;
  if(Abs(TrailLayout.Branch(p.y))>2&&Abs(x-TrailLayout.Branch(p.y))<2.7f)return .3f;
  int basin=Backwater.Zone(p.y);
  if(basin>=0){
   float d=p.y-Backwater.Z(basin),side=p.x-Verge.Bend(Backwater.Z(basin));
   if(basin==2&&Backwater.Deck(side,d)>.6f)return .12f;
   if(Abs(side)<31)return Lerp(.37f,.99f,InverseLerp(.035f,.43f,TrailLayout.Depth(x,p.y)));
  }
  int road=RouteSurface.Kind(x,p.y);
  if(road==RouteSurface.Asphalt)return .015f;
  if(road==RouteSurface.Gravel)return .28f+.08f*storm;
  int course=Marsh.Course(p.y);
  if(course>=0&&Abs(x)<8)return Lerp(.99f,.29f,Marsh.Firm(course,x,p.y));
  if(road==RouteSurface.Swamp)return .92f+.08f*PerlinNoise(p.x*.2f,p.y*.16f);
  float path=Min(Abs(Abs(x)-.81f),Verge.Trail(x,p.y)*.146f);
  float track=1-SmoothStep(0,1,InverseLerp(.16f,.48f,path));
  float n=map.GetPixelBilinear(p.x/40.96f,p.y/40.96f).r;
  return Max(Abs(x)<1.65f?.57f:0,RoadTile.Wet(p,Clamp01(.06f+.18f*storm+.13f*n+track*(.13f+.27f*storm+.53f*n)),storm));
 }
 // Longitudinal tire force peaks before the tread starts shearing the surface.
 public static float Advance(float speed,float spin,float mud,float depth,float slope,float dt,bool brake,bool grounded){
  float delta=spin-speed;
  float shear=InverseLerp(1.6f,12,Abs(delta));
  float grip=Lerp(9.8f,4.1f,mud)*(1-.28f*shear*mud);
  float drive=grounded?Clamp(delta*4,-grip,grip):0;
  float drag=.018f*speed*speed;
  if(grounded){
   drag+=.28f+mud*mud*(.48f+Min(1.6f,Abs(speed)*.22f))+Max(0,depth)*7;
   if(brake){drive=0;drag+=3.35f-1.42f*mud;}
   drive-=slope*5;
   if(!brake&&Abs(delta)>1)drive+=Sign(delta)*mud*2.7f*(1-SmoothStep(0,1,Abs(speed)/3));
  }
  return MoveTowards(speed+drive*dt,0,drag*dt);
 }
}
