using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
public partial class Walk {
 int detail=2,scalePct=100;
 bool options,fpsOn,retina;
 bool adaptive;
 float sampleSeconds;
 int sampleFrames,activeScale;
 void BalanceFPS(){
  if(!adaptive||paused||Time.unscaledDeltaTime>.4f)return;
  sampleSeconds+=Time.unscaledDeltaTime;sampleFrames++;
  if(sampleSeconds<.85f)return;
  float fps=sampleFrames/sampleSeconds;
  sampleSeconds=0;sampleFrames=0;
  int next=Mathf.Clamp(activeScale+(fps<43?-10:fps<50?-5:fps>58?5:0),Mathf.Min(48,scalePct),scalePct);
  if(next!=activeScale&&GraphicsSettings.currentRenderPipeline is UniversalRenderPipelineAsset pipe){
   activeScale=next;pipe.renderScale=next*.01f;
  }
 }
 void DisplayMode(bool enabled){
  retina=enabled;
  if(enabled)scalePct=100;
  if(!Application.isEditor){
   if(enabled)Screen.SetResolution(2560,1600,FullScreenMode.FullScreenWindow);
   else Screen.SetResolution(1440,900,FullScreenMode.Windowed);
  }
  ApplyDisplay();
 }
 float avgFrame=.02f;
 static readonly string[] tiers={"Низкая","Средняя","Высокая","Ультра"};
 void LoadDisplay(){
  detail=Mathf.Clamp(PlayerPrefs.GetInt("visual.level",2),0,3);
  scalePct=Mathf.Clamp(PlayerPrefs.GetInt("visual.scale",100),60,125);
  fpsOn=PlayerPrefs.GetInt("visual.fps",0)==1;
  adaptive=PlayerPrefs.GetInt("visual.auto",1)==1;
  retina=PlayerPrefs.GetInt("visual.retina",0)==1;
  if(retina&&!checkMode&&!Application.isEditor)Screen.SetResolution(2560,1600,FullScreenMode.FullScreenWindow);
  ApplyDisplay();
 }
 void ApplyDisplay(){
  activeScale=adaptive?Mathf.Min(scalePct,Mathf.Clamp(Mathf.RoundToInt(166000f/Screen.width),48,100)):scalePct;sampleSeconds=0;sampleFrames=0;
  if(GraphicsSettings.currentRenderPipeline is UniversalRenderPipelineAsset pipeline)
    pipeline.renderScale=activeScale*.01f;
  var cam=eye.GetUniversalAdditionalCameraData();
  cam.renderPostProcessing=detail>0;
  SetAtmosphere(cam);
  cam.antialiasing=detail==3?AntialiasingMode.SubpixelMorphologicalAntiAliasing:detail==0?AntialiasingMode.None:AntialiasingMode.FastApproximateAntialiasing;
  Shader.SetGlobalFloat("_RainDetail",detail);
  weather.Configure(detail);
  prev=new Vector2Int(-999,-999);
  reflectAt=-1;
 }
 void DisplayPanel(float h){
  float top=h*.5f-246;
  var heading=new GUIStyle(GUI.skin.label){font=font,fontSize=36};
  var label=new GUIStyle(heading){fontSize=18};
  var small=new GUIStyle(label){fontSize=15};
  var accent=new Color(1,.92f,.77f);
  void Back(Rect r,Color color){GUI.color=color;GUI.DrawTexture(r,Texture2D.whiteTexture);GUI.color=Color.white;}
  bool Pick(string title,float x,float y,float width,bool active=false){
   Rect r=new Rect(x,top+y,width,42);
   bool hot=active||r.Contains(Event.current.mousePosition);
   Back(r,hot?accent:new Color(1,1,1,.13f));
   var st=new GUIStyle(label){alignment=TextAnchor.MiddleCenter,fontSize=16};
   st.normal.textColor=hot?Color.black:Color.white;
   GUI.Label(r,title,st);return GUI.Button(r,"",GUIStyle.none);
  }
  Back(new Rect(0,0,514,h),new Color(.024f,.035f,.055f,.93f));
  GUI.Label(new Rect(48,top,400,58),"Графика",heading);
  GUI.Label(new Rect(48,top+80,400,32),"Качество окружения",label);
  for(int i=0;i<4;i++)if(Pick(tiers[i],48+105*i,118,101,i==detail)){
   detail=i;if(i==3)adaptive=false;scalePct=new[]{70,85,100,100}[i];ApplyDisplay();
  }
  GUI.Label(new Rect(48,top+172,440,40),$"Тени {weather.Size}  /  Отражения {MirrorWidth}  /  Трава ±{GrassRange*10} м",small);
  GUI.Label(new Rect(48,top+232,400,34),$"Разрешение рендера     {activeScale} % / {scalePct} %",label);
  int value=5*Mathf.RoundToInt(GUI.HorizontalSlider(new Rect(50,top+265,412,24),scalePct,60,125)/5);
  if(value!=scalePct){scalePct=value;ApplyDisplay();}
  if(Pick(adaptive?"Автомасштаб   ·   вкл":"Автомасштаб   ·   выкл",48,288,416,adaptive)){adaptive=!adaptive;ApplyDisplay();}
  if(Pick(fpsOn?"Счётчик FPS включён":"Показывать FPS",48,334,416,fpsOn))fpsOn=!fpsOn;
  if(Pick(retina?"Оконный режим   ·   1440 × 900":"MacBook Retina   ·   2560 × 1600",48,386,416,retina))DisplayMode(!retina);
  if(Pick("Готово",48,440,416))CloseDisplay();
 }
 void CloseDisplay(){
  PlayerPrefs.SetInt("visual.auto",adaptive?1:0);
  PlayerPrefs.SetInt("visual.retina",retina?1:0);
  PlayerPrefs.SetInt("visual.level",detail);PlayerPrefs.SetInt("visual.scale",scalePct);
  PlayerPrefs.SetInt("visual.fps",fpsOn?1:0);PlayerPrefs.Save();options=false;
 }
 int GrassRange=>detail==0?1:detail==3?4:2;
 int MirrorWidth=>new[]{256,384,640,1440}[detail];
}
