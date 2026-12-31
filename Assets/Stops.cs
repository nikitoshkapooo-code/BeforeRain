using UnityEngine;
using static UnityEngine.Mathf;
public partial class Walk {
 static readonly Vector3[] landmarks={new(16,0,391),new(-13,0,626),new(-5,0,1098),new(10,0,2340)};
 static readonly Vector3[] dimensions={new(8,5.2f,20),new(7,2.7f,4),new(1.7f,1,5),new(6,15,6)};
 static readonly int[] pieces={4,8,3,1};
 static readonly string[] stopName={"АЗС","Остановка","Лодка у брода","Водонапорная башня"};
 readonly GameObject[] locations=new GameObject[4];
 int visits;
 float hold,sprintStart,sprintResult,prevRoad;
 string stopHint="";
 Vector3 Spot(int i){
  var p=landmarks[i];var v=Verge.Point(p.x,p.z);if(i==2)v.y=TrailLayout.Water+.06f;return v;
 }
 void Stops(float dt){
  stopHint="";
  if(z<475)sprintStart=0;
  if(prevRoad<480&&z>=480&&z-prevRoad<8&&riding)sprintStart=Time.time;
  if(!riding||z<475||z>610)sprintStart=0;
  if(sprintStart>0&&z>=600){sprintResult=Time.time-sprintStart;sprintStart=0;}
  if(z>421&&z<480)stopHint="Спринт 120 м   •   старт через "+CeilToInt(480-z)+" м";
  if(sprintStart>0)stopHint=$"Спринт    {Time.time-sprintStart:0.00} с     /     {CeilToInt(600-z)} м";
  if(z>=600&&z<612&&sprintResult>0)stopHint=$"120 м   •   {sprintResult:0.00} с";
  prevRoad=z;
  bool active=false;
  for(int i=0;i<4;i++){
   float dz=Abs(z-landmarks[i].z);
   if(dz>190){if(locations[i])locations[i].SetActive(false);continue;}
   var p=Spot(i);
   if(!locations[i]){
    locations[i]=new GameObject(stopName[i]);

    for(int k=0;k<pieces[i];k++){
     VillagePart(6+i*10+k,p-Vector3.up*.055f,i==1?-90:i==2?38:0,dimensions[i],locations[i].transform);
    }
   }
   locations[i].SetActive(true);
   float dist=Vector2.Distance(new Vector2(offset+Verge.Bend(z),z),new Vector2(p.x,p.z));
   if(dist>100)continue;
   string where=stopName[i]+(landmarks[i].x<0?"  ←  ":"  →  ")+RoundToInt(dist)+" м";
   if(dist>(i==0?13:9)){if(stopHint=="")stopHint=where;continue;}
   if(i==3&&(visits&2)==0){stopHint="Посылка осталась на остановке • 626 м";continue;}
   if((visits&(1<<i))!=0){stopHint=stopName[i]+"   ✓";continue;}
   if(riding&&Abs(velocity)>1){stopHint=where+"    •    Остановись";continue;}
   active=true;
   string action=i==0?"Проверить давление в шинах":i==1?"Взять посылку для башни":i==2?"Смыть грязь с байка":"Передать посылку";
   hold=Input.GetKey(KeyCode.J)?hold+dt:0;
   stopHint=$"J   •   {action}   {Clamp01(hold/1.6f)*100:0}%";
   if(hold>=1.6f){visits|=1<<i;hold=0;if(i==2){grime=0;dryMud=0;}}
  }
  if(!active)hold=0;
 }
 System.Collections.IEnumerator StopsTest(){
  for(int i=0;i<4;i++){
   Begin(landmarks[i].z,true);Mount(true);benchGas=0;hour=12;yield return new WaitForSeconds(.45f);
   var p=Spot(i);
   eye.transform.position=Verge.Point(0,z-(i==3?15:6))+Vector3.up*2;
   eye.transform.LookAt(p+Vector3.up*dimensions[i].y*.4f);Capture("stop"+i);
  }
 }
}
