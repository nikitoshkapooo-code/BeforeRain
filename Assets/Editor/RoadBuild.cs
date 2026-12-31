using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using System.IO;
public static class RoadBuild {
 const string road="Assets/Scenes/Road.unity";
 public static void Preview(){
  PlayerSettings.companyName="Field Notes";PlayerSettings.productName="До грозы";PlayerSettings.defaultScreenWidth=1440;PlayerSettings.defaultScreenHeight=900;PlayerSettings.fullScreenMode=FullScreenMode.Windowed;
  QualitySettings.antiAliasing=2;
  foreach(string n in new[]{"grass_ground","forest_ground_04","brown_mud_dry","grass_ground_N","forest_ground_04_N","brown_mud_dry_N","Sky"}){
   string path="Assets/Resources/"+n+".jpg";
   var imp=(TextureImporter)AssetImporter.GetAtPath(path);if(imp.maxTextureSize!=4096){imp.maxTextureSize=4096;imp.SaveAndReimport();}
   Debug.Log("MAP "+n+" "+Resources.Load<Texture2D>(n).width);
  }
  var scene=EditorSceneManager.NewScene(NewSceneSetup.EmptyScene);
  var walk=new GameObject("До грозы").AddComponent<Walk>();
  EditorSceneManager.SaveScene(scene,road);
  EditorBuildSettings.scenes=new[]{new EditorBuildSettingsScene(road,true)};
  AssetDatabase.SaveAssets();
  walk.Setup();
  var c=Camera.main;
  var rt=RenderTexture.GetTemporary(900,540,24);c.targetTexture=rt;
  foreach(int at in new[]{0,1440}){
   walk.Place(at);c.Render();RenderTexture.active=rt;
   var img=new Texture2D(900,540,TextureFormat.RGB24,false);img.ReadPixels(new Rect(0,0,900,540),0,0);img.Apply();
   File.WriteAllBytes("Source/test"+at+".jpg",img.EncodeToJPG(90));RenderTexture.active=null;
  }
  c.targetTexture=null;RenderTexture.ReleaseTemporary(rt);
 }
 public static void Windows(){
  var report=BuildPipeline.BuildPlayer(new[]{road},"Win/BeforeRain.exe",BuildTarget.StandaloneWindows64,BuildOptions.None);
  if(report.summary.result!=UnityEditor.Build.Reporting.BuildResult.Succeeded)throw new System.Exception("Windows build failed");
 }
 public static void Build(){
  var report=BuildPipeline.BuildPlayer(new[]{road},"Build/BeforeRain.app",BuildTarget.StandaloneOSX,BuildOptions.None);
  if(report.summary.result!=UnityEditor.Build.Reporting.BuildResult.Succeeded)throw new System.Exception("Build failed");
 }
}
