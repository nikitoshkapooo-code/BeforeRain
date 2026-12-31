using UnityEngine;
public sealed class ImpactProbe:MonoBehaviour {
 public Rigidbody[] rider;
 public int touches;
 void OnCollisionEnter(Collision c){
  if(c.rigidbody&&System.Array.IndexOf(rider,c.rigidbody)>=0)touches+=c.contactCount;
 }
}
