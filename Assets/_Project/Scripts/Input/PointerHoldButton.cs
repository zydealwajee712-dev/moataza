using UnityEngine;
using UnityEngine.Events;
using UnityEngine.EventSystems;

namespace YemenTactical.Input
{
    /// <summary>
    /// Mobile touch button supporting press-and-hold (Fire, Peek Left/Right, Sprint)
    /// while respecting CustomizableHudElement edit mode.
    /// </summary>
    public class PointerHoldButton : MonoBehaviour, IPointerDownHandler, IPointerUpHandler, IPointerExitHandler
    {
        public UnityEvent onPressed = new UnityEvent();
        public UnityEvent onReleased = new UnityEvent();

        private CustomizableHudElement _hudElement;
        private bool _isHeld;

        private void Awake()
        {
            _hudElement = GetComponent<CustomizableHudElement>();
        }

        public void OnPointerDown(PointerEventData eventData)
        {
            if (_hudElement != null && _hudElement.EditMode) return;
            _isHeld = true;
            onPressed?.Invoke();
        }

        public void OnPointerUp(PointerEventData eventData)
        {
            if (!_isHeld) return;
            _isHeld = false;
            onReleased?.Invoke();
        }

        public void OnPointerExit(PointerEventData eventData)
        {
            if (!_isHeld) return;
            _isHeld = false;
            onReleased?.Invoke();
        }
    }
}
