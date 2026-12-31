using UnityEngine;
using static UnityEngine.Mathf;
public static class TrailLayout {
 public const float Rail=256,River=1104;
 public static readonly float Water=Verge.Base(0,River)+.04f;
 public static readonly float RailY=Verge.Base(0,Rail)+.16f;
 public static float Branch(float z){
  float d=Min(Abs(z-River),Min(Abs(z-3860),Abs(z-5900)));
  return (z>3000?-1:1)*24*SmoothStep(0,1,InverseLerp(110,25,d));
 }
 public static bool Clear(float x,float z){
  if(Backwater.Zone(z)>=0&&Abs(x+Verge.Bend(z)-Verge.Bend(Backwater.Z(Backwater.Zone(z))))<32)return true;
  if(Abs(z-Rail)<5||Abs(z-River)<10)return true;
  float b=Branch(z);
  return b!=0&&Abs(x-b)<3.45f;
 }
 public static float Depth(float x,float z){
  int c=Backwater.Zone(z);if(c>=0&&Abs(z-Backwater.Z(c))<48&&Abs(x+Verge.Bend(z)-Verge.Bend(Backwater.Z(c)))<39)return Max(0,Backwater.Level(c)-Verge.Alt(x,z));
  if(Marsh.Course(z)>=0&&Abs(x)<10&&Abs(Repeat(z,32)-16)<14)return Max(0,RouteSurface.Level(z)-Verge.Alt(x,z));
  if(Abs(z-River)>10)return 0;
  return Max(0,Water-Verge.Alt(x,z));
 }
 static float Jump(float z,float center){
  float d=z-center;
  if(d< -7||d>6)return 0;
  return d<0?1.5f*Pow((d+7)/7,2):1.5f*(1-SmoothStep(0,1,Clamp01(d/3.8f)));
 }
 public static float Shape(float x,float z,float h){
  float r=Abs(z-Rail);
  if(r<17)return Lerp(RailY,h,SmoothStep(0,1,InverseLerp(3,17,r)));
  float b=Branch(z),side=Abs(x-b);
  if(b!=0&&side<5)h=Lerp(h,Verge.Base(0,z)+.07f,(1-SmoothStep(0,1,InverseLerp(2.6f,5,side)))*Clamp01(Abs(b)/5));
  float d=Abs(z-River);
  if(d<23){
   float baseY=Water-.22f-.56f*SmoothStep(0,1,InverseLerp(2,7,Abs(x)));
   float bank=Water+.37f;
   float bed=Lerp(baseY,bank,SmoothStep(0,1,InverseLerp(5,11,d)));
   bed=Lerp(bed,bank+.04f,1-SmoothStep(0,1,InverseLerp(2.55f,3.2f,side)));
   return Lerp(bed,h,SmoothStep(0,1,InverseLerp(12,23,d)));
  }
  if(Abs(x)<4&&z>3800&&z<6000){
   h+=(Jump(z,3840)+Jump(z,3872)+Jump(z,5896))*(1-SmoothStep(0,1,InverseLerp(2.3f,4,Abs(x))));
  }
  return h;
 }
}
