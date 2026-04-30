using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace Prototype4.World
{
    public class LightFlicker : MonoBehaviour
    {
        [Header("Normal Mode Settings")]
        [SerializeField]
        private float minIntensity = 1f;

        [SerializeField]
        private float maxIntensity = 1.5f;

        [SerializeField]
        private float flickerSpeed = 10f;

        [Header("Chaos Mode Settings (Last Stand)")]
        [SerializeField]
        private float chaosMinIntensity = 2.0f;

        [SerializeField]
        private float chaosMaxIntensity = 3.5f;

        [SerializeField]
        private float chaosSpeed = 25f;

        private Light2D myLight;
        private bool isChaosMode = false;
        private float originalFlickerSpeed;
        private bool disabled = false;

        void Awake()
        {
            originalFlickerSpeed = flickerSpeed;
        }

        void Start()
        {
            myLight = GetComponent<Light2D>();
            if (myLight != null)
            {
                myLight.shadowsEnabled = true;
                myLight.shadowIntensity = 1f;
            }
        }

        void Update()
        {
            if (myLight == null || disabled)
                return;

            float noise = Mathf.PerlinNoise(Time.time * flickerSpeed, 0);

            if (!isChaosMode)
                myLight.intensity = Mathf.Lerp(minIntensity, maxIntensity, noise);
            else
                myLight.intensity = Mathf.Lerp(chaosMinIntensity, chaosMaxIntensity, noise);
        }

        public void ActivateChaosMode()
        {
            isChaosMode = true;
            flickerSpeed = chaosSpeed;
        }

        public void DeactivateChaosMode()
        {
            isChaosMode = false;
            flickerSpeed = originalFlickerSpeed;
        }

        public void Disable()
        {
            disabled = true;
        }
    }
}
