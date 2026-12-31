using UnityEngine;
using UnityEditor;
using System.IO;
public static class FaceUV {
 [InitializeOnLoadMethod] static void Bake(){
  string path="Assets/Resources/Portrait.bytes";
  if(File.Exists(path))return;
  var src=System.Environment.GetEnvironmentVariable("RIDER_SOURCE");
  if(string.IsNullOrEmpty(src))return;
  Texture2D photo=new Texture2D(2,2);
  photo.LoadImage(File.ReadAllBytes(src));
  Texture2D atlas=new Texture2D(192,256,TextureFormat.RGBA32,false);
  atlas.SetPixels(photo.GetPixels(387,636,192,256));atlas.Apply();
  File.WriteAllBytes(path,atlas.GetRawTextureData());
  AssetDatabase.ImportAsset(path);
 }
}
