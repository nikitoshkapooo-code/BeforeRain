using UnityEngine;
public sealed class MireCleanup:MonoBehaviour{
 public Mesh owned;
 void OnDestroy(){if(owned)Destroy(owned);}
}
