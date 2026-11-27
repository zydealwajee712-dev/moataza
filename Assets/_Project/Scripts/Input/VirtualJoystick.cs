using UnityEngine;
using UnityEngine.EventSystems;

namespace YemenTactical.Input
{
    /// <summary>
    /// Responsive mobile virtual joystick with sprint-lock threshold when pushed fully forward.
    /// </summary>
    public class VirtualJoystick : MonoBehaviour, IPointerDownHandler, IDragHandler, IPointerUpHandler
    {
        [SerializeField] private PlayerInputHub inputHub;
        [SerializeField] private RectTransform background;
        [SerializeField] private RectTransform handle;
        [SerializeField] private float handleRange = 85f;
        [SerializeField] private float sprintThresholdY = 0.88f;

        private CustomizableHudElement _hudElement;

        private void Awake()
        {
            _hudElement = GetComponent<CustomizableHudElement>();
        }

        public void OnPointerDown(PointerEventData eventData)
        {
            if (_hudElement != null && _hudElement.EditMode) return;
            OnDrag(eventData);
        }

        public void OnDrag(PointerEventData eventData)
        {
            if (_hudElement != null && _hudElement.EditMode) return;
            if (background == null || inputHub == null) return;

            if (RectTransformUtility.ScreenPointToLocalPointInRectangle(
                background, eventData.position, eventData.pressEventCamera, out Vector2 localPoint))
            {
                Vector2 normalized = Vector2.ClampMagnitude(localPoint / handleRange, 1f);
                if (handle != null) handle.anchoredPosition = normalized * handleRange;

                inputHub.SetTouchMove(normalized);
                inputHub.SetTouchSprint(normalized.y >= sprintThresholdY);
            }
        }

        public void OnPointerUp(PointerEventData eventData)
        {
            if (handle != null) handle.anchoredPosition = Vector2.zero;
            if (inputHub != null)
            {
                inputHub.SetTouchMove(Vector2.zero);
                inputHub.SetTouchSprint(false);
            }
        }
    }
}
