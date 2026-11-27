using System.Collections.Generic;
using UnityEngine;

namespace YemenTactical.AI
{
    /// <summary>
    /// Marks a tactical cover position in Old Sana'a alleys, Shibam walls, Aden containers, or Taiz rocks.
    /// </summary>
    public class CoverPoint : MonoBehaviour
    {
        [Tooltip("Direction the cover wall faces (towards the expected enemy threat).")]
        [SerializeField] private Vector3 coverNormalLocal = Vector3.forward;
        public bool IsLowCover = true;

        private GameObject _occupant;
        public bool IsOccupied => _occupant != null;
        public Vector3 CoverNormalWorld => transform.TransformDirection(coverNormalLocal).normalized;

        private void OnEnable() => CoverRegistry.Register(this);
        private void OnDisable() => CoverRegistry.Unregister(this);

        public bool TryReserve(GameObject agent)
        {
            if (_occupant != null && _occupant != agent) return false;
            _occupant = agent;
            return true;
        }

        public void Release(GameObject agent)
        {
            if (_occupant == agent) _occupant = null;
        }

        public bool ProtectsFrom(Vector3 threatPosition)
        {
            Vector3 toThreat = (threatPosition - transform.position).normalized;
            return Vector3.Dot(CoverNormalWorld, toThreat) > 0.45f;
        }

#if UNITY_EDITOR
        private void OnDrawGizmosSelected()
        {
            Gizmos.color = IsOccupied ? Color.red : Color.cyan;
            Gizmos.DrawWireSphere(transform.position + Vector3.up * 0.5f, 0.35f);
            Gizmos.DrawRay(transform.position + Vector3.up * 0.5f, CoverNormalWorld * 1.2f);
        }
#endif
    }

    public static class CoverRegistry
    {
        private static readonly List<CoverPoint> Points = new List<CoverPoint>(128);

        public static void Register(CoverPoint cp)
        {
            if (cp != null && !Points.Contains(cp)) Points.Add(cp);
        }

        public static void Unregister(CoverPoint cp) => Points.Remove(cp);

        public static CoverPoint FindBestCover(GameObject agent, Vector3 agentPos, Vector3 threatPos, float maxRadius = 24f)
        {
            CoverPoint best = null;
            float bestScore = float.MinValue;
            float maxRadiusSqr = maxRadius * maxRadius;

            for (int i = 0; i < Points.Count; i++)
            {
                var cp = Points[i];
                if (cp == null || cp.IsOccupied || !cp.ProtectsFrom(threatPos)) continue;

                float distToAgentSqr = (cp.transform.position - agentPos).sqrMagnitude;
                if (distToAgentSqr > maxRadiusSqr) continue;

                float distToThreat = Vector3.Distance(cp.transform.position, threatPos);
                if (distToThreat < 5.5f) continue;

                float score = -Mathf.Sqrt(distToAgentSqr) + Mathf.Clamp(distToThreat, 0f, 22f) * 0.4f;
                if (score > bestScore)
                {
                    bestScore = score;
                    best = cp;
                }
            }

            if (best != null && best.TryReserve(agent)) return best;
            return null;
        }
    }
}
