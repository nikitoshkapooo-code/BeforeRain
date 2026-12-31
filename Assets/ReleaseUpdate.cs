using UnityEngine;
using UnityEngine.Networking;
using System.IO;
using System.Collections;
using System.Threading.Tasks;
using System.Security.Cryptography;

public partial class Walk {
 const string Repo="nikitoshkapooo-code/BeforeRain";
 [System.Serializable] class ReleaseInfo {public string tag_name;public PackageInfo[] assets;}
 [System.Serializable] class PackageInfo {public string name,digest;public long size;}
 string updateStatus,updateFolder;
 void ReleasePanel(){
  if(string.IsNullOrEmpty(updateStatus))return;
  var box=new Rect(545,35,480,48);
  var style=new GUIStyle(GUI.skin.button){font=font,fontSize=18};
  if(GUI.Button(box,updateStatus,style)&&updateFolder!=null)
   Application.OpenURL(new System.Uri(updateFolder).AbsoluteUri);
 }
 static bool Verified(string file,PackageInfo p){
  if(!File.Exists(file)||new FileInfo(file).Length!=p.size)return false;
  using(var sha=SHA256.Create())
  using(var stream=File.OpenRead(file))
   return "sha256:"+System.BitConverter.ToString(sha.ComputeHash(stream)).Replace("-","").ToLowerInvariant()==p.digest;
 }
 IEnumerator CheckRelease(){
  updateStatus="Версия "+Application.version+"   ·   Проверяем обновления…";
  var job=FetchRelease();
  try{
   while(true){
    bool more;
    try{more=job.MoveNext();}
    catch(System.Exception e){Debug.LogWarning(e.Message);updateStatus="Обновление недоступно";yield break;}
    if(!more)yield break;
    yield return job.Current;
   }
  }finally{(job as System.IDisposable)?.Dispose();}
 }
 IEnumerator FetchRelease(){
  ReleaseInfo release;
  using(var req=UnityWebRequest.Get("https://api.github.com/repos/"+Repo+"/releases/latest")){
   req.SetRequestHeader("User-Agent","BeforeRain/"+Application.version);
   req.timeout=12;
   yield return req.SendWebRequest();
   if(req.result!=UnityWebRequest.Result.Success){updateStatus="GitHub недоступен. Можно играть офлайн";yield break;}
   release=JsonUtility.FromJson<ReleaseInfo>(req.downloadHandler.text);
  }
  updateStatus=null;
  if(!System.Version.TryParse(release.tag_name.TrimStart('v'),out var latest)||latest<=new System.Version(Application.version))yield break;
  string name=Application.platform==RuntimePlatform.WindowsPlayer?"BeforeRain-Windows.zip":"BeforeRain-macOS.zip";
  var p=System.Array.Find(release.assets,a=>a.name==name);
  if(p==null||p.size<=0||p.digest==null||!p.digest.StartsWith("sha256:"))yield break;
  string dir=Directory.CreateDirectory(Path.Combine(Application.persistentDataPath,"Updates","v"+latest)).FullName;
  string file=Path.Combine(dir,name),tmp=file+".part";
  updateStatus="Проверяем архив "+latest;
  var check=Task.Run(()=>Verified(file,p));
  while(!check.IsCompleted)yield return null;
  if(!check.Result){
   if(File.Exists(tmp))File.Delete(tmp);
   using(var req=new UnityWebRequest("https://github.com/"+Repo+"/releases/download/v"+latest+"/"+name,"GET")){
    req.downloadHandler=new DownloadHandlerFile(tmp){removeFileOnAbort=true};
    req.timeout=1800;
    var op=req.SendWebRequest();
    while(!op.isDone){
     updateStatus=$"Скачиваем {latest}   ·   {req.downloadProgress:P0}";
     yield return null;
    }
    if(req.result!=UnityWebRequest.Result.Success){updateStatus="Загрузка прервана. Повтор при следующем запуске";yield break;}
   }
   updateStatus="Проверяем архив "+latest;
   check=Task.Run(()=>Verified(tmp,p));
   while(!check.IsCompleted)yield return null;
   if(!check.Result){File.Delete(tmp);updateStatus="Архив не прошёл проверку";yield break;}
   if(File.Exists(file))File.Delete(file);
   File.Move(tmp,file);
  }
  updateFolder=dir;updateStatus="Версия "+latest+" скачана   ·   Открыть папку";
 }
}
