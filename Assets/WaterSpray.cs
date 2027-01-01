using UnityEngine;
using static UnityEngine.Mathf;

public partial class Walk {
 ParticleSystem wheelSpray;
 System.Collections.IEnumerator SprayCheck(){
  rainOverride=1;hour=13;testing=true;benchGas=0;
  Begin(100,true);Mount(true);
  yield return new WaitForSeconds(2);Capture("wetRoad");
  Debug.Log("TEST traffic spray "+(wheelSpray?wheelSpray.particleCount:0));
  Begin(1096,true);Mount(true);benchGas=1;
  float limit=Time.time+6;
  while(Time.time<limit && z<1102)yield return null;
  Capture("ford");Debug.Log("TEST ford "+z+" spray "+(wheelSpray?wheelSpray.particleCount:0));
  Debug.Log("DONE");Application.Quit();
 }
 readonly System.Random sprayRng=new System.Random(442);
 float SprayUnit()=>(float)sprayRng.NextDouble();
 void WaterFan(Vector3 center,Transform chassis,float speed,float amount,bool mist){
  if(detail==0||speed<1.1f||amount<=0)return;
  if(!wheelSpray){
   var obj=new GameObject("Взвесь над водой"){layer=2};
   wheelSpray=obj.AddComponent<ParticleSystem>();
   wheelSpray.Stop(true,ParticleSystemStopBehavior.StopEmittingAndClear);
   var m=wheelSpray.main;m.simulationSpace=ParticleSystemSimulationSpace.World;
   m.gravityModifier=.82f;m.maxParticles=510;
   var e=wheelSpray.emission;e.enabled=false;
   var sh=wheelSpray.shape;sh.enabled=false;
   var fade=wheelSpray.colorOverLifetime;fade.enabled=true;
   Gradient g=new Gradient();
   g.SetKeys(new[]{new GradientColorKey(Color.white,0),new GradientColorKey(Color.white,1)},
     new[]{new GradientAlphaKey(.96f,0),new GradientAlphaKey(.52f,.47f),new GradientAlphaKey(0,1)});
   fade.color=g;
   obj.GetComponent<ParticleSystemRenderer>().sharedMaterial=new Material(Resources.Load<Shader>("Spray"));
   wheelSpray.Play();
  }
  float energy=Clamp01(speed/12);
  int count=FloorToInt(amount*energy*(.35f+.24f*detail)+SprayUnit());
  var axis=chassis.right;var back=-chassis.forward;
  for(int j=0;j<count;j++){
   float sign=SprayUnit()<.5f?-1:1;
   float size=SprayUnit(),h=SprayUnit();
   wheelSpray.Emit(new ParticleSystem.EmitParams{
    position=center+axis*sign*(mist?.74f:.045f)+Vector3.up*.053f,
    velocity=axis*sign*(.23f+energy*1.72f*h)+Vector3.up*(.45f+energy*(mist?1.16f:2.86f)*h)+back*(.34f+energy*SprayUnit()*2.6f),
    startLifetime=mist?.48f:.19f+.35f*h,startSize=mist?.34f+.55f*size:.017f+.12f*size*size,
    startColor=new Color(1,1,1,mist?.19f:.78f)
   },1);
  }
 }
}
