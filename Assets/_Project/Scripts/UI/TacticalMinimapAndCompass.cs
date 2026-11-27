using System.Collections.Generic;
using TMPro;
using UnityEngine;
using YemenTactical.Core;

namespace YemenTactical.UI
{
    /// <summary>
    /// Lightweight mobile-friendly rotating Tactical Minimap + bilingual Compass Bar.
    /// Renders player heading and ReconTagSystem hostile markers with zero per-frame allocations.
    /// </summary>
    public class TacticalMinimapAndCompass : MonoBehaviour
    {
        [Header("References")]
        [SerializeField] private Transform playerTransform;
        [SerializeField] private TMP_Text compassHeadingText;
        [SerializeField] private RectTransform minimapContainer;
        [SerializeField] private RectTransform enemyBlipPrefab;
        [SerializeField] private float radarRangeMeters = 65f;
        [SerializeField] private int maxBlips = 16;

        private readonly List<ReconTargetTag> _activeTags = new List<ReconTargetTag>(32);
        private readonly List<RectTransform> _blipPool = new List<RectTransform>(16);

        private void Awake()
        {
            if (enemyBlipPrefab != null && minimapContainer != null)
            {
                for (int i = 0; i < maxBlips; i++)
                {
                    var blip = Instantiate(enemyBlipPrefab, minimapContainer);
                    blip.gameObject.SetActive(false);
                    _blipPool.Add(blip);
                }
            }
        }

        private void LateUpdate()
        {
            if (playerTransform == null)
            {
                var p = GameObject.FindGameObjectWithTag("Player");
                if (p != null) playerTransform = p.transform;
                else return;
            }

            UpdateCompass();
            UpdateReconBlips();
        }

        private void UpdateCompass()
        {
            if (compassHeadingText == null) return;
            float yaw = Mathf.Repeat(playerTransform.eulerAngles.y, 360f);
            bool isAr = LocalizationManager.Instance != null && LocalizationManager.Instance.IsRightToLeft;

            string cardinal = yaw switch
            {
                >= 337.5f or < 22.5f => isAr ? "ش" : "N",
                < 67.5f => isAr ? "ش.ق" : "NE",
                < 112.5f => isAr ? "شرق" : "E",
                < 157.5f => isAr ? "ج.ق" : "SE",
                < 202.5f => isAr ? "ج" : "S",
                < 247.5f => isAr ? "ج.غ" : "SW",
                < 292.5f => isAr ? "غرب" : "W",
                _ => isAr ? "ش.غ" : "NW"
            };

            compassHeadingText.text = $"{Mathf.RoundToInt(yaw):000}°  {cardinal}";
        }

        private void UpdateReconBlips()
        {
            if (minimapContainer == null || _blipPool.Count == 0) return;

            ReconTagSystem.CollectActiveTags(_activeTags);
            float mapRadiusPx = minimapContainer.rect.width * 0.45f;
            float playerYawRad = playerTransform.eulerAngles.y * Mathf.Deg2Rad;
            float cos = Mathf.Cos(playerYawRad);
            float sin = Mathf.Sin(playerYawRad);

            int used = 0;
            for (int i = 0; i < _activeTags.Count && used < _blipPool.Count; i++)
            {
                var target = _activeTags[i].Target;
                if (target == null) continue;

                Vector3 delta = target.position - playerTransform.position;
                Vector2 flat = new Vector2(delta.x, delta.z);
                if (flat.magnitude > radarRangeMeters) continue;

                // Rotate world offset into player-heading-up minimap space
                float rx = flat.x * cos - flat.y * sin;
                float ry = flat.x * sin + flat.y * cos;
                Vector2 normalized = new Vector2(rx, ry) / radarRangeMeters;

                var blip = _blipPool[used++];
                blip.gameObject.SetActive(true);
                blip.anchoredPosition = normalized * mapRadiusPx;
            }

            for (int i = used; i < _blipPool.Count; i++)
                _blipPool[i].gameObject.SetActive(false);
        }
    }
}
