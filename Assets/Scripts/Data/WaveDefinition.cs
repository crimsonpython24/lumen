using UnityEngine;

namespace Prototype4.Data
{
    [CreateAssetMenu(fileName = "NewWave", menuName = "Prototype4/Wave Definition")]
    public class WaveDefinition : ScriptableObject
    {
        [SerializeField]
        private string waveName;

        [SerializeField]
        private float duration = 40f;

        [SerializeField]
        private float spawnRate = 1f;

        public string WaveName => waveName;
        public float Duration => duration;
        public float SpawnRate => spawnRate;
    }
}
