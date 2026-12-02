using MurimRise.Combat;
using UnityEngine;
using UnityEngine.EventSystems;

namespace MurimRise.UI
{
    /// <summary>
    /// Instant Floating Joystick Override (Master Plan Section 06):
    /// Touching and dragging anywhere in the 48% 2.5D viewport spawns the floating joystick
    /// right under the thumb and overrides AI movement immediately. Releasing hands control
    /// back to HeroController's 1.5-second Auto-Move resume timer.
    /// </summary>
    public class FloatingJoystickUI : MonoBehaviour, IPointerDownHandler, IDragHandler, IPointerUpHandler
    {
        [Header("References")]
        public HeroController hero;
        public RectTransform joystickBase;
        public RectTransform joystickKnob;
        public float maxRadiusPixels = 95f;

        private RectTransform _zoneRect;
        private Vector2 _originLocalPos;
        private bool _isDragging;

        private void Awake()
        {
            _zoneRect = GetComponent<RectTransform>();
            if (joystickBase != null) joystickBase.gameObject.SetActive(false);
        }

        public void OnPointerDown(PointerEventData eventData)
        {
            if (_zoneRect == null || joystickBase == null) return;
            if (RectTransformUtility.ScreenPointToLocalPointInRectangle(_zoneRect, eventData.position, eventData.pressEventCamera, out _originLocalPos))
            {
                _isDragging = true;
                joystickBase.gameObject.SetActive(true);
                joystickBase.anchoredPosition = _originLocalPos;
                if (joystickKnob != null) joystickKnob.anchoredPosition = Vector2.zero;
                hero?.SetFloatingJoystickInput(Vector2.zero, true);
            }
        }

        public void OnDrag(PointerEventData eventData)
        {
            if (!_isDragging || _zoneRect == null) return;
            if (RectTransformUtility.ScreenPointToLocalPointInRectangle(_zoneRect, eventData.position, eventData.pressEventCamera, out Vector2 curPos))
            {
                Vector2 delta = curPos - _originLocalPos;
                Vector2 clamped = Vector2.ClampMagnitude(delta, maxRadiusPixels);
                if (joystickKnob != null) joystickKnob.anchoredPosition = clamped;

                Vector2 normalized = clamped / Mathf.Max(1f, maxRadiusPixels);
                hero?.SetFloatingJoystickInput(normalized, true);
            }
        }

        public void OnPointerUp(PointerEventData eventData)
        {
            _isDragging = false;
            if (joystickBase != null) joystickBase.gameObject.SetActive(false);
            if (joystickKnob != null) joystickKnob.anchoredPosition = Vector2.zero;
            hero?.SetFloatingJoystickInput(Vector2.zero, false);
        }
    }
}
