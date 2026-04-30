using System;
using System.Collections;
using UnityEngine;

namespace Prototype4.Player
{
    public class PlayerLastStand : MonoBehaviour
    {
        [Header("Last Stand Settings")]
        [SerializeField]
        private bool lastStandEnabled = true;

        [SerializeField]
        private float mapRevealRadius = 12f;

        [SerializeField]
        private Color lastStandColor = Color.red;

        [SerializeField]
        private int shotLimit = 3;

        [SerializeField]
        private float duration = 5f;

        private PlayerLightSystem lightSystem;
        private bool isActive;
        private bool hasUsedThisWave;
        private int shotsFired;
        private float endTime;
        private Coroutine deathCoroutine;

        public bool IsActive => isActive;
        public float EndTime => endTime;

        public event Action OnExpired;

        public void Initialize(PlayerLightSystem system)
        {
            lightSystem = system;
        }

        public bool TryStart()
        {
            if (isActive || !lastStandEnabled || hasUsedThisWave)
                return false;

            isActive = true;
            hasUsedThisWave = true;
            shotsFired = 0;

            lightSystem.EnterLastStandMode(mapRevealRadius, lastStandColor);

            endTime = Time.time + duration;
            deathCoroutine = StartCoroutine(DeathTimer());
            return true;
        }

        public bool CanShoot()
        {
            return isActive && shotsFired < shotLimit;
        }

        public void RecordShot()
        {
            shotsFired++;
        }

        public void Recover(float energyAmount)
        {
            if (!isActive)
                return;

            Cancel();
            isActive = false;
            lightSystem.ExitLastStandMode(energyAmount);
        }

        public void ForceEnd()
        {
            if (!isActive)
                return;

            Cancel();
            isActive = false;
            lightSystem.ExitLastStandMode(lightSystem.MaxEnergy);
        }

        public void ResetForNewWave()
        {
            hasUsedThisWave = false;
        }

        public void Cancel()
        {
            if (deathCoroutine != null)
            {
                StopCoroutine(deathCoroutine);
                deathCoroutine = null;
            }
        }

        private IEnumerator DeathTimer()
        {
            yield return new WaitForSeconds(duration);
            OnExpired?.Invoke();
        }
    }
}
