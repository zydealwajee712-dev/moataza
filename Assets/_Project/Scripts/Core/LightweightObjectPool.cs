using System.Collections.Generic;
using UnityEngine;

namespace YemenTactical.Core
{
    /// <summary>
    /// Zero-GC mobile Object Pool for bullets, shell casings, muzzle flashes, and impact VFX.
    /// </summary>
    public class LightweightObjectPool : MonoBehaviour
    {
        public static LightweightObjectPool Instance { get; private set; }

        private readonly Dictionary<int, Queue<GameObject>> _pools = new Dictionary<int, Queue<GameObject>>(32);
        private readonly Dictionary<GameObject, int> _instanceToPrefabId = new Dictionary<GameObject, int>(256);

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;
            DontDestroyOnLoad(gameObject);
        }

        public void Prewarm(GameObject prefab, int count)
        {
            if (prefab == null || count <= 0) return;

            int key = prefab.GetInstanceID();
            if (!_pools.TryGetValue(key, out var queue))
            {
                queue = new Queue<GameObject>(count);
                _pools[key] = queue;
            }

            for (int i = 0; i < count; i++)
            {
                GameObject obj = Instantiate(prefab, transform);
                obj.SetActive(false);
                _instanceToPrefabId[obj] = key;
                queue.Enqueue(obj);
            }
        }

        public GameObject Spawn(GameObject prefab, Vector3 position, Quaternion rotation)
        {
            if (prefab == null) return null;

            int key = prefab.GetInstanceID();
            if (!_pools.TryGetValue(key, out var queue))
            {
                queue = new Queue<GameObject>(16);
                _pools[key] = queue;
            }

            GameObject obj = queue.Count > 0 ? queue.Dequeue() : Instantiate(prefab);
            _instanceToPrefabId[obj] = key;
            obj.transform.SetParent(null);
            obj.transform.SetPositionAndRotation(position, rotation);
            obj.SetActive(true);
            return obj;
        }

        public void Despawn(GameObject obj)
        {
            if (obj == null) return;

            if (!_instanceToPrefabId.TryGetValue(obj, out int key))
            {
                Destroy(obj);
                return;
            }

            obj.SetActive(false);
            obj.transform.SetParent(transform);
            _pools[key].Enqueue(obj);
        }
    }
}
