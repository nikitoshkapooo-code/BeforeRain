using UnityEngine;
public partial class Walk {
 bool lights=true;float nightLevel;Vector3 beamAim;
 Transform headUnit,tailUnit;
 Transform Lamp(Transform parent,string label,Vector3 pos,Vector3 size,Color color){
  var obj=GameObject.CreatePrimitive(PrimitiveType.Cube);
  Destroy(obj.GetComponent<Collider>());obj.name=label;obj.layer=2;
  var tr=obj.transform;tr.SetParent(parent,false);tr.localPosition=pos;tr.localScale=size;
  var mat=new Material(Resources.Load<Shader>("TrailLamp"));mat.SetColor("_Tint",color);
  obj.GetComponent<MeshRenderer>().sharedMaterial=mat;
  return tr;
 }
 void TrailLights(){
  Shader.SetGlobalFloat("_BeamPower",0);
  if(!riding||crash)return;
  if(!headUnit){
   headUnit=Lamp(pit.fork,"Фара",new Vector3(0,-.041f,.131f),new Vector3(.162f,.088f,.061f),new Color(1,.93f,.73f));
   tailUnit=Lamp(pit.body,"Стоп",new Vector3(0,.811f,-.759f),new Vector3(.118f,.038f,.065f),new Color(1,.045f,.012f));
  }
  if(Input.GetKeyDown(KeyCode.L))lights=!lights;
  headUnit.gameObject.SetActive(lights);
  bool stop=frontHeld||lockTest||Input.GetKey(KeyCode.Space)||Input.GetKey(KeyCode.S);
  Shader.SetGlobalFloat("_Braking",stop?1:0);
  Shader.SetGlobalVector("_TailPoint",tailUnit.position);
  Shader.SetGlobalVector("_LampOrigin",headUnit.position);
  var aim=(Vector3.Slerp(pit.root.forward,pit.fork.forward,.42f)-.116f*Vector3.up).normalized;
  if(beamAim.sqrMagnitude<.1f||Vector3.Dot(beamAim,aim)<.35f)beamAim=aim;
  beamAim=Vector3.Slerp(beamAim,aim,1-Mathf.Exp(-Time.deltaTime*14));
  Shader.SetGlobalVector("_LampDir",beamAim);
  Shader.SetGlobalFloat("_BeamPower",lights?.48f+storm*.43f+nightLevel*1.35f:0);
 }
}
