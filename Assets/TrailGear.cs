using UnityEngine;
using static UnityEngine.Mathf;

partial class PitModel {
 Transform shell;
 void TrailHelmet(){
  // Horizontal sections in the rider's bind pose. The chin guard projects
  // further forward than the visor. Shared with the detached head on a fall.
  const int count=48;
  const int graphite=0x202530, lacquer=0xe0ded2, trim=0xec5922, glass=0x264256;
  void Ring(float y,float width,float depth,float chin,int shade){
   int start=v.Count;
   for(int k=0;k<count;k++){
    float a=2*PI*k/count,front=Cos(a),side=Sin(a);
    float extension=Pow(Max(0,front),4)*chin;
    v.Add(P(side*width,y-.018f*extension*10,-.1f+front*depth+extension));
    int color=shade==glass&&front<.29f?graphite:shade;
    if(shade==lacquer&&front<-.45f&&Abs(side)<.16f)color=graphite;
    c.Add(new Color32((byte)(color>>16),(byte)(color>>8),(byte)color,255));
    if(start==0)continue;
    int a0=start+k,b0=start+(k+1)%count;
    t.AddRange(new[]{a0-count,b0-count,b0,b0,a0,a0-count});
   }
  }
  Ring(1.38f,.085f,.096f,.069f,graphite);
  Ring(1.399f,.109f,.121f,.068f,graphite);
  Ring(1.404f,.112f,.124f,.068f,trim);
  Ring(1.435f,.12f,.134f,.055f,lacquer);
  Ring(1.448f,.122f,.137f,.037f,graphite);
  Ring(1.458f,.124f,.142f,.023f,glass);
  Ring(1.51f,.125f,.145f,.016f,glass);
  Ring(1.526f,.126f,.147f,.014f,graphite);
  Ring(1.533f,.125f,.148f,.017f,trim);
  Ring(1.547f,.121f,.146f,.014f,graphite);
  Ring(1.586f,.111f,.134f,0,lacquer);
  Ring(1.623f,.083f,.102f,0,lacquer);
  Ring(1.65f,.042f,.049f,0,lacquer);
  Ring(1.655f,0,0,0,lacquer);
  // Cambered peak, two surfaces joined along the sides and leading edge.
  int first=v.Count;
  for(int i=0;i<=24;i++){
   float x=i/12f-1, arch=x*x;
   float y=1.567f-.035f*arch;
   float nose=.126f-.084f*arch;
   float rear=.036f-.092f*arch;
   var top=P(x*.119f,y,rear);
   var tip=P(x*.119f,y+.005f,nose);
   v.Add(top);v.Add(tip);v.Add(tip-Y*.006f);v.Add(top-Y*.006f);
   c.Add(new Color32(52,56,66,255));c.Add(new Color32(79,81,89,255));
   c.Add(new Color32(21,24,28,255));c.Add(new Color32(21,24,28,255));
   if(i==0)continue;
   for(int k=0;k<4;k++){
    int a=first+i*4+k,b=first+i*4+(k+1)%4;
    t.AddRange(new[]{a-4,b-4,b,b,a,a-4});
   }
  }
  for(int s=-1;s<=1;s+=2){
   Tube(P(s*.117f,1.51f,-.062f),P(s*.128f,1.51f,-.062f),.021f,black);
   Tube(P(s*.127f,1.51f,-.062f),P(s*.13f,1.51f,-.062f),.009f,steel);
   Tube(P(s*.11f,1.519f,-.045f),P(s*.09f,1.546f,.077f),.007f,black);

   for(int j=0;j<4;j++)Tube(P(s*.012f,1.403f+j*.007f,.091f-j*.004f),P(s*.045f,1.406f+j*.007f,.071f-j*.003f),.0025f,black);
  }
  shell=Finish("Эндуро • шлем",Vector3.zero);shell.SetParent(parts[9],false);
  var shellMat=new Material(paint);shellMat.SetFloat("_Helmet",1);
  shell.GetComponent<MeshRenderer>().sharedMaterial=shellMat;
 }
 void ForkDetails(){
  for(int side=-1;side<=1;side+=2){
   Vector3 p=P(side*.22f,.103f,-.02f);
   for(int j=1;j<=14;j++){
    float f=j/14f;
    var b=P(side*Lerp(.22f,.029f,f),.10f+.095f*Sin(f*PI)-.12f*f,-.02f-.069f*Sin(f*PI));
    Tube(p,b,.0045f,black,-1,6);p=b;
   }
  }
  Tube(P(-.04f,-.01f,0),P(-.102f,-.36f,.15f),.005f,black);
  Tube(P(-.102f,-.36f,.15f),P(-.077f,-.55f,.234f),.005f,black);
  Finish("Тросы и гидролиния",Vector3.zero).SetParent(fork,false);
  for(int s=-1;s<=1;s+=2){
   Tube(P(s*.065f,.167f,-.044f),P(s*.215f,.167f,-.044f),.017f,steel,-1,8);
   for(int k=0;k<6;k++){
    float x=s*(.12f+.017f*k);
    Tube(P(x,.173f,-.078f),P(x,.173f,-.01f),.008f,black,-1,6);
   }
  }
  Finish("Подножки",Vector3.zero).SetParent(body,false);
  foreach(var wheel in new[]{front,rear}){
   float x=wheel==front?-.051f:-.057f;
   for(int i=0;i<8;i++){
    float a=i*PI/4;
    Vector3 b=P(x,.066f*Sin(a),.066f*Cos(a));
    Tube(b,b-X*.005f,.006f,steel,-1,6);
   }
   Finish("Крепёж диска",Vector3.zero).SetParent(wheel,false);
  }
 }
}
