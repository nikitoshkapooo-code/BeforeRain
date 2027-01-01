using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
public partial class Walk {
 VolumeProfile grade;
 ColorAdjustments exposureGrade;
 Bloom glare;
 Tonemapping tone;
 void SetAtmosphere(UniversalAdditionalCameraData cameraData){
  if(!grade){
   var volume=eye.gameObject.AddComponent<Volume>();
   volume.isGlobal=true;volume.priority=12;
   grade=volume.profile;
   tone=grade.Add<Tonemapping>();
   tone.mode.Override(TonemappingMode.ACES);
   exposureGrade=grade.Add<ColorAdjustments>();
   exposureGrade.saturation.Override(-10f);
   exposureGrade.contrast.Override(-9f);
   exposureGrade.postExposure.Override(.25f);
   glare=grade.Add<Bloom>();
   glare.threshold.Override(1.05f);
   glare.scatter.Override(.59f);
  }
  cameraData.SetRenderer(detail==3?1:0);
  eye.allowHDR=detail>0;
  cameraData.requiresColorTexture=detail>=2;
  cameraData.antialiasingQuality=AntialiasingQuality.High;
  glare.active=detail>=2;
  glare.intensity.Override(detail==3?.22f:.13f);
  glare.highQualityFiltering.Override(detail==3);
 }
 void AdaptLight(float sunlight){
  if(!exposureGrade)return;
  float forestShade=Mathf.SmoothStep(0,1,Mathf.InverseLerp(forest-40,forest+70,z));
  float target=.21f+sunlight*(.46f+.47f*storm+.26f*forestShade);
  float old=exposureGrade.postExposure.value;
  exposureGrade.postExposure.value=Mathf.Lerp(old,target,1-Mathf.Exp(-Time.deltaTime*(target>old?1.15f:3)));
 }
}
