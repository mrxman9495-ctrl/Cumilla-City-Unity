using CumillaCity.Player;
using UnityEngine;

namespace CumillaCity.Vehicles
{
    /// <summary>Simple arcade driving for the parked prototype car.
    /// Joystick up/down = throttle/reverse, left/right = steer.
    /// Original primitive vehicle, no imported assets.</summary>
    public class DriveCar : MonoBehaviour
    {
        public GameObject Hero;
        public CumillaPlayerController Player;
        public bool Driving { get; private set; }
        private float _speed;

        public void ToggleDrive()
        {
            if (Hero == null || Player == null) return;
            if (!Driving)
            {
                if (Vector3.Distance(Hero.transform.position, transform.position) > 5f) return;
                Driving = true;
                _speed = 0f;
                var cc = Hero.GetComponent<CharacterController>();
                if (cc) cc.enabled = false;
                foreach (var r in Hero.GetComponentsInChildren<Renderer>()) r.enabled = false;
            }
            else
            {
                Driving = false;
                _speed = 0f;
                Hero.transform.position = transform.position + transform.right * -2.2f + Vector3.up * 0.1f;
                foreach (var r in Hero.GetComponentsInChildren<Renderer>()) r.enabled = true;
                var cc = Hero.GetComponent<CharacterController>();
                if (cc) cc.enabled = true;
            }
        }

        private void Update()
        {
            if (!Driving || Player == null) return;
            float throttle = Player.MoveInput.y;
            float steer = Player.MoveInput.x;
            _speed = Mathf.MoveTowards(_speed, throttle * 16f, Time.deltaTime * (Mathf.Abs(throttle) > 0.05f ? 9f : 14f));
            transform.Rotate(0f, steer * Mathf.Clamp(_speed, -6f, 6f) * 7f * Time.deltaTime, 0f);
            transform.position += transform.forward * _speed * Time.deltaTime;
            var p = transform.position;
            p.x = Mathf.Clamp(p.x, -14f, 14f);
            p.z = Mathf.Clamp(p.z, -8f, 118f);
            p.y = 0.25f;
            transform.position = p;
            Hero.transform.position = p + Vector3.up * 0.4f;
            Hero.transform.rotation = transform.rotation;
        }
    }
}
