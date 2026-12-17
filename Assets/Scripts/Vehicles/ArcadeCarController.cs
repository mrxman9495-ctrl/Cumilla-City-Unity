using UnityEngine;

/// <summary>Lightweight arcade vehicle controller; tune in Inspector for mobile.</summary>
[RequireComponent(typeof(Rigidbody))]
public class ArcadeCarController : MonoBehaviour
{
    [Header("Drive")]
    public float acceleration = 22f, reversePower = 11f, maxSpeed = 26f, steering = 85f;
    public float brakeStrength = 30f, lateralGrip = 5f;
    [Header("Input (legacy + touch)")]
    [Range(-1,1)] public float steerInput;
    [Range(-1,1)] public float throttleInput;
    public bool brakeInput;
    Rigidbody body;
    bool playerDriving;
    void Awake(){ body=GetComponent<Rigidbody>(); body.mass=1300; body.interpolation=RigidbodyInterpolation.Interpolate; body.constraints=RigidbodyConstraints.FreezeRotationX|RigidbodyConstraints.FreezeRotationZ; }
    void Update(){
#if UNITY_EDITOR || UNITY_STANDALONE
        if(playerDriving){ steerInput=Input.GetAxisRaw("Horizontal"); throttleInput=Input.GetAxisRaw("Vertical"); brakeInput=Input.GetKey(KeyCode.Space); }
#endif
    }
    void FixedUpdate(){
        if(!playerDriving) return;
        float forward=Vector3.Dot(body.velocity,transform.forward);
        float power=throttleInput>=0?acceleration:reversePower;
        if(Mathf.Abs(forward)<maxSpeed || Mathf.Sign(throttleInput)!=Mathf.Sign(forward))
            body.AddForce(transform.forward*(throttleInput*power),ForceMode.Acceleration);
        if(brakeInput) body.AddForce(-body.velocity*brakeStrength,ForceMode.Acceleration);
        float speedFactor=Mathf.Clamp01(body.velocity.magnitude/3f);
        body.MoveRotation(body.rotation*Quaternion.Euler(0,steerInput*steering*speedFactor*Time.fixedDeltaTime,0));
        Vector3 local=transform.InverseTransformDirection(body.velocity);
        body.AddForce(-transform.right*local.x*lateralGrip,ForceMode.Acceleration);
    }
    public void SetDriveInput(float steer,float throttle,bool brake=false){ steerInput=Mathf.Clamp(steer,-1,1); throttleInput=Mathf.Clamp(throttle,-1,1); brakeInput=brake; }
    public void SetPlayerDriving(bool active){ playerDriving=active; if(!active) SetDriveInput(0,0,true); }
    public bool IsPlayerDriving=>playerDriving;
    public void ToggleDrive(){ SetPlayerDriving(!playerDriving); }
}
