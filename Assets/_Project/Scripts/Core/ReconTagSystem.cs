using System;
using System.Collections.Generic;
using UnityEngine;

namespace YemenTactical.Core
{
    public struct ReconTargetTag
    {
        public Transform Target;
        public float ExpireTime;
        public bool IsHighValue;
    }

    /// <summary>
    /// Shared tactical intel registry populated by Recon Drones, UAV support, or sniper spotting.
    /// Allows HUD/Minimap to highlight tagged hostiles even through desert sandstorms.
    /// </summary>
    public static class ReconTagSystem
    {
        private static readonly Dictionary<int, ReconTargetTag> ActiveTags = new Dictionary<int, ReconTargetTag>(32);

        public static event Action<Transform, float, bool> OnTargetTagged;

        public static void TagTarget(Transform target, float durationSeconds = 12f, bool isHighValue = false)
        {
            if (target == null) return;
            int id = target.GetInstanceID();
            float expire = Time.time + durationSeconds;

            ActiveTags[id] = new ReconTargetTag
            {
                Target = target,
                ExpireTime = expire,
                IsHighValue = isHighValue
            };

            OnTargetTagged?.Invoke(target, durationSeconds, isHighValue);
        }

        public static bool IsTagged(Transform target)
        {
            if (target == null) return false;
            if (!ActiveTags.TryGetValue(target.GetInstanceID(), out var tag)) return false;
            if (Time.time > tag.ExpireTime)
            {
                ActiveTags.Remove(target.GetInstanceID());
                return false;
            }
            return true;
        }

        public static void CollectActiveTags(List<ReconTargetTag> output)
        {
            output.Clear();
            float now = Time.time;
            foreach (var kv in ActiveTags)
            {
                if (kv.Value.Target != null && kv.Value.ExpireTime > now)
                    output.Add(kv.Value);
            }
        }
    }
}
