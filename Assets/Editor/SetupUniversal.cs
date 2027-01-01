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
   asset.supportsHDR=true;asset.msaaSampleCount=1;
   AssetDatabase.CreateAsset(asset,path);
  }
  var data=AssetDatabase.LoadAssetAtPath<UniversalRendererData>("Assets/RainRenderer.asset");
  data.postProcessData=AssetDatabase.LoadAssetAtPath<PostProcessData>("Packages/com.unity.render-pipelines.universal/Runtime/Data/PostProcessData.asset");
  EditorUtility.SetDirty(data);
  const string highPath="Assets/UltraRenderer.asset";
  var high=AssetDatabase.LoadAssetAtPath<UniversalRendererData>(highPath);
  if(!high){
   high=Object.Instantiate(data);
   high.name="UltraRenderer";
   AssetDatabase.CreateAsset(high,highPath);
   var ao=ScriptableObject.CreateInstance<ScreenSpaceAmbientOcclusion>();
   ao.name="Contact shading";
   AssetDatabase.AddObjectToAsset(ao,high);
   var settings=new SerializedObject(ao);
   var s=settings.FindProperty("m_Settings");
   s.FindPropertyRelative("Source").enumValueIndex=0;
   s.FindPropertyRelative("AfterOpaque").boolValue=true;
   s.FindPropertyRelative("Downsample").boolValue=true;
   s.FindPropertyRelative("Radius").floatValue=.26f;
   s.FindPropertyRelative("Intensity").floatValue=1.35f;
   s.FindPropertyRelative("Falloff").floatValue=32;
   settings.ApplyModifiedPropertiesWithoutUndo();
   high.rendererFeatures.Add(ao);
   EditorUtility.SetDirty(high);
  }
  var config=new SerializedObject(asset);
  var list=config.FindProperty("m_RendererDataList");
  if(list.arraySize<2)list.arraySize=2;
  list.GetArrayElementAtIndex(1).objectReferenceValue=high;
  config.ApplyModifiedPropertiesWithoutUndo();
  GraphicsSettings.defaultRenderPipeline=asset;
  QualitySettings.renderPipeline=asset;
  AssetDatabase.SaveAssets();
  RoadBuild.Build();
 }
}
