using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
public static class SetupUniversal {
 public static void Build(){
  const string path="Assets/RainURP.asset";
  var asset=AssetDatabase.LoadAssetAtPath<UniversalRenderPipelineAsset>(path);
  if(!asset){
   var renderer=ScriptableObject.CreateInstance<UniversalRendererData>();
   AssetDatabase.CreateAsset(renderer,"Assets/RainRenderer.asset");
   asset=UniversalRenderPipelineAsset.Create(renderer);
   asset.supportsHDR=false;asset.msaaSampleCount=1;
   AssetDatabase.CreateAsset(asset,path);
  }
  var data=AssetDatabase.LoadAssetAtPath<UniversalRendererData>("Assets/RainRenderer.asset");
  data.postProcessData=AssetDatabase.LoadAssetAtPath<PostProcessData>("Packages/com.unity.render-pipelines.universal/Runtime/Data/PostProcessData.asset");
  EditorUtility.SetDirty(data);
  GraphicsSettings.defaultRenderPipeline=asset;
  QualitySettings.renderPipeline=asset;
  AssetDatabase.SaveAssets();
  RoadBuild.Build();
 }
}
