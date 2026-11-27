using UnityEngine;
using UnityEngine.EventSystems;

namespace YemenTactical.Input
{
    /// <summary>
    /// Full-height right-screen touch pad for smooth camera aim dragging on Android.
    /// </summary>
    public class TouchLookPad : MonoBehaviour, IPointerDownHandler, IDragHandler, IPointerUpHandler
    {
        [SerializeField] private PlayerInputHub inputHub;
        private int _activePointerId = -1;

        public void OnPointerDown(PointerEventData eventData)
        {
            if (_activePointerId == -1) _activePointerId = eventData.pointerId;
        }

        public void OnDrag(PointerEventData eventData)
        {
            if (eventData.pointerId != _activePointerId || inputHub == null) return;
            inputHub.AddTouchLookDelta(eventData.delta);
        }

        public void OnPointerUp(PointerEventData eventData)
        {
            if (eventData.pointerId == _activePointerId) _activePointerId = -1;
        }
    }
}
