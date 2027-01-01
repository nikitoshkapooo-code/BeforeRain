using UnityEngine;
using static UnityEngine.Mathf;
public partial class Walk {
 [Range(0,2)]public float crossWind=1;
 float gustN;
 class Car {
  public Transform root;
  public AudioSource pass;
  AudioClip dry,wet;
  float previous=1000;
  bool played;
  public void Sound(Vector3 ear,float rain,float dt){
   float dist=Vector3.Distance(root.position,ear);
   float closing=(previous-dist)/Max(.001f,dt);previous=dist;
   if(dist>70)played=false;
   if(!played&&root.gameObject.activeSelf&&closing>3&&speed>2&&dist<Min(58,closing*1.63f+1)){
    pass.clip=rain>.4f?wet:dry;
    pass.time=Max(0,1.63f-dist/closing);
    pass.Play();played=true;
   }
   pass.volume=.68f*Clamp01(speed/9)*Clamp01(1-dist/65);
  }
  public float at,lane,sign,speed,cruise,spin;
  public Car(string model,float start,float side,float desired,Material paint){
   root=new GameObject(model).transform;at=start;lane=side;sign=Sign(side);speed=cruise=desired;
   paint=new Material(paint){mainTexture=Resources.Load<Texture2D>(model+"Paint")};
   pass=root.gameObject.AddComponent<AudioSource>();pass.playOnAwake=false;
   pass.spatialBlend=.93f;pass.dopplerLevel=0;pass.minDistance=5;pass.maxDistance=70;
   pass.rolloffMode=AudioRolloffMode.Linear;
   dry=Resources.Load<AudioClip>(side>0?"PassNear":"PassDry");wet=Resources.Load<AudioClip>("PassWet");
   using var r=new System.IO.BinaryReader(new System.IO.MemoryStream(Resources.Load<TextAsset>(model).bytes));
   Vector3 Read()=>new Vector3(r.ReadSingle(),r.ReadSingle(),r.ReadSingle());
   for(int j=0;j<5;j++){
    var t=new GameObject(j==0?"Кузов":"Колесо").transform;
    t.SetParent(root,false);t.localPosition=Read();
    int count=r.ReadInt32(),n=r.ReadInt32();
    var v=new Vector3[count];var norm=new Vector3[count];var uv=new Vector2[count];var tri=new int[n];
    for(int k=0;k<count;k++)v[k]=Read();
    for(int k=0;k<count;k++)norm[k]=Read();
    for(int k=0;k<count;k++)uv[k]=new Vector2(r.ReadSingle(),r.ReadSingle());
    for(int k=0;k<n;k++)tri[k]=r.ReadInt32();
    var mesh=new Mesh{vertices=v,normals=norm,uv=uv,triangles=tri};
    t.gameObject.AddComponent<MeshFilter>().sharedMesh=mesh;
    t.gameObject.AddComponent<MeshRenderer>().sharedMaterial=paint;
   }
  }
  Vector3 Path(float d)=>Verge.Point(RouteSurface.Lane(lane,d),d);
  public void Step(float dt,float riderZ,float riderX,bool stop){
   float gap=(riderZ-at)*sign;
   float space=gap>=0&&Abs(riderX-RouteSurface.Lane(lane,riderZ))<1.9f?Max(0,gap-4):1000;
   float rail=(256-at)*sign;
   if(stop&&rail>=8)space=Min(space,rail-8);
   speed=MoveTowards(speed,Min(cruise,Sqrt(10*space)),dt*(space<28?7:3));
   float ds=Min(speed*dt,space);at+=sign*ds/RouteSurface.Scale(at);spin=Repeat(spin+ds*175,360);
   if(at>973||at< -18)at=sign>0?-17:972;
   root.gameObject.SetActive(Abs(at-riderZ)<155&&at<970);
   if(!root.gameObject.activeSelf)return;
   var pos=Path(at);
   var forward=Path(at+1)-Path(at-1);
   root.SetPositionAndRotation(pos,Quaternion.LookRotation(forward*sign));
   for(int i=1;i<=4;i++)root.GetChild(i).localRotation=Quaternion.Euler(spin,0,0);
  }
 }
 Car[] cars;
 readonly Vector4[] trafficLamps=new Vector4[4];
 void Highway(float dt){
  float t=Time.time;
  gustN=Clamp(crossWind*windStrength*weather.gust*(14+21*storm)*(Sin(.73f*t)+.38f*Sin(1.63f*t)),-127,127);
  if(z>950&&cars==null)return;
  if(cars==null){
   var paint=new Material(Resources.Load<Shader>("Traffic"));
   cars=new[]{new Car("sedan",45,-1.85f,14,paint),new Car("hatch",155,-5.45f,12,paint),new Car("suv",15,5.45f,15,paint),new Car("classic",480,1.85f,16,paint)};
  }
  for(int j=0;j<cars.Length;j++){
   var car=cars[j];car.Step(dt,z,offset,closed);car.Sound(eye.transform.position,storm,dt);
   var p=car.root.position;var f=car.root.forward;
   if(storm>.18f&&car.root.gameObject.activeSelf&&Abs(car.at-z)<52)WaterFan(p-f*1.36f,car.root,car.speed,dt*138*storm,true);
   trafficLamps[j]=car.root.gameObject.activeSelf?new Vector4(p.x,p.z,f.x,f.z):new Vector4(10000,10000,0,1);
  }
  Shader.SetGlobalVectorArray("_Cars",trafficLamps);
 }
 void CarContact(ref Vector2 p){
  if(cars==null||p.y>971)return;
  foreach(var car in cars){
   if(!car.root.gameObject.activeSelf||Abs(car.at-p.y)>4)continue;
   var q=car.root.InverseTransformPoint(new Vector3(p.x,scm.state[2],p.y));
   if(q.y>2.45f||Abs(q.x)>1.28f||Abs(q.z)>2.95f)continue;
   var local=1.28f-Abs(q.x)<2.95f-Abs(q.z)?Vector3.right*Sign(q.x)*(1.28f-Abs(q.x)):Vector3.forward*Sign(q.z)*(2.95f-Abs(q.z));
   var delta=car.root.TransformDirection(local);var push=new Vector2(delta.x,delta.z);
   if(push.sqrMagnitude<.000001f)continue;
   if((momentum-Axis(car.root.eulerAngles.y)*car.speed).magnitude>5)hit=true;
   scm.Bump(push.normalized,push.magnitude);p+=push;
  }
 }
 System.Collections.IEnumerator HighwayTest(){
  Begin(4,true);Mount(true);testing=true;benchGas=0;hour=10;
  yield return new WaitForSeconds(1.8f);Capture("traffic");Debug.Log($"TEST pass {cars[0].pass.isPlaying}");
  Debug.Log($"TEST cars {cars.Length} oncoming {cars[0].at} chrono {scm.Ready}");
  yield return new WaitForSeconds(.65f);Capture("closeCar");
  cars[0].at=22;hour=0;grime=.9f;dryMud=.7f;yield return new WaitForSeconds(.4f);Capture("beams");
  Debug.Log($"TEST dry {dryMud} gust {gustN}");
  float before=dryMud;rainOverride=1;yield return new WaitForSeconds(.65f);
  Debug.Log($"TEST rainfall dry {before} -> {dryMud} grime {grime}");
  rainOverride=-1;benchGas=1;yield return new WaitForSeconds(3);
  Debug.Log($"TEST speed {velocity} slide {slide} hit {hit}");
  Debug.Log("DONE");Application.Quit();
 }
}
