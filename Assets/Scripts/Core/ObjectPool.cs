using System.Collections.Generic;
using UnityEngine;

namespace Prototype4.Core
{
    public class ObjectPool<T>
        where T : Component
    {
        private readonly T prefab;
        private readonly Transform parent;
        private readonly Stack<T> inactive = new Stack<T>();
        private readonly List<T> active = new List<T>();

        public IReadOnlyList<T> Active => active;
        public int ActiveCount => active.Count;
        public int InactiveCount => inactive.Count;

        public ObjectPool(T prefab, int prewarm = 0, Transform parent = null)
        {
            this.prefab = prefab;
            this.parent = parent;

            for (int i = 0; i < prewarm; i++)
            {
                T obj = Object.Instantiate(prefab, parent);
                obj.gameObject.SetActive(false);
                inactive.Push(obj);
            }
        }

        public T Get(Vector3 position, Quaternion rotation)
        {
            T obj;
            if (inactive.Count > 0)
            {
                obj = inactive.Pop();
                obj.transform.SetPositionAndRotation(position, rotation);
                obj.gameObject.SetActive(true);
            }
            else
            {
                obj = Object.Instantiate(prefab, position, rotation, parent);
            }

            active.Add(obj);
            return obj;
        }

        public void Release(T obj)
        {
            if (obj == null)
                return;

            obj.gameObject.SetActive(false);
            active.Remove(obj);
            inactive.Push(obj);
        }

        public void ReleaseAll()
        {
            for (int i = active.Count - 1; i >= 0; i--)
            {
                T obj = active[i];
                if (obj != null)
                {
                    obj.gameObject.SetActive(false);
                    inactive.Push(obj);
                }
            }
            active.Clear();
        }
    }
}
