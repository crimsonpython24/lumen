using System;
using Prototype4.Core;
using Prototype4.World;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace Prototype4.Player
{
    public class PlayerLightSystem : MonoBehaviour
    {
        [Header("Light System (Health & Ammo)")]
        [SerializeField]
        private Light2D flashlight;

        [Tooltip("The logical max capacity (starts at 100)")]
        [SerializeField]
        private float maxLightEnergy = 100f;

        [Tooltip("How much energy is drained per shot")]
        [SerializeField]
        private float energyCostPerShot = 5f;

        [Tooltip("Energy cost multiplier when Shotgun effect is active")]
        [SerializeField]
        private float shotgunCostMultiplier = 1.5f;

        [Tooltip("How much energy decays per second")]
        [SerializeField]
        private float energyDecayRate = 1f;

        [Tooltip("Visual radius when energy is exactly 100")]
        [SerializeField]
        private float baseMaxLightRadius = 5f;

        [SerializeField]
        private float maxLightRadiusCap = 6f;

        [Tooltip("Floor fraction of base radius at 0 energy (0.33 = 33%)")]
        [SerializeField]
        private float minLightRadiusFraction = 0.33f;

        [Tooltip("Sharpness of logarithmic falloff (higher = steeper initial drop)")]
        [SerializeField]
        private float lightDecaySharpness = 7f;

        [Tooltip("How fast the visual radius transitions to the target (higher = snappier)")]
        [SerializeField]
        private float radiusTransitionSpeed = 12.5f;

        [Header("Visual Feedback (Vignette)")]
        [SerializeField]
        private Volume globalVolume;

        [Range(0f, 1f)]
        [SerializeField]
        private float fullBatteryIntensity = 0.45f;

        [Range(0f, 1f)]
        [SerializeField]
        private float emptyBatteryIntensity = 1.0f;

        [Range(0.01f, 1f)]
        [SerializeField]
        private float fixedSmoothness = 0.4f;

        [Header("References")]
        [SerializeField]
        private LightFlicker flickerScript;

        private float currentLightEnergy;
        private float targetLightRadius;
        private float lightCollectionMultiplier = 1f;
        private float batteryDropChanceBonus;
        private float magnetRange;
        private Vignette vignette;
        private Color originalLightColor;
        private bool isInLastStandMode;

        public float CurrentEnergy => currentLightEnergy;
        public float MaxEnergy => maxLightEnergy;
        public float LightRadius => flashlight != null ? flashlight.pointLightOuterRadius : 0f;
        public float BatteryDropChanceBonus => batteryDropChanceBonus;
        public float MagnetRange => magnetRange;
        public float EnergyCostPerShot => energyCostPerShot;
        public float ShotgunCostMultiplier => shotgunCostMultiplier;
        public bool IsEnergyDepleted => currentLightEnergy <= 0f;

        public event Action OnEnergyDepleted;

        public void Initialize(Camera mainCamera)
        {
            currentLightEnergy = maxLightEnergy;

            if (flashlight == null)
                flashlight = GetComponentInChildren<Light2D>();
            if (flickerScript == null)
                flickerScript = GetComponentInChildren<LightFlicker>();

            if (flashlight != null)
            {
                if (baseMaxLightRadius == 0)
                    baseMaxLightRadius = flashlight.pointLightOuterRadius;
                originalLightColor = flashlight.color;
            }

            if (globalVolume == null)
                globalVolume = FindFirstObjectByType<Volume>();

            if (globalVolume != null && globalVolume.profile.TryGet(out Vignette v))
            {
                vignette = v;
                vignette.active = true;
                vignette.rounded.Override(true);
            }

            UpdateVisualLightRadius();
            if (flashlight != null)
                flashlight.pointLightOuterRadius = targetLightRadius;
        }

        public void Tick(bool isWaveActive)
        {
            if (!isWaveActive || isInLastStandMode)
                return;

            if (currentLightEnergy > 0)
            {
                currentLightEnergy -= energyDecayRate * Time.deltaTime;
                if (currentLightEnergy < 0)
                    currentLightEnergy = 0;
                UpdateVisualLightRadius();
                CheckDepletion();
            }
        }

        public void UpdateVignette(Camera mainCamera)
        {
            if (vignette == null || flashlight == null || mainCamera == null)
                return;

            if (isInLastStandMode)
            {
                if (vignette.active)
                    vignette.active = false;
                return;
            }

            if (!vignette.active)
                vignette.active = true;

            Vector2 lightScreenPos = mainCamera.WorldToViewportPoint(flashlight.transform.position);
            vignette.center.Override(lightScreenPos);

            float batteryPercentage = Mathf.Clamp01(currentLightEnergy / maxLightEnergy);
            float currentIntensity = Mathf.Lerp(
                emptyBatteryIntensity,
                fullBatteryIntensity,
                batteryPercentage
            );

            vignette.intensity.Override(currentIntensity);
            vignette.smoothness.Override(fixedSmoothness);
        }

        public float ConsumeEnergy(float amount)
        {
            if (isInLastStandMode)
                return 0f;

            currentLightEnergy -= amount;
            if (currentLightEnergy < 0)
                currentLightEnergy = 0;
            UpdateVisualLightRadius();
            CheckDepletion();
            return amount;
        }

        public void TakeDamage(float amount)
        {
            if (isInLastStandMode)
                return;

            currentLightEnergy -= amount;
            if (currentLightEnergy < 0)
                currentLightEnergy = 0;
            UpdateVisualLightRadius();
            CheckDepletion();
        }

        public void RestoreLight(float amount)
        {
            if (isInLastStandMode)
                return;

            currentLightEnergy = Mathf.Min(currentLightEnergy + amount, maxLightEnergy);
            UpdateVisualLightRadius();
        }

        public void RefillToMax()
        {
            if (vignette != null)
                vignette.active = true;
            currentLightEnergy = maxLightEnergy;
            UpdateVisualLightRadius();
        }

        public void AddBaseLight(float amount)
        {
            maxLightEnergy += amount;
            baseMaxLightRadius += amount * 0.05f;
            baseMaxLightRadius = Mathf.Min(baseMaxLightRadius, maxLightRadiusCap);
            currentLightEnergy = maxLightEnergy;
            UpdateVisualLightRadius();
        }

        public void AddLightCollection(float amount) => lightCollectionMultiplier += amount;

        public void AddBatteryDropChance(float amount) => batteryDropChanceBonus += amount;

        public void AddMagnetism(float amount) => magnetRange += amount;

        public float GetCollectionMultiplier() => lightCollectionMultiplier;

        public void EnterLastStandMode(float revealRadius, Color lastStandColor)
        {
            isInLastStandMode = true;

            if (vignette != null)
            {
                vignette.intensity.Override(0f);
                vignette.active = false;
            }

            if (flashlight != null)
            {
                flashlight.pointLightOuterRadius = revealRadius;
                flashlight.color = lastStandColor;
            }

            if (flickerScript != null)
                flickerScript.ActivateChaosMode();
        }

        public void ExitLastStandMode(float recoverEnergy)
        {
            isInLastStandMode = false;

            if (vignette != null)
                vignette.active = true;

            currentLightEnergy = recoverEnergy;

            if (flashlight != null)
                flashlight.color = originalLightColor;
            if (flickerScript != null)
                flickerScript.DeactivateChaosMode();

            UpdateVisualLightRadius();
        }

        public void DisableLight()
        {
            if (flickerScript != null)
                flickerScript.Disable();
            if (flashlight != null)
                flashlight.intensity = 0;
        }

        private void LateUpdate()
        {
            if (isInLastStandMode || flashlight == null)
                return;

            flashlight.pointLightOuterRadius = Mathf.Lerp(
                flashlight.pointLightOuterRadius,
                targetLightRadius,
                Time.deltaTime * radiusTransitionSpeed
            );
        }

        private void UpdateVisualLightRadius()
        {
            if (isInLastStandMode || flashlight == null)
                return;

            float energyPercent = Mathf.Clamp01(currentLightEnergy / maxLightEnergy);
            float logFactor =
                Mathf.Log(1f + lightDecaySharpness * (1f - energyPercent))
                / Mathf.Log(1f + lightDecaySharpness);
            float radiusPercent = 1f - (1f - minLightRadiusFraction) * logFactor;

            targetLightRadius = radiusPercent * baseMaxLightRadius;
        }

        private void CheckDepletion()
        {
            if (currentLightEnergy <= 0)
            {
                currentLightEnergy = 0;
                OnEnergyDepleted?.Invoke();
            }
        }
    }
}
