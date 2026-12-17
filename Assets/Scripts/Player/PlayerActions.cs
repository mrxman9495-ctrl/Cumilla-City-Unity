using System.Collections;
using UnityEngine;

namespace CumillaCity.Player
{
    public enum PlayerStance { Standing, Crouching, Prone }

    public class PlayerActions : MonoBehaviour
    {
        public Animator Animator;
        public CharacterController Controller;
        public PlayerStance Stance { get; private set; } = PlayerStance.Standing;

        private float _standingHeight;
        private Vector3 _standingCenter;

        private void Awake()
        {
            if (Controller == null) Controller = GetComponent<CharacterController>();
            if (Animator == null) Animator = GetComponentInChildren<Animator>();
            if (Controller != null)
            {
                _standingHeight = Controller.height;
                _standingCenter = Controller.center;
            }
        }

        public bool Punching { get; private set; }
        /// <summary>Raised with the hit object when a punch connects.</summary>
        public static event System.Action<GameObject> OnPunchHit;

        public void Punch()
        {
            if (Punching || Stance == PlayerStance.Prone) return;
            if (Animator) Animator.SetTrigger("Punch");
            StartCoroutine(PunchRoutine());
        }

        private IEnumerator PunchRoutine()
        {
            Punching = true;
            Transform arm = transform.Find("ArmPivotR");
            float t = 0f;
            bool hitDone = false;
            while (t < 0.42f)
            {
                t += Time.deltaTime;
                float k = Mathf.Sin(Mathf.Clamp01(t / 0.42f) * Mathf.PI);
                if (arm) arm.localRotation = Quaternion.Euler(-95f * k, 0f, -6f);
                if (!hitDone && t > 0.16f)
                {
                    hitDone = true;
                    // Front of the hero model is local -Z; facing follows
                    // movement rotation, so strike along -transform.forward
                    // only before first move... use facing from rotation:
                    Vector3 facing = -transform.forward;
                    Vector3 origin = transform.position + Vector3.up * 1.25f + facing * 0.9f;
                    foreach (var col in Physics.OverlapSphere(origin, 0.85f))
                    {
                        var rootGo = col.transform.root.gameObject;
                        if (rootGo == gameObject) continue;
                        if (rootGo.name.StartsWith("Pedestrian_"))
                        {
                            OnPunchHit?.Invoke(rootGo);
                            break;
                        }
                    }
                    // Pedestrians have no colliders (visual parts), so also
                    // do a direct distance/angle check.
                    for (int i = 0; i < 12; i++)
                    {
                        var ped = GameObject.Find("Pedestrian_" + i);
                        if (ped == null) continue;
                        Vector3 to = ped.transform.position - transform.position;
                        to.y = 0f;
                        if (to.magnitude < 1.9f && Vector3.Angle(facing, to) < 55f)
                        {
                            OnPunchHit?.Invoke(ped);
                            break;
                        }
                    }
                }
                yield return null;
            }
            Punching = false;
        }

        public void ToggleCrouch()
        {
            SetStance(Stance == PlayerStance.Crouching ? PlayerStance.Standing : PlayerStance.Crouching);
        }

        public void ToggleProne()
        {
            SetStance(Stance == PlayerStance.Prone ? PlayerStance.Standing : PlayerStance.Prone);
        }

        public void SetStance(PlayerStance stance)
        {
            Stance = stance;
            if (Controller != null)
            {
                switch (stance)
                {
                    case PlayerStance.Crouching:
                        Controller.height = _standingHeight * 0.68f;
                        Controller.center = new Vector3(_standingCenter.x, _standingCenter.y * 0.68f, _standingCenter.z);
                        break;
                    case PlayerStance.Prone:
                        Controller.height = _standingHeight * 0.34f;
                        Controller.center = new Vector3(_standingCenter.x, _standingCenter.y * 0.34f, _standingCenter.z);
                        break;
                    default:
                        Controller.height = _standingHeight;
                        Controller.center = _standingCenter;
                        break;
                }
            }
            if (Animator)
            {
                Animator.SetBool("Crouching", stance == PlayerStance.Crouching);
                Animator.SetBool("Prone", stance == PlayerStance.Prone);
            }
            // Visual stance + movement speed (no skeletal clips yet).
            float visualY = stance == PlayerStance.Crouching ? 0.72f
                : stance == PlayerStance.Prone ? 0.38f : 1f;
            transform.localScale = new Vector3(1f, visualY, 1f);
            var movement = GetComponent<CumillaPlayerController>();
            if (movement) movement.StanceSpeedFactor =
                stance == PlayerStance.Crouching ? 0.45f
                : stance == PlayerStance.Prone ? 0.22f : 1f;
        }
    }
}
