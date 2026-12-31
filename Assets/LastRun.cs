using UnityEngine;
using static UnityEngine.Mathf;

public partial class Walk {
 enum Freight { Waiting, Loaded, Lost, Lit, Broken }
 Freight freight;
 Transform battery,beacon,signal,crateMarker;
 Vector3 dropped;
 float charge,runAge,shock,score,oldVertical,oldSpeed;
 bool steady,peerLit;
 string runHint;
 static Vector3 Landing(bool end){
  float x=Verge.Bend(7760)+(end?21:-17),d=end?7780:7739;
  return new Vector3(x,Verge.Alt(x-Verge.Bend(d),d),d);
 }
 void NewRun(){
  freight=Freight.Waiting;steady=peerLit=false;charge=100;shock=runAge=score=oldSpeed=oldVertical=0;
  runHint=null;
  if(battery)battery.gameObject.SetActive(false);
  if(beacon)beacon.gameObject.SetActive(false);
  if(crateMarker)crateMarker.gameObject.SetActive(false);
  Shader.SetGlobalFloat("_RescueLit",0);
 }
 void RunProps(){
  if(battery)return;
  battery=new GameObject("Последний рейс • АКБ").transform;
  Lamp(battery,"Корпус",Vector3.zero,new Vector3(.43f,.265f,.285f),new Color(.14f,.16f,.16f));
  Lamp(battery,"Крышка",Vector3.up*.132f,new Vector3(.46f,.036f,.309f),new Color(.91f,.38f,.04f));
  for(int s=-1;s<=1;s+=2){
   Lamp(battery,"Контакт",new Vector3(.145f*s,.17f,0),new Vector3(.046f,.06f,.065f),s==1?Color.red:Color.black);
   Lamp(battery,"Стропа",new Vector3(.092f*s,.015f,0),new Vector3(.031f,.3f,.32f),Color.black);
  }
  crateMarker=new GameObject("Забрать аккумулятор").transform;
  beacon=new GameObject("Маяк").transform;
  beacon.position=Landing(true)+Vector3.right*1.35f;
  foreach(var tr in new[]{beacon,crateMarker}){
   var pole=GameObject.CreatePrimitive(PrimitiveType.Cylinder);
   Destroy(pole.GetComponent<Collider>());
   pole.transform.SetParent(tr,false);pole.transform.localPosition=Vector3.up*1.92f;
   pole.transform.localScale=new Vector3(.115f,2,.115f);
   pole.GetComponent<Renderer>().sharedMaterial=MireMat("MarshEnamel");
   var bulb=Lamp(tr,"Фонарь",Vector3.up*4,new Vector3(.48f,.64f,.48f),new Color(1,.54f,.07f));
   if(tr==beacon)signal=bulb;
   Lamp(tr,"Козырёк",Vector3.up*4.38f,new Vector3(.67f,.09f,.67f),new Color(.1f,.12f,.09f));
  }
  Shader.SetGlobalVector("_RescuePoint",signal.position);
 }
 void LoseBattery(){
  if(freight!=Freight.Loaded)return;
  dropped=pit.root.position;dropped.y=Max(Verge.Alt(dropped.x-Verge.Bend(dropped.z),dropped.z),Backwater.Level(0));
  freight=Freight.Lost;charge=Max(0,charge-(steady?6:20));steady=false;
 }
 void LastRun(float dt,bool use,bool grip){
  if(Abs(z-7760)>85||Abs(offset)>85){
   if(runHint!=null)NewRun();
   return;
  }
  RunProps();
  beacon.gameObject.SetActive(true);
  Vector3 rider=Verge.Point(offset,z);
  float near=Flat(rider-Landing(false)).magnitude;
  bool idle=!riding||Abs(velocity)<1;
  bool can=idle&&(!crash||walkingBack);
  bool running=freight==Freight.Loaded||freight==Freight.Lost;
  if(running)runAge+=dt;
  steady=freight==Freight.Loaded&&grip&&riding;
  float vertical=riding?(scm.Ready?scm.state[5]:launchY):0;
  if(freight==Freight.Loaded&&riding){
   float knock=Max(0,Abs(vertical-oldVertical)-1.12f)+Max(0,oldSpeed-Abs(velocity)-1.85f);
   float splash=Max(0,TrailLayout.Depth(offset,z)-.29f)*Max(0,Abs(velocity)-1.2f);
   float loss=knock*3+dt*(6*splash+Max(0,Abs(slide)-2)*2);
   charge=Max(0,charge-loss*(steady?.22f:1));
   shock=Max(shock,Clamp01(loss*2));
  }
  shock=MoveTowards(shock,0,dt*2);
  oldVertical=vertical;oldSpeed=Abs(velocity);
  if(running&&charge<=0)freight=Freight.Broken;
  Vector3 target=freight==Freight.Lost?dropped:Landing(freight==Freight.Loaded);
  Vector2 delta=Flat(target-rider);
  float distance=delta.magnitude;
  bool ready=distance<3.6f&&can;
  if(use&&ready){
   if((freight==Freight.Waiting&&riding)||freight==Freight.Lost){
    freight=Freight.Loaded;oldSpeed=oldVertical=0;
   }else if(freight==Freight.Loaded&&riding){
    freight=Freight.Lit;steady=false;
    score=Round(charge*10+Max(0,120-runAge)*5);
    if(!checkMode){PlayerPrefs.SetFloat("LastRun",Max(score,PlayerPrefs.GetFloat("LastRun")));PlayerPrefs.Save();}
   }
  }
  if(use&&(freight==Freight.Broken||freight==Freight.Lit)&&near<3.6f&&can){NewRun();return;}
  bool lit=freight==Freight.Lit||peerLit;
  Shader.SetGlobalFloat("_RescueLit",lit?1:0);
  signal.GetComponent<Renderer>().sharedMaterial.SetColor("_Tint",lit?new Color(1.7f,1.43f,.73f):new Color(.19f+.62f*Pow(Max(0,Sin(Time.time*4)),10),.045f,.01f));
  bool loose=freight==Freight.Waiting||freight==Freight.Lost;
  battery.gameObject.SetActive(loose||freight==Freight.Loaded&&riding);
  crateMarker.gameObject.SetActive(loose);
  if(loose){
   var p=freight==Freight.Lost?dropped:Landing(false);
   battery.SetPositionAndRotation(p+Vector3.up*.158f,Quaternion.identity);
   crateMarker.position=p-Vector3.right*.68f;
  }else if(freight==Freight.Loaded&&riding){
   battery.SetPositionAndRotation(pit.body.TransformPoint(new Vector3(0,1.04f,-.688f)),pit.body.rotation*Quaternion.Euler(0,0,shock*8*Sin(Time.time*23)));
  }
  float turn=DeltaAngle(riding?heading:yaw,Atan2(delta.x,delta.y)*Rad2Deg);
  string dir=Abs(turn)>136?"назад":Abs(turn)<19?"прямо":turn>0?"вправо":"влево";
  string nav=distance<3.6f?"остановись":$"{dir}  {distance:0} м";
  string health=$"{charge:0}%   ·   {runAge:0} с";
  switch(freight){
   case Freight.Waiting:runHint=ready&&!riding?"Сядь на байк, чтобы принять груз":ready?"J   Забрать АКБ для маяка":$"Последний рейс   ·   жёлтый фонарь   ·   {nav}";break;
   case Freight.Loaded:runHint=!riding?"АКБ у тебя   ·   вернись на байк":ready?"J   Включить маяк":$"Маяк   {nav}   ·   {health}   ·   "+(steady?"держишь АКБ":"X  придержать");break;
   case Freight.Lost:runHint=ready?"J   Подобрать аккумулятор":"Ящик выпал   ·   "+nav;break;
   case Freight.Lit:runHint=$"Маяк работает   ·   {score:0} очков   ·   рекорд {Max(score,PlayerPrefs.GetFloat("LastRun")):0}"+(near<3.6f?"   J  заново":"");break;
   case Freight.Broken:runHint="АКБ разбит   ·   "+(ready?"J  начать заново":"вернись к домику   "+nav);break;
  }
 }
}
public partial class Walk {
 System.Collections.IEnumerator FreightCheck(){
  StartSection(8);testing=true;benchGas=0;
  yield return new WaitForSecondsRealtime(.45f);
  void Position(Vector3 p){z=p.z;offset=p.x-Verge.Bend(z);velocity=0;pit.root.position=p;}
  Position(Landing(false));LastRun(.016f,true,false);
  bool load=freight==Freight.Loaded;
  Position(Verge.Point(0,7760));velocity=7;
  LastRun(.08f,false,false);float looseDamage=100-charge;
  charge=100;LastRun(.08f,false,true);float heldDamage=100-charge;
  LoseBattery();bool lost=freight==Freight.Lost;
  Position(dropped);LastRun(.016f,true,false);bool recovered=freight==Freight.Loaded;
  Position(Landing(true));LastRun(.016f,true,false);
  bool ok=load&&lost&&recovered&&looseDamage>heldDamage&&freight==Freight.Lit&&score>0;
  Debug.Log($"FREIGHT loaded {load} lost {lost} recovered {recovered} loose {looseDamage} steady {heldDamage} result {freight} score {score} pass {ok}");
  var p=Landing(true);eye.transform.position=p+new Vector3(-5,2.4f,5);eye.transform.LookAt(p+Vector3.up*2);Capture("freight");
  Application.Quit(ok?0:1);
 }
}
