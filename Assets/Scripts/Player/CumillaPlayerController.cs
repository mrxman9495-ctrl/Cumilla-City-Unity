using UnityEngine;

namespace CumillaCity.Player
{
    [RequireComponent(typeof(CharacterController))]
    public class CumillaPlayerController : MonoBehaviour
    {
        [Header("Movement")]
        public float WalkSpeed = 4.4f;
        public float RunSpeed = 7.6f;
        public float TurnSpeed = 13f;
        public float JumpHeight = 1.35f;
        public float Gravity = -23f;

        [Header("Camera")]
        public Transform CameraPivot;
        public float CameraDistance = 6.4f;
        public float CameraSensitivity = 1f;

        private CharacterController _controller;
        private Vector3 _velocity;
        private float _cameraYaw = Mathf.PI; // spawn behind hero, facing gate
        private float _cameraPitch = 0.20f;

        public Vector2 MoveInput { get; set; }
        public Vector2 LookInput { get; set; }
        public bool RunHeld { get; set; }
        public bool JumpQueued { get; set; }
        public bool InVehicle { get; set; }
        public float StanceSpeedFactor { get; set; } = 1f;
        public Transform CameraTargetOverride { get; set; }
        public float CameraYaw => _cameraYaw;

        private void Awake()
        {
            _controller = GetComponent<CharacterController>();
            if (CameraPivot == null && Camera.main != null)
                CameraPivot = Camera.main.transform;
        }

        private void Update()
        {
            ReadKeyboardFallback();
            UpdateCamera();
            MoveCharacter();
        }

        private void ReadKeyboardFallback()
        {
            float x = Input.GetAxisRaw("Horizontal");
            float y = Input.GetAxisRaw("Vertical");
            if (Mathf.Abs(x) > 0.01f || Mathf.Abs(y) > 0.01f)
                MoveInput = Vector2.ClampMagnitude(new Vector2(x, y), 1f);
            else if (!Application.isMobilePlatform)
                MoveInput = Vector2.zero;

            RunHeld = RunHeld || Input.GetKey(KeyCode.LeftShift);
            if (Input.GetKeyDown(KeyCode.Space)) JumpQueued = true;

            if (Input.GetMouseButton(1))
                LookInput = new Vector2(Input.GetAxis("Mouse X"), Input.GetAxis("Mouse Y")) * 2.4f;
        }

        private void UpdateCamera()
        {
            _cameraYaw += LookInput.x * CameraSensitivity * Time.deltaTime * 2.2f;
            _cameraPitch = Mathf.Clamp(
                _cameraPitch + LookInput.y * CameraSensitivity * Time.deltaTime * 1.7f,
                0.08f, 1.05f);
            LookInput = Vector2.zero;

            if (CameraPivot == null) return;
            Vector3 target = CameraTargetOverride != null
                ? CameraTargetOverride.position + Vector3.up * 1.9f
                : transform.position + Vector3.up * 1.75f;
            Vector3 offset = new Vector3(
                Mathf.Sin(_cameraYaw) * Mathf.Cos(_cameraPitch),
                Mathf.Sin(_cameraPitch),
                Mathf.Cos(_cameraYaw) * Mathf.Cos(_cameraPitch)) * CameraDistance;
            Vector3 desired = target + offset;
            desired.y = Mathf.Max(desired.y, 1.15f);
            // Camera collision: pull in when a building/wall is between
            // the target and the desired camera position.
            Vector3 toDesired = desired - target;
            float dist = toDesired.magnitude;
            if (dist > 0.01f && Physics.SphereCast(target, 0.32f, toDesired / dist,
                    out RaycastHit hit, dist, ~0, QueryTriggerInteraction.Ignore)
                && hit.transform.root != transform.root
                && (CameraTargetOverride == null || hit.transform.root != CameraTargetOverride.root))
            {
                desired = target + toDesired.normalized * Mathf.Max(1.2f, hit.distance - 0.15f);
                desired.y = Mathf.Max(desired.y, 0.7f);
            }
            CameraPivot.position = Vector3.Lerp(
                CameraPivot.position, desired, 1f - Mathf.Exp(-Time.deltaTime * 11f));
            CameraPivot.LookAt(target + Vector3.up * 0.25f);
        }

        private void MoveCharacter()
        {
            if (InVehicle) { JumpQueued = false; return; }
            Vector3 forward = new Vector3(-Mathf.Sin(_cameraYaw), 0f, -Mathf.Cos(_cameraYaw));
            Vector3 right = new Vector3(Mathf.Cos(_cameraYaw), 0f, -Mathf.Sin(_cameraYaw));
            Vector3 wish = forward * MoveInput.y + right * MoveInput.x;
            if (wish.sqrMagnitude > 1f) wish.Normalize();

            bool running = RunHeld || MoveInput.magnitude > 0.92f;
            float speed = (running ? RunSpeed : WalkSpeed) * StanceSpeedFactor;
            Vector3 horizontal = wish * speed;

            if (_controller.isGrounded)
            {
                _velocity.y = -0.5f;
                if (JumpQueued)
                    _velocity.y = Mathf.Sqrt(JumpHeight * -2f * Gravity);
            }
            else
            {
                _velocity.y += Gravity * Time.deltaTime;
            }
            JumpQueued = false;

            _controller.Move((horizontal + Vector3.up * _velocity.y) * Time.deltaTime);

            if (wish.sqrMagnitude > 0.0064f)
            {
                Quaternion desired = Quaternion.LookRotation(wish, Vector3.up);
                transform.rotation = Quaternion.Slerp(
                    transform.rotation, desired, 1f - Mathf.Exp(-Time.deltaTime * TurnSpeed));
            }
        }
    }
}
