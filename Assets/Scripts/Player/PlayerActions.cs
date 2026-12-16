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

        public void Punch()
        {
            if (Animator) Animator.SetTrigger("Punch");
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
        }
    }
}
