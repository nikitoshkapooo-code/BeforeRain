using UnityEngine;
public partial class Walk {
 [Header("Карта • -1 для погоды по маршруту")]
 [Range(-1,1)] public float rainOverride=-1;
 [Range(.2f,2)] public float fogDensity=1,exposure=1;
 void MapStart(TrailMarker m){
  var p=m.transform.position;
  Begin(p.z,true);offset=p.x-Verge.Bend(z);yaw=m.transform.eulerAngles.y;
  Mount(true);View();
 }
}
