using UnityEngine;

/// <summary>Small-radius pedestrian wandering for city ambience; no NavMesh required.</summary>
public class PedestrianWanderAI : MonoBehaviour
{
    public float radius=18f, speed=1.4f, pauseMin=1f, pauseMax=3f;
    Vector3 home, destination; float pause; 
    void Start(){home=transform.position;PickDestination();}
    void Update(){
        if(pause>0){pause-=Time.deltaTime;return;}
        Vector3 d=destination-transform.position; d.y=0;
        if(d.sqrMagnitude<0.5f){pause=Random.Range(pauseMin,pauseMax);PickDestination();return;}
        transform.rotation=Quaternion.Slerp(transform.rotation,Quaternion.LookRotation(d),5f*Time.deltaTime);
        transform.position+=transform.forward*speed*Time.deltaTime;
    }
    void PickDestination(){Vector2 p=Random.insideUnitCircle*radius;destination=home+new Vector3(p.x,0,p.y);}
}
