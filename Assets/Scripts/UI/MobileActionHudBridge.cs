using CumillaCity.Player;
using UnityEngine;
using UnityEngine.Events;

/// <summary>Wire Unity UI Button PointerDown/Up and OnClick to create a shooter-style mobile action HUD.</summary>
public class MobileActionHudBridge : MonoBehaviour
{
    [Header("References")]
    public CumillaPlayerController player;
    public CharacterController capsule;
    public ArcadeCarController currentCar;
    [Header("Crouch")]
    public float standingHeight=1.8f, crouchingHeight=1.05f;
    [Header("Actions")]
    public UnityEvent onFire;
    public UnityEvent onInteract;
    bool crouched;
    public void Jump(){if(player)player.JumpQueued=true;}
    public void Fire(){onFire?.Invoke();}
    public void Interact(){onInteract?.Invoke();}
    public void SetCrouch(bool down){
        crouched=down;
        if(capsule){capsule.height=down?crouchingHeight:standingHeight;capsule.center=Vector3.up*capsule.height*0.5f;}
    }
    public void EnterVehicle(ArcadeCarController car){
        currentCar=car;
        if(player)player.enabled=false;
        if(currentCar)currentCar.SetPlayerDriving(true);
    }
    public void ExitVehicle(){
        if(currentCar)currentCar.SetPlayerDriving(false);
        currentCar=null;
        if(player)player.enabled=true;
    }
    public void VehicleThrottle(float value){if(currentCar)currentCar.SetDriveInput(currentCar.steerInput,value,currentCar.brakeInput);}
    public void VehicleSteer(float value){if(currentCar)currentCar.SetDriveInput(value,currentCar.throttleInput,currentCar.brakeInput);}
    public void VehicleBrake(bool down){if(currentCar)currentCar.SetDriveInput(currentCar.steerInput,currentCar.throttleInput,down);}
}
