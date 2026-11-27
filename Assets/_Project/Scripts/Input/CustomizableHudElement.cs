using System;
using UnityEngine;
using UnityEngine.EventSystems;

namespace YemenTactical.Input
{
    /// <summary>
    /// Attach to any mobile HUD button/joystick to allow drag repositioning, scaling,
    /// opacity tuning, and persistent JSON layout saving.
    /// </summary>
    [RequireComponent(typeof(RectTransform), typeof(CanvasGroup))]
    public class CustomizableHudElement : MonoBehaviour, IDragHandler, IPointerDownHandler
    {
        [SerializeField] private string controlId = "FireButton";
        [SerializeField] private float minScale = 0.65f;
        [SerializeField] private float maxScale = 1.65f;

        private RectTransform _rect;
        private CanvasGroup _canvasGroup;
        private Canvas _rootCanvas;
        private Vector2 _defaultAnchoredPos;
        private Vector3 _defaultScale;
        private float _defaultAlpha;

        public bool EditMode { get; set; }
        public string ControlId => controlId;
        public float CurrentScale => _rect != null ? _rect.localScale.x : 1f;
        public float CurrentOpacity => _canvasGroup != null ? _canvasGroup.alpha : 1f;

        public static event Action<CustomizableHudElement> OnSelectedInEditor;

        [Serializable]
        private struct HudLayoutData
        {
            public float x, y, scale, alpha;
        }

        private void Awake()
        {
            _rect = GetComponent<RectTransform>();
            _canvasGroup = GetComponent<CanvasGroup>();
            _rootCanvas = GetComponentInParent<Canvas>();

            _defaultAnchoredPos = _rect.anchoredPosition;
            _defaultScale = _rect.localScale;
            _defaultAlpha = _canvasGroup.alpha;

            LoadLayout();
        }

        public void OnPointerDown(PointerEventData eventData)
        {
            if (EditMode) OnSelectedInEditor?.Invoke(this);
        }

        public void OnDrag(PointerEventData eventData)
        {
            if (!EditMode || _rootCanvas == null) return;
            _rect.anchoredPosition += eventData.delta / _rootCanvas.scaleFactor;
        }

        public void SetScale(float scale)
        {
            float clamped = Mathf.Clamp(scale, minScale, maxScale);
            _rect.localScale = Vector3.one * clamped;
        }

        public void SetOpacity(float alpha)
        {
            _canvasGroup.alpha = Mathf.Clamp(alpha, 0.25f, 1f);
        }

        public void SaveLayout()
        {
            var data = new HudLayoutData
            {
                x = _rect.anchoredPosition.x,
                y = _rect.anchoredPosition.y,
                scale = _rect.localScale.x,
                alpha = _canvasGroup.alpha
            };
            PlayerPrefs.SetString($"HUD_{controlId}", JsonUtility.ToJson(data));
            PlayerPrefs.Save();
        }

        public void LoadLayout()
        {
            string key = $"HUD_{controlId}";
            if (!PlayerPrefs.HasKey(key)) return;

            var data = JsonUtility.FromJson<HudLayoutData>(PlayerPrefs.GetString(key));
            _rect.anchoredPosition = new Vector2(data.x, data.y);
            _rect.localScale = Vector3.one * Mathf.Clamp(data.scale, minScale, maxScale);
            _canvasGroup.alpha = Mathf.Clamp(data.alpha, 0.25f, 1f);
        }

        public void ResetToDefault()
        {
            _rect.anchoredPosition = _defaultAnchoredPos;
            _rect.localScale = _defaultScale;
            _canvasGroup.alpha = _defaultAlpha;
            PlayerPrefs.DeleteKey($"HUD_{controlId}");
        }
    }
}
