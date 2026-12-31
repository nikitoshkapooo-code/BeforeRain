using UnityEngine;
using System;
using System.Runtime.InteropServices;

// Chrono uses world XY for the horizontal plane. The local terrain datum
// is the undeformed Verge height; the native solver returns offsets in metres.
sealed class ChronoGround : IDisposable {
 [StructLayout(LayoutKind.Sequential)] struct Node { public int x,z; public float level; }
 [DllImport("RainSCM")] static extern IntPtr mud_create();
 [DllImport("RainSCM")] static extern void mud_destroy(IntPtr handle);
 readonly Node[] nodes=new Node[2048];
 IntPtr rig;
 public bool Ready=>rig!=IntPtr.Zero;
 public float pull,load,burial;
 public int cells;
 public ChronoGround(){
#if UNITY_STANDALONE_OSX || UNITY_EDITOR_OSX
  if(Array.IndexOf(Environment.GetCommandLineArgs(),"-portable")>=0)return;
  try{
   if(RuntimeInformation.ProcessArchitecture!=Architecture.Arm64)return;
   rig=mud_create();
   Debug.Log("SCM arm64 active="+Ready);
  }catch(Exception e){Debug.LogWarning(e.Message);}
#endif
 }

 [DllImport("RainSCM")] static extern IntPtr bike_create(float x,float z,float height,float yaw);
 [DllImport("RainSCM")] static extern void bike_destroy(IntPtr handle);
 [DllImport("RainSCM")] static extern void bike_bump(IntPtr handle,float x,float y,float penetration);
 [DllImport("RainSCM")] static extern int bike_run(IntPtr handle,IntPtr terrain,float dt,float[] input,[Out] Node[] nodes,int count,[Out] float[] state);
 IntPtr bike;
 readonly float[] input=new float[10];
 public readonly float[] state=new float[25];
 public void Reset(){if(bike!=IntPtr.Zero)bike_destroy(bike);bike=IntPtr.Zero;}
 public void Dispose(){Reset();if(Ready){mud_destroy(rig);rig=IntPtr.Zero;}}
 [DllImport("RainSCM")] static extern void bike_contact(IntPtr bike,float x,float y,float vx,float vy);
 public void Contact(Vector2 dp,Vector2 dv){if(bike!=IntPtr.Zero)bike_contact(bike,dp.x,dp.y,dv.x,dv.y);}
 public void Bump(Vector2 n,float d)=>bike_bump(bike,n.x,n.y,d);
 static float Height(float x,float z)=>Verge.Alt(x-Verge.Bend(z),z);
 public bool Run(SoftEarth earth,Vector2 p,float yaw,float gas,float turn,float wet,bool brake,bool wheelie,bool frontBrake,int rider,float h){
  if(bike==IntPtr.Zero){
   bike=bike_create(p.x,p.y,Height(p.x,p.y),yaw);
   if(bike==IntPtr.Zero){Dispose();return false;}
   for(int i=0;i<2;i++){
    float d=i==0?.59f:-.59f;
    state[21+i*2]=p.x+Mathf.Sin(yaw)*d;state[22+i*2]=p.y+Mathf.Cos(yaw)*d;
   }
  }
  input[0]=gas;input[1]=turn;input[2]=wet;int road=RouteSurface.Kind(p.x-Verge.Bend(p.y),p.y);
  if(Mathf.Abs(p.y-1104)<13&&Mathf.Abs(p.x-Verge.Bend(p.y)-24)<2.65f)road=8;
  if(Mathf.Abs(p.x-Verge.Bend(p.y))<3.2f&&Mathf.Min(Mathf.Abs(p.y-3840),Mathf.Min(Mathf.Abs(p.y-3872),Mathf.Abs(p.y-5896)))<8)road=8;
  input[3]=rider|(brake?1:wheelie?2:0)|(frontBrake?4:0)|(road&24);
  for(int i=0;i<2;i++){
   float x=state[21+2*i],z=state[22+2*i];
   input[4+i]=Height(x,z);
   input[6+i*2]=(Height(x+.13f,z)-Height(x-.13f,z))/.26f;
   input[7+i*2]=(Height(x,z+.13f)-Height(x,z-.13f))/.26f;
   // SCM already resolves vertical sink. Add only the lateral rut gradient.
   if(road!=8&&road!=16){
    var axle=new Vector2(Mathf.Cos(yaw),-Mathf.Sin(yaw));
    var hub=new Vector2(x,z);
    float slope=Mathf.Clamp((earth.Depth(hub-axle*.086f)-earth.Depth(hub+axle*.086f))/.172f,-.29f,.29f);
    input[6+i*2]+=slope*axle.x*.61f;
    input[7+i*2]+=slope*axle.y*.61f;
   }
  }
  int n=bike_run(bike,rig,h,input,nodes,nodes.Length,state);
  if(n<0||!float.IsFinite(state[0]+state[1]+state[2]+state[6]+state[8])){Dispose();Debug.LogError("Chrono bike failed");return false;}
  cells+=n;pull=state[20];load=state[17];burial=Mathf.Max(0,state[19]);
  if(road!=RouteSurface.Gravel)for(int i=0;i<n;i++)earth.FromSCM(nodes[i].x,nodes[i].z,nodes[i].level);
  return true;
 }
}