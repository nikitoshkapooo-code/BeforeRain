using UnityEngine;
using System.Net;
using System.Net.Sockets;
using System.Net.NetworkInformation;
using System.IO;
using static UnityEngine.Mathf;
public partial class Walk {
 const int ridePort=31712;
 UdpClient link;
 IPEndPoint other;
 PitModel companion;
 bool lobby,hosting,seen,oldBackground;
 string address="192.168.",pin="",notice="",localIP="";
 int secret,serial,received=-1,remoteDone,peerMode;
 float lastPacket,nextSend,peerSpeed,peerStand,peerHour;
 Vector3 targetPos;
 Quaternion targetRot;
 bool Online=>seen&&Time.realtimeSinceStartup-lastPacket<4;
 static bool Local(IPAddress ip){
  byte[] a=ip.GetAddressBytes();
  return a.Length==4&&(a[0]==10||a[0]==127||a[0]==192&&a[1]==168||a[0]==172&&a[1]>=16&&a[1]<32);
 }
 string Addresses(){
  string value="";
  foreach(var n in NetworkInterface.GetAllNetworkInterfaces())if(n.OperationalStatus==OperationalStatus.Up)
   foreach(var a in n.GetIPProperties().UnicastAddresses)if(Local(a.Address)&&!IPAddress.IsLoopback(a.Address))value+=a.Address+"   ";
  return value;
 }
 void Disconnect(){
  if(link!=null){link.Close();link=null;Application.runInBackground=oldBackground;}
  if(companion!=null&&companion.root)companion.root.gameObject.SetActive(false);
  peerLit=false;SetTow(0,0);lastPose=-1;Shader.SetGlobalFloat("_PeerPower",0);
  attackId=peerAttack=contactSeq=remoteSeq=lastStrike=0;peerTime=2;nextImpact=0;
  seen=false;other=null;serial=remoteDone=peerMode=0;received=-1;nextSend=0;
 }
 void ConnectRide(bool host){
  Disconnect();hosting=host;notice="";
  try{
   if(host){secret=checkMode?317120:Random.Range(100000,1000000);localIP=Addresses();}
   else{
    if(!IPAddress.TryParse(address.Trim(),out var ip)||!Local(ip)||!int.TryParse(pin,out secret)||secret<100000||secret>999999){notice="Нужны локальный IPv4 и шестизначный код.";return;}
    other=new IPEndPoint(ip,ridePort);
   }
   oldBackground=Application.runInBackground;
   link=new UdpClient(host?ridePort:0);link.Client.Blocking=false;Application.runInBackground=true;
   Begin(0,true);offset=host?4.7f:5.72f;Mount(true);lobby=false;
  }catch(System.Exception e){Disconnect();notice=e.Message;}
 }
 void NetworkTick(){
  if(link==null)return;
  float now=Time.realtimeSinceStartup;
  if(seen&&now-lastPacket>6){seen=false;received=-1;if(hosting)other=null;}
  try{
   for(int k=0;k<32&&link.Available>0;k++){
    IPEndPoint src=null;var packet=link.Receive(ref src);
    if((packet.Length!=124&&packet.Length!=364)||!Local(src.Address)||(other!=null&&!src.Equals(other)))continue;
    using var r=new BinaryReader(new MemoryStream(packet));
    if(r.ReadInt32()!=0x52444D34||r.ReadInt32()!=secret)continue;
    int tick=r.ReadInt32(),mode=r.ReadInt32(),tasks=r.ReadInt32();
    var p=new Vector3(r.ReadSingle(),r.ReadSingle(),r.ReadSingle());
    var a=new Vector3(r.ReadSingle(),r.ReadSingle(),r.ReadSingle());
    float speed=r.ReadSingle(),stance=r.ReadSingle(),clock=r.ReadSingle();
    if(tick<=received||mode<0||mode>2||!(p.sqrMagnitude<4e8f&&a.sqrMagnitude<5e5f&&Abs(speed)<100&&Abs(stance)<2&&clock>=0&&clock<=24))continue;
    int skin=r.ReadInt32(),attack=r.ReadInt32(),side=r.ReadInt32();
    float phase=r.ReadSingle();
    var vel=new Vector2(r.ReadSingle(),r.ReadSingle());
    int collision=r.ReadInt32();
    var dp=new Vector2(r.ReadSingle(),r.ReadSingle());var dv=new Vector2(r.ReadSingle(),r.ReadSingle());
    if(packet.Length!=(mode==2?364:124)||!(vel.sqrMagnitude<10000&&phase>=0&&phase<=2&&dp.sqrMagnitude<.25f&&dv.sqrMagnitude<230)||side< -1||side>1)continue;
    var feet=new Vector3(r.ReadSingle(),r.ReadSingle(),r.ReadSingle());
    float facing=r.ReadSingle();int flags=r.ReadInt32(),stamp=r.ReadInt32();
    int role=(flags>>2)&3;
    if(!(feet.sqrMagnitude<4e8f&&float.IsFinite(facing))||role>2||stamp<0||stamp>1000000)continue;
    peerLit=(flags&(1<<24))!=0;
    vanPull=Max(vanPull,Clamp01(((flags>>14)&1023)/1000f));
    walkerTarget=feet;walkerYaw=facing;peerSignals=flags;
    if(stamp>towStamp||(stamp==towStamp&&role!=towRole&&!hosting))SetTow(role,stamp);
    if(!hosting&&seen&&collision>remoteSeq)Deflect(dp,dv);
    if(stamp==towStamp&&role==towRole&&role==(hosting?2:1)){
     int cm=(flags>>4)&1023;
     if(cm>=115&&cm<=600)ropeLength=cm*.01f;
    }
    remoteSeq=collision;peerVel=vel;peerAttack=attack;peerTime=phase;peerSide=side;
    received=tick;other=src;targetPos=p;targetRot=Quaternion.Euler(a);peerMode=mode;peerSpeed=speed;peerStand=stance;peerHour=clock;
    remoteDone=tasks&15;visits|=remoteDone;lastPacket=now;
    if(!seen){
     seen=true;if(companion==null)companion=new PitModel();
     companion.root.SetPositionAndRotation(p,targetRot);
     Debug.Log("LAN peer connected");
    }
    companion.Livery(skin);
    if(mode==2)foreach(var part in companion.parts){
     var bp=new Vector3(r.ReadSingle(),r.ReadSingle(),r.ReadSingle());
     var ba=new Vector3(r.ReadSingle(),r.ReadSingle(),r.ReadSingle());
     if(bp.sqrMagnitude<10000&&ba.sqrMagnitude<5e5f)part.SetLocalPositionAndRotation(bp,Quaternion.Euler(ba));
    }
   }
   if(other!=null&&now>=nextSend){
    nextSend=now+.05f;
    using var mem=new MemoryStream(364);using var b=new BinaryWriter(mem);
    b.Write(0x52444D34);b.Write(secret);b.Write(++serial);b.Write(riding?1:crash&&!walkingBack?2:0);b.Write(visits);
    var p=pit.root.position;
    var a=pit.root.eulerAngles;
    b.Write(p.x);b.Write(p.y);b.Write(p.z);b.Write(a.x);b.Write(a.y);b.Write(a.z);
    b.Write(velocity);b.Write(standing);b.Write(hour);
    b.Write(outfit);b.Write(attackId);b.Write(kickSide);b.Write(kickTime);
    b.Write(momentum.x);b.Write(momentum.y);b.Write(contactSeq);
    b.Write(sentDp.x);b.Write(sentDp.y);b.Write(sentDv.x);b.Write(sentDv.y);
    var feet=Verge.Point(offset,z);
    b.Write(feet.x);b.Write(feet.y);b.Write(feet.z);b.Write(yaw);
    bool braking=frontHeld||lockTest||Input.GetKey(KeyCode.Space)||Input.GetKey(KeyCode.S);
    b.Write((lights?1:0)|(braking?2:0)|(towRole<<2)|(RoundToInt(ropeLength*100)<<4)|(RoundToInt(vanPull*1000)<<14)|(freight==Freight.Lit?1<<24:0));b.Write(towStamp);
    if(crash&&!walkingBack)foreach(var rb in bones){
     var rel=pit.body.InverseTransformPoint(rb.position);
     var ang=(Quaternion.Inverse(pit.body.rotation)*rb.rotation).eulerAngles;
     b.Write(rel.x);b.Write(rel.y);b.Write(rel.z);b.Write(ang.x);b.Write(ang.y);b.Write(ang.z);
    }
    link.Send(mem.GetBuffer(),(int)mem.Length,other);
   }
  }catch(SocketException e){if(e.SocketErrorCode!=SocketError.WouldBlock)notice=e.Message;}
  if(companion==null)return;
  if(Online&&!hosting)hour=peerHour;
  var t=companion.root;
  bool draw=Online&&((targetPos-eye.transform.position).sqrMagnitude<40000||
    peerMode==0&&(walkerTarget-eye.transform.position).sqrMagnitude<40000);
  Shader.SetGlobalFloat("_PeerPower",0);
  if(!draw&&towRole!=0)SetTow(0,towStamp+1);
  t.gameObject.SetActive(draw);
  if(!draw)return;
  float dt=Time.unscaledDeltaTime,f=1-Exp(-18*dt);
  t.SetPositionAndRotation((targetPos-t.position).sqrMagnitude>100?targetPos:Vector3.Lerp(t.position,targetPos,f),Quaternion.Slerp(t.rotation,targetRot,f));
  OtherLights();TowTick(Min(Time.deltaTime,.06f));
  if(peerMode==0)WalkPeer(dt,f);
  lastPose=peerMode;
  if(peerMode!=1)return;
  companion.kick=peerSide*Extend(peerTime);
  companion.rear.Rotate(Vector3.right,peerSpeed*dt*190);companion.front.Rotate(Vector3.right,peerSpeed*dt*190);
  companion.Animate(dt,0,peerSpeed,0,0,0,peerStand,0,0,0,0,0);
 }
 void LobbyGUI(float w,float h){
  var old=GUI.matrix;GUI.matrix=old*Matrix4x4.Translate(new Vector3(w*.5f-290,h*.5f-190,0));
  GUI.Box(new Rect(0,0,580,380),"");
  var st=new GUIStyle(GUI.skin.button){fontSize=19,font=font};
  var label=new GUIStyle(GUI.skin.label){fontSize=18,font=font,wordWrap=true};
  GUI.Label(new Rect(26,22,540,65),"ЗАЕЗД ВДВОЁМ   /   одна локальная сеть\nОба стартуют из Мельниково без записи сохранения.",label);
  if(link==null){
   if(GUI.Button(new Rect(26,96,526,46),"Создать заезд",st))ConnectRide(true);
   GUI.Label(new Rect(26,152,520,30),"IP ведущего                                          Код",label);
   var field=new GUIStyle(GUI.skin.textField){font=font,fontSize=22};
   address=GUI.TextField(new Rect(26,184,329,40),address,15,field);
   pin=GUI.TextField(new Rect(365,184,187,40),pin,6,field);
   if(GUI.Button(new Rect(26,235,526,45),"Подключиться",st))ConnectRide(false);
   GUI.Label(new Rect(26,280,534,46),notice,label);
  }else{
   GUI.Label(new Rect(26,102,530,120),Status(),label);
   if(GUI.Button(new Rect(26,226,526,48),"Отключиться",st))Disconnect();
  }
  if(GUI.Button(new Rect(26,324,526,40),"Назад",st))lobby=false;
  GUI.matrix=old;
 }
 string Status()=>Online?"Напарник   •   "+RoundToInt(Vector3.Distance(eye.transform.position,peerMode==0?walkerTarget:targetPos))+" м"+(peerMode==0?"  пешком":""):
  hosting?"Жду игрока    "+localIP+"    код "+secret:"Соединение с "+address+"…   Проверь IP и код   "+notice;
 System.Collections.IEnumerator CoopTest(bool host){
  address="127.0.0.1";pin="317120";ConnectRide(host);testing=true;benchGas=0;
  float stop=Time.realtimeSinceStartup+65;
  while(!Online&&Time.realtimeSinceStartup<stop)yield return null;
  if(host)visits=1;
  outfit=host?1:2;pit.Livery(outfit);orbit=host?-34:34;range=4;
  yield return new WaitForSecondsRealtime(.55f);
  if(host)SetTow(1,1);
  else{
   var timeout=Time.realtimeSinceStartup+3;
   while(towRole==0&&Time.realtimeSinceStartup<timeout)yield return null;
  }
  yield return new WaitForSecondsRealtime(host?1.4f:.22f);
  Debug.Log("TEST cable "+towRole+" visible "+(cord&&cord.enabled)+" light "+Shader.GetGlobalFloat("_PeerPower"));
  if(host){SetTow(0,2);StartKick(1);}
  else{
   float end=Time.realtimeSinceStartup+3;
   while(towRole!=0&&Time.realtimeSinceStartup<end)yield return null;
  }
  yield return new WaitForSecondsRealtime(.285f);Capture(host?"strike":"struck");
  yield return new WaitForSecondsRealtime(.55f);Debug.Log("TEST knocked "+(crash!=null)+" remote "+peerMode);
  yield return new WaitForSecondsRealtime(2);
  Debug.Log("TEST network mode "+peerMode+" online "+Online+" received "+received+" shared "+visits+" drawn "+(companion!=null&&companion.root.gameObject.activeSelf));
  Capture(host?"lanhost":"lanclient");Disconnect();

  Debug.Log("DONE");Application.Quit();
 }
}
