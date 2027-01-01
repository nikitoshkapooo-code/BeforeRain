using System.Collections.Generic;
using UnityEngine;
using static UnityEngine.Mathf;

partial class PitModel {
 public void Scold(float t,float walk,float talk,float point){
  float swing=Sin(t*8)*walk;
  var tilt=Quaternion.Euler(4*point,9*Sin(t*2)*talk,-3*point);
  var waist=P(0,0,0);
  Pose(8,waist,waist,tilt);
  var neck=P(0,.64f,0);
  Pose(9,neck,tilt*neck,Quaternion.Euler(10+talk*5*Sin(t*6),8*Sin(t*2),3*Cos(t*4)));
  for(int j=0;j<2;j++){
   int i=j*4;float s=j*2-1;
   var hip=P(.095f*s,-.06f,0);var knee=P(.115f*s,-.46f,0);
   var leg=Quaternion.Euler(s*swing*21,0,0);
   Pose(i,hip,hip,leg);
   Pose(i+1,knee,hip+leg*(knee-hip),leg*Quaternion.Euler(20*walk*Max(0,s*Cos(t*8)),0,0));
   var shoulder=P(.18f*s,.53f,0);var elbow=P(.236f*s,.24f,0);
   float lift=j==0?point:talk*.23f;
   var arm=tilt*Quaternion.Euler(-s*swing*17-42*lift,0,s*(6+13*lift));
   Pose(i+2,shoulder,tilt*shoulder,arm);
   Pose(i+3,elbow,tilt*shoulder+arm*(elbow-shoulder),arm*Quaternion.Euler(-7-lift*(41+17*Sin(t*5)),0,0));
  }
 }
 public void Desk(float turn,float talk,float t){
  var twist=Quaternion.Euler(7-12*turn,turn*38,0);
  var hip=P(0,.84f,-.15f);
  Pose(8,hip,hip,twist);
  var neck=P(0,1.379f,-.103f);
  Pose(9,neck,Rot(neck,hip,twist),twist*Quaternion.Euler(-4-11*turn+talk*Sin(t*9)*5,turn*38,0));
  for(int j=0;j<2;j++){
   int i=j*4;float s=j*2-1;
   var thigh=P(s*.14f,.825f,-.155f);var knee=P(s*.206f,.603f,.11f);
   var leg=Quaternion.Euler(-35,0,0);
   Pose(i,thigh,thigh,leg);
   Pose(i+1,knee,Rot(knee,thigh,leg),Quaternion.Euler(22,0,0));
   var shoulder=P(s*.166f,1.292f,-.068f);var elbow=P(s*.326f,1.074f,-.024f);
   var arm=twist*Quaternion.Euler(-13-12*talk,0,-13*s);
   var start=Rot(shoulder,hip,twist);
   Pose(i+2,shoulder,start,arm);
   Pose(i+3,elbow,start+arm*(elbow-shoulder),twist*Quaternion.Euler(-16-38*talk+Sin(t*12)*2,0,0));
  }
 }
}
public partial class Walk {
 Transform room,doorLeaf,seatRig,hamlet;
 PitModel mother,son;
 Texture2D listing;
 bool prologue;
 float storyTime,departure;
 static readonly float[] cuts={0,2,5.4f,8,11.4f,14.4f,18.3f,22,23.5f,28,30.5f,34,38};
 static readonly string[] lines={"","Заебал! Когда работу найдёшь?","Когда мне внучков родишь?","Вон уже наш сосед, как его там… Джордж Флойд,","уже и дом свой в Ижевске имеет, и первенцу уже год!","А ты, блядь, что?! На компуктере своём играешь постоянно!","Мама, я киберспортсмен, ты не понимаешь! Я буду как Денди!","Как Дебилди!","Ладно, я ща заработаю деньги, отстань от меня!","","","Всё, мама, пока! Я на бизнес-встречу в Нылгу!"};
 int Beat(){int k=0;while(k<lines.Length-1&&storyTime>=cuts[k+1])k++;return k;}
 void MakeRoom(){
  room=new GameObject("Мельниково • комната").transform;room.position=Vector3.up*500;
  var mat=new Material(Resources.Load<Shader>("RoomLight"));
  var b=new Assembly();
  void Box(float x,float y,float z,float w,float h,float d,int c)=>b.Box(x,y,z,w,h,d,c);
  int oak=0x663724,wood=0x9a6542,dark=0x171723;
  Box(0,-.06f,0,7,.12f,9,oak);
  Box(0,3.05f,0,7,.1f,9,0xcac0aa);
  Box(0,1.5f,1.7f,7,3,.1f,0x646d65);
  Box(3,1.5f,0,.1f,3,8,0x646d65);
  Box(-3,1.5f,0,.1f,3,8,0x726865);
  Box(.94f,1.5f,-2.36f,4.52f,3,.1f,0x847466);
  Box(-2.78f,1.5f,-2.36f,.84f,3,.1f,0x847466);
  Box(-1.84f,2.59f,-2.36f,1.05f,.82f,.1f,0x847466);
  Box(-1.8f,1.5f,-4,4,3,.1f,0xc2986a);
  for(int i=0;i<31;i++)Box(-3+i*.2f,1.5f,1.64f,.021f,3,.01f,0x525851);
  for(int i=0;i<2;i++)Box(-2.39f+i*1.1f,1.1f,-2.29f,.08f,2.2f,.15f,wood);
  Box(-1.84f,2.2f,-2.29f,1.18f,.09f,.15f,wood);
  Box(.2f,.71f,.79f,2.65f,.075f,.95f,wood);
  for(int i=-1;i<=1;i+=2)Box(.2f+i*1.19f,.35f,.83f,.09f,.7f,.78f,oak);
  Box(0,.82f,1.08f,.095f,.2f,.1f,dark);
  Box(0,1.17f,1.06f,1.06f,.625f,.072f,dark);
  Box(0,1.17f,1.018f,1,.5625f,.01f,0x4281be);
  for(int n=0;n<11;n++){
   Box(-.43f+n*.083f,1.15f+Sin(n*.6f)*.09f,1.007f,.074f,.06f,.006f,0x205684);
   Box(-.43f+n*.083f,.968f,1.007f,.059f,.041f,.006f,n%2==0?0xc68a32:0x5db383);
  }
  Box(0,.765f,.48f,.55f,.03f,.185f,dark);
  for(int i=0;i<13;i++)for(int j=0;j<4;j++)Box(-.24f+i*.04f,.786f,.42f+.04f*j,.033f,.014f,.032f,0x565466);
  Box(.34f,.78f,.48f,.08f,.05f,.125f,0x333448);
  Box(.94f,1.03f,.91f,.3f,.57f,.55f,dark);
  for(int i=0;i<12;i++)Box(.94f,.84f+i*.033f,.626f,.23f,.011f,.02f,0x367382);
  Box(-.76f,.84f,.69f,.13f,.19f,.13f,0xe5d3b0);
  Box(-2.66f,.3f,.32f,.65f,.6f,2.3f,oak);
  Box(-2.64f,.63f,.32f,.73f,.18f,2.3f,0x49657a);
  Box(-2.64f,.78f,1.1f,.68f,.17f,.43f,0xdfd6bf);
  Box(-.14f,.012f,-.84f,2.5f,.02f,2,0x7d3434);
  for(int i=-1;i<=1;i+=2)Box(-.14f+i*1.15f,.026f,-.84f,.045f,.01f,2,0xca9562);
  Box(.36f,1.68f,-2.28f,1.52f,1.16f,.06f,oak);
  Box(.36f,1.68f,-2.24f,1.45f,1.09f,.04f,0x8db7dd);
  Box(.36f,1.68f,-2.2f,.055f,1.12f,.06f,oak);
  for(int i=0;i<10;i++)Box(-.23f+i*.13f,.54f,-2.21f,.1f,.71f,.16f,0xc6beb1);
  b.Build("Комната и компьютер",mat,room);
  Box(.51f,1.08f,0,1.02f,2.16f,.06f,oak);
  Box(.88f,1,.065f,.13f,.045f,.08f,0xd8ad52);
  doorLeaf=b.Build("Дверь",mat,room);doorLeaf.localPosition=new Vector3(-2.35f,0,-2.28f);
  Box(0,.435f,-.13f,.53f,.09f,.49f,dark);Box(0,.76f,-.39f,.52f,.68f,.085f,dark);
  Box(0,.21f,-.13f,.09f,.42f,.09f,dark);Box(0,.054f,-.13f,.53f,.07f,.53f,dark);
  seatRig=b.Build("Кресло",mat,room);
  son=new PitModel("Son");son.root.SetParent(seatRig,false);son.root.localPosition=Vector3.down*.266f;
  mother=new PitModel("Mother");mother.root.SetParent(room,false);mother.root.localScale=Vector3.one*.91f;
  listing=Resources.Load<Texture2D>("Listing");
 }
 void PlayOpening(){
  if(!room)MakeRoom();
  room.gameObject.SetActive(true);prologue=true;storyTime=0;options=false;
  eye.fieldOfView=49;OpeningPose();
 }
 static float Ease(float a,float b,float t)=>SmoothStep(0,1,InverseLerp(a,b,t));
 void OpeningPose(){
  float t=storyTime;
  float walk=Ease(.55f,3.3f,t);
  doorLeaf.localRotation=Quaternion.Euler(0,-92*Ease(.1f,1,t),0);
  mother.root.localPosition=Vector3.Lerp(new Vector3(-1.74f,.87f,-3.22f),new Vector3(-1.2f,.87f,-.98f),walk)+Vector3.up*(.025f*Abs(Sin(t*8))*Sin(PI*walk));
  mother.root.localRotation=Quaternion.Euler(0,9+46*walk,0);
  bool angry=Beat()==7||t<18.3f;
  mother.Scold(t,Sin(PI*walk),angry?1:0,angry?Ease(2,3,t)*(.69f+.3f*Sin(t*3)):0);
  float turn=Ease(3.2f,4.2f,t)-Ease(25.5f,26.4f,t)+Ease(33.8f,34.8f,t);
  seatRig.localRotation=Quaternion.Euler(0,-168*turn,0);
  son.Desk(turn,Beat()==6||Beat()==8||Beat()==11?.85f:0,t);
  Vector3 cam=new(1.92f,1.49f,.31f),aim=new(-.64f,1.18f,-.44f);
  if(t>5.4f&&t<14.4f||Beat()==7){cam=new(.25f,1.53f,-.41f);aim=new(-1.2f,1.41f,-.98f);}
  if(Beat()==6||Beat()==8||t>=34){cam=new(-1.03f,1.41f,-1.23f);aim=new(0,1.16f,0);}
  if(t>=26.4f&&t<34){
   float q=Ease(26.4f,27.85f,t);
   cam=Vector3.Lerp(new(.77f,1.56f,-.53f),new(0,1.17f,.23f),q);
   aim=Vector3.Lerp(new(.11f,1.12f,1.02f),new(0,1.17f,1.02f),q);
  }else cam.x+=Sin(t*.7f)*.045f;
  eye.transform.position=room.position+cam;eye.transform.LookAt(room.position+aim);
 }
 void OpeningTick(){
  storyTime+=Time.unscaledDeltaTime;
  if(Input.GetKeyDown(KeyCode.Return)||Input.GetMouseButtonDown(0))storyTime=cuts[Beat()+1];
  if(Input.GetKeyDown(KeyCode.Escape)||storyTime>=38){
   prologue=false;room.gameObject.SetActive(false);eye.fieldOfView=64;
   Begin(0,checkMode);offset=5.75f;Mount(true);departure=7;
   return;
  }
  OpeningPose();
 }
 void OpeningGUI(float w,float h){
  void RectFill(float x,float y,float a,float b,Color c){GUI.color=c;GUI.DrawTexture(new Rect(x,y,a,b),Texture2D.whiteTexture);GUI.color=Color.white;}
  void Say(string text,float x,float y,int size,Color c,float width=1000){
   var st=new GUIStyle(GUI.skin.label){font=font,fontSize=size,wordWrap=true};
   st.normal.textColor=c;GUI.Label(new Rect(x,y,width,94),text,st);
  }
  var ink=new Color(.06f,.08f,.13f);var amber=new Color(1,.74f,.31f);
  if(!prologue){
   Say("МЕЛЬНИКОВО    →    НЫЛГА     /     12 КМ",w/2-215,86,22,amber);
   Say("W  •  выехать на встречу",w/2-140,119,19,Color.white);return;
  }
  int k=Beat();
  if(k==9||k==10){
   var old=GUI.matrix;float scale=h*.77f/540;
   GUI.matrix=old*Matrix4x4.TRS(new Vector3(w*.5f-480*scale,h*.5f-270*scale,0),Quaternion.identity,Vector3.one*scale);
   RectFill(0,0,960,540,Color.white);
   Say("Авито",36,19,34,ink);Say("Мои объявления     /     Мельниково",202,30,18,ink);
   RectFill(35,83,886,2,Color.gray);
   GUI.DrawTexture(new Rect(36,113,480,270),listing);
   Say("Питбайк 125 кубов",550,112,30,ink);
   Say("Мельниково  •  с пробегом",550,162,20,Color.gray);
   Say("Цена договорная",550,213,24,ink);
   bool sent=storyTime>=29.6f;
   RectFill(550,299,360,61,sent?new Color(.06f,.58f,.33f):new Color(.02f,.47f,.92f));
   Say(sent?"Объявление опубликовано":"Опубликовать",571,312,22,Color.white);
   if(!sent){float q=Ease(28,29.52f,storyTime);Say("▶",355+327*q,402-68*q,30,ink);}
   if(k==10){
    float y=445-36*Ease(30.5f,30.85f,storyTime);
    RectFill(36,y,887,103,new Color(.87f,.93f,1));
    Say("Покупатель   •   Нылга",56,y+8,19,new Color(.04f,.31f,.68f));
    Say("Заберу сегодня. Я в Нылге, у мастерской. Сам пригонишь?",56,y+43,24,ink);
   }
   GUI.matrix=old;
  }
  RectFill(0,0,w,48,ink);Say("МЕЛЬНИКОВО     /     ДО ГРОЗЫ",32,10,17,amber);
  Say("Enter  дальше       Esc  пропустить",w-346,10,17,Color.white);
  if(lines[k].Length>0){
   RectFill(0,h-131,w,131,new Color(.023f,.026f,.047f,.94f));
   Say(k==6||k==8||k==11?"СЫН":"МАМА",w/2-521,h-119,18,amber);
   Say(lines[k],w/2-521,h-87,27,Color.white,1050);
  }
 }
 readonly Mesh[] cottages=new Mesh[37];
 readonly Material[] siding=new Material[37];
 void VillagePart(int type,Vector3 center,float angle,Vector3 size,Transform container=null){
  if(!cottages[type]){
   string file=type switch{0=>"IzbaA",1=>"IzbaB",3=>"IzbaC",4=>"IzbaD",_=>"Dacha"+type};
   using var r=new System.IO.BinaryReader(new System.IO.MemoryStream(Resources.Load<TextAsset>(file).bytes));
   int n=r.ReadInt32();var ids=new int[r.ReadInt32()];
   var pos=new Vector3[n];var norm=new Vector3[n];var uv=new Vector2[n];
   Vector3 V()=>new(r.ReadSingle(),r.ReadSingle(),r.ReadSingle());
   for(int i=0;i<n;i++){pos[i]=V();norm[i]=V();uv[i]=new Vector2(r.ReadSingle(),r.ReadSingle());}
   for(int i=0;i<ids.Length;i++)ids[i]=r.ReadInt32();
   cottages[type]=new Mesh{name=file,vertices=pos,normals=norm,uv=uv,triangles=ids};
   cottages[type].UploadMeshData(true);
   siding[type]=new Material(Resources.Load<Shader>("Timber")){mainTexture=Resources.Load<Texture2D>(file)};
  }
  var g=new GameObject(type==5?"Штакетник":"Изба "+type);
  g.transform.SetParent(container?container:hamlet,false);g.transform.localScale=size;
  g.transform.SetPositionAndRotation(center,Quaternion.Euler(0,angle,0));
  g.AddComponent<MeshFilter>().sharedMesh=cottages[type];
  g.AddComponent<MeshRenderer>().sharedMaterial=siding[type];
 }
 static readonly int[] plan={1,0,3,4,0,1,4,3,1,0,3,1,4,0};
 public static void VillageLots(int section,List<Vector3> trunks,Walk scene){
  if(section>4)return;
  for(int j=0;j<plan.Length;j++){
   int s=j%2==0?-1:1;
   float d=9+20*(j/2)+4*s;
   if(scene==null&&FloorToInt(d/32)!=section)continue;
   float lateral=s*(15.9f+Sin(j*4)*1.25f);
   float angle=Atan((Verge.Bend(d+5)-Verge.Bend(d-5))/10)*Rad2Deg-90*s+Sin(j)*6;
   var pos=Verge.Point(lateral,d)-Vector3.up*.21f;
   var rot=Quaternion.Euler(0,angle,0);
   float width=8.6f+Cos(j*5)*.8f;
   if(scene!=null){
    int model=plan[j];
    scene.VillagePart(model,pos,angle+(model==3?90:0),new Vector3(width,(model==3?5.15f:6.25f)+Sin(j)*.38f,7.15f));
    if(j%3==2){
     var shed=pos+rot*new Vector3(6.7f,0,-1);
     shed.y=Verge.Alt(shed.x-Verge.Bend(shed.z),shed.z)-.23f;
     scene.VillagePart(2,shed,angle+10,new Vector3(4,3.3f,4.1f));
    }
   }
   if(scene==null&&j%3==2){
    var shed=pos+rot*new Vector3(6.7f,0,-1);
    trunks.Add(new Vector3(shed.x,1.79f,shed.z));
   }
   if(scene==null)for(int a=-2;a<=2;a++)for(int b=-2;b<=2;b++){
    if(Abs(a)<2&&Abs(b)<2)continue;
    var p=pos+rot*new Vector3(a*width*.175f,0,b*1.14f);
    trunks.Add(new Vector3(p.x,.87f,p.z));
   }
   for(int a=-2;a<=2;a++){
    if(a==-1||j%3==2)continue;
    var p=pos+rot*new Vector3(a*2.35f,0,5.1f);
    if(Abs(p.x-Verge.Bend(p.z))<9.3f)continue;
    p.y=Verge.Alt(p.x-Verge.Bend(p.z),p.z)-.15f;
    if(scene!=null)scene.VillagePart(5,p,angle,new Vector3(2.41f,1.2f,.2f));
    else for(int k=-1;k<=1;k++){
     var q=p+rot*Vector3.right*(.79f*k);trunks.Add(new Vector3(q.x,.23f,q.z));
    }
   }
  }
 }
 void Village(){
  if(hamlet){if(hamlet.gameObject.activeSelf!=(z<290))hamlet.gameObject.SetActive(z<290);return;}
  if(z>270)return;
  hamlet=new GameObject("Мельниково").transform;VillageLots(0,null,this);
 }
 System.Collections.IEnumerator OpeningCheck(){
  PlayOpening();
  foreach(int t in new[]{4,9,21,29,32,36}){
   storyTime=t;OpeningPose();yield return new WaitForEndOfFrame();Capture("intro"+t);
  }
  storyTime=38;OpeningTick();testing=true;benchGas=1;
  yield return new WaitForSeconds(1);Capture("depart");
  for(int j=0;j<6;j++){
   float d=9+20*(j/2)+(j%2==0?-4:4);
   var p=Verge.Point((j%2==0?-1:1)*5,d-3)+Vector3.up*1.62f;
   eye.transform.position=p;eye.transform.LookAt(Verge.Point((j%2==0?-1:1)*16,d)+Vector3.up*2.7f);
   Capture("lot"+j);
  }
  Debug.Log("TEST exit "+riding+" speed "+velocity);Debug.Log("DONE");Application.Quit();
 }
}
