using UnityEngine;

namespace CumillaCity.Player
{
    /// <summary>
    /// Animation bridge for the existing CumillaPlayerController.
    /// Attach this to the player root and assign a Humanoid Animator on the imported model.
    /// This does not replace movement, camera, HUD, or vehicle systems.
    /// </summary>
    [DisallowMultipleComponent]
    public class GTAVThirdPersonAnimatorBridge : MonoBehaviour
    {
        [Header("References")]
        public CumillaPlayerController Motor;
        public CharacterController Character;
        public Animator CharacterAnimator;
        public PlayerActions Actions;

        [Header("Animator parameter names (create these in your Animator Controller)")]
        public string SpeedParameter = "Speed";
        public string MotionSpeedParameter = "MotionSpeed";
        public string GroundedParameter = "Grounded";
        public string JumpParameter = "Jump";
        public string FreeFallParameter = "FreeFall";
        public string CrouchParameter = "Crouch";
        public string ProneParameter = "Prone";

        [Header("Animation tuning")]
        [Min(0.01f)] public float SpeedDampTime = 0.12f;
        public float WalkBlend = 0.45f;
        public float RunBlend = 1.0f;
        public float AirBlend = 0.15f;
        public bool UseRootMotion = false;

        private int _speedHash, _motionHash, _groundedHash, _jumpHash, _fallHash, _crouchHash, _proneHash;
        private bool _wasGrounded;
        private bool _initialized;

        private void Awake()
        {
            if (Motor == null) Motor = GetComponent<CumillaPlayerController>();
            if (Character == null) Character = GetComponent<CharacterController>();
            if (Actions == null) Actions = GetComponent<PlayerActions>();
            if (CharacterAnimator == null) CharacterAnimator = GetComponentInChildren<Animator>();

            if (CharacterAnimator == null)
            {
                Debug.LogWarning("GTAVThirdPersonAnimatorBridge: Assign a Humanoid Animator from the imported character model.", this);
                enabled = false;
                return;
            }

            CharacterAnimator.applyRootMotion = UseRootMotion;
            _speedHash = Animator.StringToHash(SpeedParameter);
            _motionHash = Animator.StringToHash(MotionSpeedParameter);
            _groundedHash = Animator.StringToHash(GroundedParameter);
            _jumpHash = Animator.StringToHash(JumpParameter);
            _fallHash = Animator.StringToHash(FreeFallParameter);
            _crouchHash = Animator.StringToHash(CrouchParameter);
            _proneHash = Animator.StringToHash(ProneParameter);
            _wasGrounded = Character == null || Character.isGrounded;
            _initialized = true;
        }

        private void Update()
        {
            if (!_initialized || CharacterAnimator == null || Motor == null) return;

            float inputMagnitude = Mathf.Clamp01(Motor.MoveInput.magnitude);
            bool running = Motor.RunHeld || inputMagnitude > 0.92f;
            float blend = inputMagnitude <= 0.01f ? 0f : (running ? RunBlend : WalkBlend);
            bool grounded = Character == null || Character.isGrounded;
            float verticalSpeed = Character == null ? 0f : Character.velocity.y;

            CharacterAnimator.SetFloat(_speedHash, blend * inputMagnitude, SpeedDampTime, Time.deltaTime);
            CharacterAnimator.SetFloat(_motionHash, inputMagnitude);
            CharacterAnimator.SetBool(_groundedHash, grounded);
            CharacterAnimator.SetBool(_fallHash, !grounded && verticalSpeed < -0.1f);

            if (!_wasGrounded && grounded)
                CharacterAnimator.ResetTrigger(_jumpHash);

            if (Actions != null)
            {
                CharacterAnimator.SetBool(_crouchHash, Actions.Stance == PlayerStance.Crouching);
                CharacterAnimator.SetBool(_proneHash, Actions.Stance == PlayerStance.Prone);
            }

            _wasGrounded = grounded;
        }

        /// <summary>Call from the existing jump button/event just before or after JumpQueued is set.</summary>
        public void PlayJump()
        {
            if (CharacterAnimator != null) CharacterAnimator.SetTrigger(_jumpHash);
        }
    }
}