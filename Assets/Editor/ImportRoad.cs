using UnityEditor;
using UnityEngine;
public class ImportRoad:AssetPostprocessor {
 void OnPreprocessTexture(){
  if(!assetPath.StartsWith("Assets/Resources/")) return;
  var t=(TextureImporter)assetImporter;
  t.maxTextureSize=4096;t.mipmapEnabled=true;t.anisoLevel=8;
  if(assetPath.EndsWith("_N.jpg"))t.sRGBTexture=false;
  if(assetPath.EndsWith(".png")){
   t.alphaIsTransparency=true;t.mipMapsPreserveCoverage=true;
   t.alphaTestReferenceValue=.33f;t.wrapMode=TextureWrapMode.Clamp;
  }
 }
}
