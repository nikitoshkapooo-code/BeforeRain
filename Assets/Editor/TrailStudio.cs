using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using static UnityEngine.Mathf;
using Kind=TrailMarker.Kind;

public class TrailStudio:EditorWindow {
 const string Dir="Assets/Route";
 static readonly string[] labels={"Дерево","Куст","Трава","Столб","Старт"};
 static readonly string[] layers={"Луг","Дорога","Грязь","Лужа"};
 int tool,span;
 float at,radius=2;
 int east;
 bool brush;
 Vector3 last;
 Vector2 scroll;
 [MenuItem("До грозы/Редактор карты")]
 public static void Open()=>GetWindow<TrailStudio>("Карта");
 void OnEnable()=>SceneView.duringSceneGui+=Scene;
 void OnDisable()=>SceneView.duringSceneGui-=Scene;
 static T Store<T>(T obj,string name) where T:UnityEngine.Object {
  AssetDatabase.CreateAsset(obj,Dir+"/"+name);return obj;
 }
 static TerrainLayer Layer(int i){
  string path=layers[i]+".terrainlayer";
  var layer=AssetDatabase.LoadAssetAtPath<TerrainLayer>(Dir+"/"+path);
  if(layer)return layer;
  var tex=Resources.Load<Texture2D>(i==0?"grass_ground":i==1?"forest_ground_04":"Mud");
  layer=new TerrainLayer{diffuseTexture=tex,tileSize=Vector2.one*3,smoothness=i==3?.94f:.15f};
  if(i==3)layer.diffuseRemapMax=new Vector4(.32f,.53f,.78f,1);
  return Store(layer,path);
 }
 static Terrain Tile(Vector2Int k){
  foreach(var t in FindObjectsByType<RoadTile>(FindObjectsSortMode.None))
   if(t.transform.position==RoadTile.Origin(k))return t.GetComponent<Terrain>();
  if(!AssetDatabase.IsValidFolder(Dir))AssetDatabase.CreateFolder("Assets","Route");
  var origin=RoadTile.Origin(k);
  string path="Terrain_"+k.x+"_"+k.y+".asset";
  var d=AssetDatabase.LoadAssetAtPath<TerrainData>(Dir+"/"+path);
  if(!d){
   d=Store(new TerrainData(),path);
   d.heightmapResolution=513;d.size=new Vector3(128,32,128);d.alphamapResolution=512;
   d.terrainLayers=new[]{Layer(0),Layer(1),Layer(2),Layer(3)};
   var heights=new float[513,513];var paint=new float[512,512,4];
   for(int j=0;j<=512;j++){
    float z=origin.z+j*.25f,b=Verge.Bend(z);
    for(int i=0;i<=512;i++){
     float x=origin.x+i*.25f-b;
     heights[j,i]=(Verge.Base(x,z)+16)/32;
     if(i==512||j==512)continue;
     float pathDist=Min(Abs(Abs(x+.125f)-.81f),Verge.Trail(x+.125f,z)*.146f);
     float road=1-InverseLerp(.15f,.44f,pathDist);
     float wet=road*Clamp01((PerlinNoise(x*.35f+13,z*.21f+11)-.39f)*3);
     paint[j,i,0]=1-road;paint[j,i,1]=road-wet;paint[j,i,2]=wet;
    }
   }
   d.SetHeights(0,0,heights);d.SetAlphamaps(0,0,paint);
  }
  var o=Terrain.CreateTerrainGameObject(d);
  o.name="Участок "+origin.z+" м • X "+origin.x;o.transform.position=origin;
  o.AddComponent<RoadTile>();
  var terrain=o.GetComponent<Terrain>();
  var mat=AssetDatabase.LoadAssetAtPath<Material>(Dir+"/Terrain.mat");
  if(!mat)mat=Store(new Material(Shader.Find("Universal Render Pipeline/Terrain/Lit")),"Terrain.mat");
  terrain.materialTemplate=mat;terrain.heightmapPixelError=1;
  Undo.RegisterCreatedObjectUndo(o,"Добавить участок");
  return terrain;
 }
 static TrailMarker Put(Kind kind,Vector3 p,int id=0){
  if(kind==Kind.Start||kind==Kind.Pole)
   foreach(var old in FindObjectsByType<TrailMarker>(FindObjectsSortMode.None))
    if(old.kind==kind&&old.span==id){
     Undo.RecordObject(old.transform,"Переместить");old.transform.position=p;return old;
    }
  var root=new GameObject(labels[(int)kind]+(kind==Kind.Pole?" "+id:""));
  root.transform.position=p;
  var m=root.AddComponent<TrailMarker>();m.kind=kind;m.span=id;
  if((int)kind<=(int)Kind.Grass){
   string tex=kind==Kind.Tree?"fir_tree_01":kind==Kind.Shrub?"fern_02":"grass_medium_01";
   var mat=AssetDatabase.LoadAssetAtPath<Material>(Dir+"/"+tex+".mat");
   if(!mat){
    mat=new Material(Shader.Find("Universal Render Pipeline/Unlit"));
    mat.SetTexture("_BaseMap",Resources.Load<Texture2D>(tex));
    mat.SetFloat("_Cull",0);mat.SetFloat("_AlphaClip",1);mat.SetFloat("_Cutoff",.38f);mat.EnableKeyword("_ALPHATEST_ON");mat.renderQueue=2450;
    Store(mat,tex+".mat");
   }
   float height=kind==Kind.Tree?10:kind==Kind.Shrub?1:.49f;
   for(int i=0;i<3;i++){
    var q=GameObject.CreatePrimitive(PrimitiveType.Quad);DestroyImmediate(q.GetComponent<Collider>());
    q.transform.SetParent(root.transform,false);q.transform.localPosition=Vector3.up*height*.46f;
    q.transform.localScale=new Vector3(height*(kind==Kind.Tree?.54f:1.55f),height,1);
    q.transform.localRotation=Quaternion.Euler(0,60*i,0);q.GetComponent<Renderer>().sharedMaterial=mat;
   }
  }
  Undo.RegisterCreatedObjectUndo(root,"Добавить "+root.name);return m;
 }
 public static void ShowRoad(){
  EditorSceneManager.OpenScene("Assets/Scenes/Road.unity");
  EditorApplication.delayCall+=()=>{
   Open();
   var tile=Tile(Vector2Int.zero);
   Selection.activeGameObject=tile.gameObject;
   var sv=SceneView.lastActiveSceneView??GetWindow<SceneView>();
   sv.in2DMode=false;sv.drawGizmos=true;
   sv.LookAt(Verge.Point(0,7),Quaternion.Euler(35,19,0),17);
   sv.Repaint();
   Debug.Log("TRAIL STUDIO OPEN "+tile.terrainData.heightmapResolution+" layers "+tile.terrainData.alphamapLayers);
  };
 }
 public static void Prepare(){
  var scene=EditorSceneManager.OpenScene("Assets/Scenes/Road.unity");
  Tile(new Vector2Int(0,0));Tile(new Vector2Int(0,11));
  if(FindObjectsByType<TrailMarker>(FindObjectsSortMode.None).Length==0){
   for(int i=0;i<44;i++)Put(Kind.Pole,Verge.Point(2.94f,i*32),i);
   Put(Kind.Start,Verge.Point(0,0)).transform.eulerAngles=new Vector3(0,19,0);
  }
  AssetDatabase.SaveAssets();EditorSceneManager.SaveScene(scene);
  SetupUniversal.Build();
 }
 void OnGUI(){
  if(EditorApplication.isPlayingOrWillChangePlaymode){GUILayout.Label("Остановите Play для правки карты");return;}
  var walk=FindFirstObjectByType<Walk>();
  if(!walk){GUILayout.Label("Откройте Assets/Scenes/Road.unity");return;}
  scroll=EditorGUILayout.BeginScrollView(scroll);
  GUILayout.Label("01   /   Рельеф",EditorStyles.boldLabel);
  at=EditorGUILayout.Slider("Метр маршрута",at,0,walk.finish);
  at=EditorGUILayout.FloatField("Точно, м",at);
  east=EditorGUILayout.IntField("Ряд по X (0 — центр)",east);
  if(GUILayout.Button("Открыть или создать участок 128 × 128")){
   var t=Tile(RoadTile.Key(east*128,at));Selection.activeGameObject=t.gameObject;
   var v=SceneView.lastActiveSceneView;
   if(v)v.LookAt(Verge.Point(east*128,at),Quaternion.Euler(37,0,0),27);
   brush=false;
  }
  EditorGUILayout.HelpBox("В Inspector выберите Terrain → Paint Terrain. Рельеф — Raise or Lower Terrain. Покрытие — Paint Texture. Порядок слоёв фиксирован. В Road Tile настраиваются мягкость грязи, сцепление и автоматические растения.",MessageType.Info);
  GUILayout.Label("02   /   Объекты",EditorStyles.boldLabel);
  tool=GUILayout.SelectionGrid(tool,labels,3);
  if(tool==3)span=EditorGUILayout.IntSlider("Номер столба",span,0,Max(0,CeilToInt(walk.forest/32)-1));
  if(tool<3)radius=EditorGUILayout.Slider("Радиус, м",radius,.25f,8);
  brush=GUILayout.Toggle(brush,brush?"Кисть включена • Esc выключить":"Включить кисть", "Button");
  GUILayout.Label("ЛКМ — поставить. Shift + ЛКМ — убрать растения.",EditorStyles.wordWrappedMiniLabel);
  if(GUILayout.Button("Выбрать старт"))foreach(var m in FindObjectsByType<TrailMarker>(FindObjectsSortMode.None))if(m.kind==Kind.Start){Selection.activeGameObject=m.gameObject;SceneView.lastActiveSceneView?.FrameSelected();}
  GUILayout.Label("03   /   Свет и погода",EditorStyles.boldLabel);
  var so=new SerializedObject(walk);
  string[] names={"forest","rainOverride","fogDensity","exposure","windStrength","lightning"};
  string[] titles={"Начало леса, м","Дождь (-1 авто)","Туман","Свет","Ветер","Молнии"};
  for(int i=0;i<names.Length;i++)EditorGUILayout.PropertyField(so.FindProperty(names[i]),new GUIContent(titles[i]));
  so.ApplyModifiedProperties();
  if(GUILayout.Button("Сохранить карту")){EditorSceneManager.SaveScene(walk.gameObject.scene);AssetDatabase.SaveAssets();}
  EditorGUILayout.EndScrollView();
 }
 void Scene(SceneView view){
  if(!brush||Application.isPlaying)return;
  var e=Event.current;
  if(e.keyCode==KeyCode.Escape&&e.type==EventType.KeyDown){brush=false;Repaint();e.Use();return;}
  if(e.alt)return;
  HandleUtility.AddDefaultControl(GUIUtility.GetControlID(FocusType.Passive));
  if(!Physics.Raycast(HandleUtility.GUIPointToWorldRay(e.mousePosition),out var hit,5000)||!hit.collider.GetComponent<RoadTile>())return;
  var p=hit.point;Handles.color=e.shift?Color.red:Color.cyan;
  Handles.DrawWireDisc(p,Vector3.up,tool<3?radius:.4f);
  if(e.type==EventType.MouseMove)view.Repaint();
  if(e.button!=0||!(e.type==EventType.MouseDown||e.type==EventType.MouseDrag&&tool<3))return;
  if(e.type==EventType.MouseDrag&&Vector3.Distance(last,p)<radius*.6f)return;
  last=p;
  if(e.shift){
   foreach(var m in FindObjectsByType<TrailMarker>(FindObjectsSortMode.None))
    if((int)m.kind<=(int)Kind.Grass&&Vector3.Distance(p,m.transform.position)<radius)Undo.DestroyObjectImmediate(m.gameObject);
  }else{
   var terrain=hit.collider.GetComponent<Terrain>();
   int count=tool==2?CeilToInt(radius*radius*3):tool==1?CeilToInt(radius):1;
   for(int i=0;i<count;i++){
    Vector2 r=i==0?Vector2.zero:Random.insideUnitCircle*radius;
    var q=p+new Vector3(r.x,0,r.y);
    q.y=terrain.SampleHeight(q)+terrain.transform.position.y;
    var m=Put((Kind)tool,q,tool==3?span:0);
    if(tool<3){m.transform.localScale=Vector3.one*Random.Range(.78f,1.22f);m.transform.eulerAngles=Vector3.up*Random.Range(0,180);}
    else Selection.activeGameObject=m.gameObject;
   }
  }
  e.Use();
 }
 [DrawGizmo(GizmoType.Selected|GizmoType.NonSelected)]
 static void Mark(TrailMarker m,GizmoType flags){
  if(Application.isPlaying)return;
  var p=m.transform.position;
  if(m.kind==Kind.Start){Gizmos.color=Color.green;Gizmos.DrawSphere(p+Vector3.up,.32f);Gizmos.DrawLine(p+Vector3.up,p+Vector3.up+m.transform.forward*3);}
  if(m.kind!=Kind.Pole)return;
  Gizmos.color=Color.yellow;var tip=p+Vector3.up*m.cableHeight;Gizmos.DrawLine(p,tip);Gizmos.DrawSphere(tip,.14f);
  var next=GameObject.Find("Столб "+(m.span+1));
  if(next){var b=next.transform.position+Vector3.up*next.GetComponent<TrailMarker>().cableHeight;Handles.DrawBezier(tip,b,tip+Vector3.down*1.25f,b+Vector3.down*1.25f,Color.gray,null,2);}
 }
}
