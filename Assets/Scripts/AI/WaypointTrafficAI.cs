using UnityEngine;

/// <summary>Simple low-cost waypoint traffic. Place waypoint transforms in road order.</summary>
public class WaypointTrafficAI : MonoBehaviour
{
    public Transform[] waypoints;
    public float cruiseSpeed=7f, turnSpeed=3f, reachDistance=3f;
    public bool loop=true;
    int index; Rigidbody rb;
    void Awake(){ rb=GetComponent<Rigidbody>(); if(rb){rb.isKinematic=true;rb.interpolation=RigidbodyInterpolation.Interpolate;} }
    void Update(){
        if(waypoints==null||waypoints.Length==0) return;
        Transform target=waypoints[index]; if(!target) return;
        Vector3 delta=target.position-transform.position; delta.y=0;
        if(delta.magnitude<reachDistance){ index++; if(index>=waypoints.Length){if(loop)index=0;else enabled=false;} return; }
        Quaternion desired=Quaternion.LookRotation(delta.normalized,Vector3.up);
        transform.rotation=Quaternion.Slerp(transform.rotation,desired,turnSpeed*Time.deltaTime);
        transform.position+=transform.forward*(cruiseSpeed*Time.deltaTime);
    }
}
