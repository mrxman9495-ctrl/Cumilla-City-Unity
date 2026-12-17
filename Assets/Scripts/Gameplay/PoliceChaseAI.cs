using UnityEngine;

/// <summary>Wanted-level police pursuit. Assign player transform and police vehicle.</summary>
public class PoliceChaseAI : MonoBehaviour
{
    public Transform target;
    public float chaseSpeed=9f, turnSpeed=2.5f, arrestDistance=3f;
    public int wantedLevel;
    public GameObject policeLights;
    public System.Action OnPlayerArrested;
    void Update(){
        if(policeLights)policeLights.SetActive(wantedLevel>0);
        if(wantedLevel<=0||!target)return;
        Vector3 d=target.position-transform.position;d.y=0;
        if(d.sqrMagnitude<arrestDistance*arrestDistance){wantedLevel=0;OnPlayerArrested?.Invoke();return;}
        transform.rotation=Quaternion.Slerp(transform.rotation,Quaternion.LookRotation(d),turnSpeed*Time.deltaTime);
        transform.position+=transform.forward*(chaseSpeed*(1f+0.15f*wantedLevel)*Time.deltaTime);
    }
    public void AddWanted(int level=1){wantedLevel=Mathf.Clamp(wantedLevel+level,0,5);}
    public void ClearWanted(){wantedLevel=0;}
}
