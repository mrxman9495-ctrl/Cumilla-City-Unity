using CumillaCity.Player;
using UnityEngine;
using UnityEngine.EventSystems;

namespace CumillaCity.UI
{
    public class TouchControls : MonoBehaviour, IPointerDownHandler, IDragHandler, IPointerUpHandler
    {
        public CumillaPlayerController Player;
        public RectTransform JoystickBase;
        public RectTransform JoystickKnob;
        public float JoystickRadius = 90f;
        public float JoystickSensitivity = 1f;

        private int _joystickPointer = -1;
        private int _lookPointer = -1;
        private Vector2 _lookLast;

        public void OnPointerDown(PointerEventData eventData)
        {
            if (eventData.position.x < Screen.width * 0.42f && _joystickPointer < 0)
            {
                _joystickPointer = eventData.pointerId;
                JoystickBase.position = eventData.position;
                UpdateJoystick(eventData.position);
            }
            else if (_lookPointer < 0)
            {
                _lookPointer = eventData.pointerId;
                _lookLast = eventData.position;
            }
        }

        public void OnDrag(PointerEventData eventData)
        {
            if (eventData.pointerId == _joystickPointer)
            {
                UpdateJoystick(eventData.position);
            }
            else if (eventData.pointerId == _lookPointer && Player != null)
            {
                Vector2 delta = eventData.position - _lookLast;
                _lookLast = eventData.position;
                Player.LookInput += delta * 0.012f;
            }
        }

        public void OnPointerUp(PointerEventData eventData)
        {
            if (eventData.pointerId == _joystickPointer)
            {
                _joystickPointer = -1;
                if (Player != null) Player.MoveInput = Vector2.zero;
                if (JoystickKnob != null) JoystickKnob.anchoredPosition = Vector2.zero;
            }
            if (eventData.pointerId == _lookPointer)
                _lookPointer = -1;
        }

        private void UpdateJoystick(Vector2 screenPosition)
        {
            Vector2 delta = screenPosition - (Vector2)JoystickBase.position;
            Vector2 clamped = Vector2.ClampMagnitude(delta, JoystickRadius);
            if (JoystickKnob != null) JoystickKnob.anchoredPosition = clamped;
            Vector2 value = clamped / JoystickRadius * JoystickSensitivity;
            if (value.magnitude < 0.10f) value = Vector2.zero;
            if (Player != null) Player.MoveInput = Vector2.ClampMagnitude(value, 1f);
        }

        public void PressJump()
        {
            if (Player != null) Player.JumpQueued = true;
        }

        public void SetRun(bool held)
        {
            if (Player != null) Player.RunHeld = held;
        }
    }
}
