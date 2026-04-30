using UnityEngine;

namespace Prototype4.Core
{
    public class DespawningEffect : MonoBehaviour
    {
        [SerializeField]
        private float lifeTime = 2f;

        private void Start()
        {
            Destroy(gameObject, lifeTime);
        }
    }
}
