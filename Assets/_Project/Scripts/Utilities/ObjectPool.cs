using System.Collections.Generic;
using UnityEngine;

namespace PereNoelDash
{
    /// <summary>
    /// Pool d'objets simple pour obstacles/collectibles : réutilise les instances
    /// au lieu d'Instantiate/Destroy (zéro allocation en régime de croisière).
    /// </summary>
    public class ObjectPool<T> where T : Component
    {
        private readonly T _prefab;
        private readonly Transform _parent;
        private readonly Stack<T> _available = new Stack<T>();
        private readonly List<T> _active = new List<T>();

        public int ActiveCount { get { return _active.Count; } }
        public int AvailableCount { get { return _available.Count; } }

        public ObjectPool(T prefab, Transform parent = null, int initialSize = 0)
        {
            _prefab = prefab;
            _parent = parent;
            for (int i = 0; i < initialSize; i++)
                _available.Push(CreateInstance());
        }

        private T CreateInstance()
        {
            T instance = Object.Instantiate(_prefab, _parent);
            instance.gameObject.SetActive(false);
            return instance;
        }

        public T Get(Vector3 position, Quaternion rotation)
        {
            T instance = _available.Count > 0 ? _available.Pop() : CreateInstance();
            Transform tr = instance.transform;
            tr.SetPositionAndRotation(position, rotation);
            instance.gameObject.SetActive(true);
            _active.Add(instance);
            return instance;
        }

        public T Get()
        {
            return Get(Vector3.zero, Quaternion.identity);
        }

        public void Release(T instance)
        {
            if (instance == null) return;
            if (!_active.Remove(instance)) return; // déjà libéré : ignorer
            instance.gameObject.SetActive(false);
            _available.Push(instance);
        }

        /// <summary>Libère toutes les instances actives (reset de course).</summary>
        public void ReleaseAll()
        {
            for (int i = _active.Count - 1; i >= 0; i--)
            {
                T instance = _active[i];
                if (instance != null)
                {
                    instance.gameObject.SetActive(false);
                    _available.Push(instance);
                }
            }
            _active.Clear();
        }
    }
}
