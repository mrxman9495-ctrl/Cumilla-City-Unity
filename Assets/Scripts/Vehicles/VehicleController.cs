using CumillaCity.City;
using UnityEngine;

namespace CumillaCity.Vehicles
{
    /// <summary>
    /// Arcade driving for the procedural traffic vehicles. Attached at
    /// runtime to enterable vehicles; while driven, the vehicle is
    /// removed from traffic AI (CumillaWorldBuilder.PlayerDriven).
    /// Steering / accelerate / brake / reverse / handbrake, speed in
    /// km/h, simple building collision (street bounds), pedestrian
    /// hit detection. Front of every vehicle model is local +Z.
    /// </summary>
    public class VehicleController : MonoBehaviour
    {
        public float MaxSpeed = 26f;        // m/s (~94 km/h)
        public float MaxReverse = 7f;
        public float Acceleration = 11f;
        public float BrakeForce = 22f;
        public float SteeringRate = 1.15f;  // rad/s at low speed

        public bool IsDriven { get; private set; }
        public float SpeedMs { get; private set; }
        public float SpeedKmh => Mathf.Abs(SpeedMs) * 3.6f;

        // Inputs set by MobileHud (touch) or keyboard fallback.
        public float SteerInput;            // -1 left .. 1 right
        public bool GasHeld;
        public bool BrakeHeld;
        public bool HandbrakeHeld;

        public static event System.Action<GameObject> OnPedestrianHit;

        private Transform[] _wheels;
        private float _wheelSpin;

        private void Awake()
        {
            var found = new System.Collections.Generic.List<Transform>();
            foreach (var child in GetComponentsInChildren<Transform>())
                if (child.name == "Wheel" || child.name == "MotoTyre")
                    found.Add(child);
            _wheels = found.ToArray();
            if (name.Contains("Bus")) { MaxSpeed = 19f; Acceleration = 7.5f; SteeringRate = 0.8f; }
            else if (name.Contains("CNG") || name.Contains("Rickshaw")) { MaxSpeed = 17f; Acceleration = 9f; }
            else if (name.Contains("Motorcycle") || name.Contains("Bike")) { MaxSpeed = 30f; Acceleration = 14f; SteeringRate = 1.45f; }
        }

        public void SetDriven(bool driven)
        {
            IsDriven = driven;
            if (driven) CumillaWorldBuilder.PlayerDriven.Add(transform);
            else
            {
                CumillaWorldBuilder.PlayerDriven.Remove(transform);
                SpeedMs = 0f;
                SteerInput = 0f; GasHeld = BrakeHeld = HandbrakeHeld = false;
            }
        }

        private void Update()
        {
            if (!IsDriven) return;
            ReadKeyboard();

            if (GasHeld)
                SpeedMs += Acceleration * Time.deltaTime * (SpeedMs < 0f ? 2.2f : 1f);
            else if (BrakeHeld)
            {
                if (SpeedMs > 0.4f) SpeedMs -= BrakeForce * Time.deltaTime;
                else SpeedMs -= Acceleration * 0.55f * Time.deltaTime; // reverse
            }
            else
            {
                // Engine braking / drag.
                SpeedMs = Mathf.MoveTowards(SpeedMs, 0f, 3.2f * Time.deltaTime);
            }
            if (HandbrakeHeld)
                SpeedMs = Mathf.MoveTowards(SpeedMs, 0f, 16f * Time.deltaTime);
            SpeedMs = Mathf.Clamp(SpeedMs, -MaxReverse, MaxSpeed);

            float steerAuthority = SteeringRate / (1f + Mathf.Abs(SpeedMs) * 0.055f);
            float yaw = SteerInput * steerAuthority * Time.deltaTime
                * Mathf.Clamp(SpeedMs / 6f, -1f, 1f)
                * (HandbrakeHeld ? 1.7f : 1f);
            transform.rotation *= Quaternion.Euler(0f, yaw * Mathf.Rad2Deg, 0f);

            Vector3 next = transform.position + transform.forward * (SpeedMs * Time.deltaTime);
            next.y = 0f;
            // Street bounds = building collision for this one-street world:
            // keep the vehicle between the shopfronts, bounce off ends.
            float halfWidth = name.Contains("Bus") ? 11.6f : 12.3f;
            if (Mathf.Abs(next.x) > halfWidth)
            {
                next.x = Mathf.Sign(next.x) * halfWidth;
                SpeedMs *= 0.35f;
            }
            next.z = Mathf.Clamp(next.z, -26f, 118f);
            if (next.z <= -26f || next.z >= 118f) SpeedMs *= 0.4f;
            transform.position = next;

            // Wheel spin visual.
            _wheelSpin += SpeedMs * Time.deltaTime * 140f;
            foreach (var wheel in _wheels)
                if (wheel) wheel.localRotation = Quaternion.Euler(_wheelSpin, 0f, 90f);

            // Pedestrian hit detection at speed.
            if (Mathf.Abs(SpeedMs) > 3.5f)
            {
                for (int i = 0; i < 12; i++)
                {
                    var ped = GameObject.Find("Pedestrian_" + i);
                    if (ped == null) continue;
                    Vector3 to = ped.transform.position - transform.position;
                    to.y = 0f;
                    if (to.magnitude < 1.7f)
                    {
                        OnPedestrianHit?.Invoke(ped);
                        SpeedMs *= 0.55f;
                        break;
                    }
                }
            }
        }

        private void ReadKeyboard()
        {
            if (Application.isMobilePlatform) return;
            float steer = Input.GetAxisRaw("Horizontal");
            if (Mathf.Abs(steer) > 0.01f) SteerInput = steer;
            else if (!GasHeld && !BrakeHeld) SteerInput = 0f;
            if (Input.GetKey(KeyCode.W) || Input.GetKey(KeyCode.UpArrow)) GasHeld = true;
            if (Input.GetKeyUp(KeyCode.W) || Input.GetKeyUp(KeyCode.UpArrow)) GasHeld = false;
            if (Input.GetKey(KeyCode.S) || Input.GetKey(KeyCode.DownArrow)) BrakeHeld = true;
            if (Input.GetKeyUp(KeyCode.S) || Input.GetKeyUp(KeyCode.DownArrow)) BrakeHeld = false;
            HandbrakeHeld = Input.GetKey(KeyCode.Space);
        }
    }
}
