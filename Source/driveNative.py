p='Assets/ChronoGround.cs'
s=open(p).read();s=s[:s.index(' public void Dispose()')]
s+="""
 [DllImport("RainSCM")] static extern IntPtr bike_create(float x,float z,float height,float yaw);
 [DllImport("RainSCM")] static extern void bike_destroy(IntPtr handle);
 [DllImport("RainSCM")] static extern void bike_bump(IntPtr handle,float x,float y,float penetration);
 [DllImport("RainSCM")] static extern int bike_run(IntPtr handle,IntPtr terrain,float dt,float[] input,[Out] Node[] nodes,int count,[Out] float[] state);
 IntPtr bike;
 readonly float[] input=new float[10];
 public readonly float[] state=new float[25];
 public void Reset(){if(bike!=IntPtr.Zero)bike_destroy(bike);bike=IntPtr.Zero;}
 public void Dispose(){Reset();if(Ready){mud_destroy(rig);rig=IntPtr.Zero;}}
 public void Bump(Vector2 n,float d)=>bike_bump(bike,n.x,n.y,d);
 static float Height(float x,float z)=>Verge.Alt(x-Verge.Bend(z),z);
 public bool Run(SoftEarth earth,Vector2 p,float yaw,float gas,float turn,float wet,bool brake,float h){
  if(bike==IntPtr.Zero){
   bike=bike_create(p.x,p.y,Height(p.x,p.y),yaw);
   if(bike==IntPtr.Zero){Dispose();return false;}
   for(int i=0;i<2;i++){
    float d=i==0?.59f:-.59f;
    state[21+i*2]=p.x+Mathf.Sin(yaw)*d;state[22+i*2]=p.y+Mathf.Cos(yaw)*d;
   }
  }
  input[0]=gas;input[1]=turn;input[2]=wet;input[3]=brake?1:0;
  for(int i=0;i<2;i++){
   float x=state[21+2*i],z=state[22+2*i];
   input[4+i]=Height(x,z);
   input[6+i*2]=(Height(x+.13f,z)-Height(x-.13f,z))/.26f;
   input[7+i*2]=(Height(x,z+.13f)-Height(x,z-.13f))/.26f;
  }
  int n=bike_run(bike,rig,h,input,nodes,nodes.Length,state);
  if(n<0||!float.IsFinite(state[0]+state[1]+state[2]+state[6]+state[8])){Dispose();Debug.LogError("Chrono bike failed");return false;}
  cells+=n;pull=state[20];load=state[17];burial=Mathf.Max(0,state[19]);
  for(int i=0;i<n;i++)earth.FromSCM(nodes[i].x,nodes[i].z,nodes[i].level);
  return true;
 }
}
"""
s='\n'.join(l for l in s.splitlines() if not 'extern int mud_step' in l and not 'readonly float[] force=' in l)
open(p,'w').write(s)
p='Assets/PitRide.cs'
s=open(p).read().replace('  if(on){lift=', '  scm?.Reset();debt=0;\n  if(on){lift=')
a=s.index('   if(scm.Ready&&lift');b=s.index('   heading+=',a);s=s[:a]+s[b:]
a=s.index('   if(scm.Ready&&lift');b=s.index('   slide=',a);s=s[:a]+s[b:]
s=s.replace('  int steps=','  float mud=Soft(p,storm);\n  if(scm.Ready){PhysicalRide(dt,p,gas,turn,brake,ref mud);}else{\n  int steps=').replace('  float mud=Soft(p,storm);\n  for','  for')
s=s.replace('  camYaw=LerpAngle','  }\n  var rigRoot=pit.root;\n  camYaw=LerpAngle')
s=s[:s.index('  var rigRoot')]+s[s.index('  var rigRoot'):].replace('root.forward','rigRoot.forward').replace('root.right','rigRoot.right')
s=s.replace('  motor.pitch=.53f+.105f*Max(spin,velocity);motor.volume=.13f+gas*.2f;', '  motor.pitch=.53f+.105f*Max(Abs(spin),velocity);motor.volume=.13f+Abs(gas)*.2f;')
open(p,'w').write(s)
p='Assets/Walk.cs'
s=open(p).read().replace('   if(showInfo)Text','   if(showInfo&&riding&&scm.Ready)Text($"Вилка {scm.state[12]*100:+0.0;-0.0;0} см    Задняя {scm.state[13]*100:+0.0;-0.0;0} см    Снос {Abs(slide):0.0} м/с",34,h-122,17,cream);\n   if(showInfo)Text')
s=s.replace('  testTurn=1;', '  testTurn=1;').replace('  Debug.Log("REMOUNT','  Debug.Log($"BIKE stroke {minFront} {maxFront} rear {minRear} {maxRear} drift {maxSlide}");\n  Debug.Log("REMOUNT')
open(p,'w').write(s)
