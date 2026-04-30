using System.Collections;
using Prototype4.Combat;
using Prototype4.World;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Prototype4.Player
{
    [RequireComponent(typeof(PlayerLightSystem))]
    [RequireComponent(typeof(PlayerLastStand))]
    public class PlayerController : MonoBehaviour
    {
        [Header("Movement")]
        [SerializeField]
        private float moveSpeed = 5f;

        [Header("Camera Follow")]
        [SerializeField]
        private float cameraFollowSpeed = 8f;

        [Header("Weapon")]
        [SerializeField]
        private float weaponOffsetAngle = 180f;

        [SerializeField]
        private Transform weaponPivot;

        [SerializeField]
        private SpriteRenderer weaponRenderer;

        [SerializeField]
        private Gun gun;

        [Header("Combat Feedback")]
        [SerializeField]
        private float knockbackForce = 15f;

        [SerializeField]
        private float knockbackDuration = 0.2f;

        [SerializeField]
        private float invulnerabilityDuration = 0.5f;

        [SerializeField]
        private float blinkInterval = 0.1f;

        [Header("Audio")]
        [SerializeField]
        private AudioSource batteryAudioSource;

        [SerializeField]
        private AudioSource damageAudioSource;

        [Header("References")]
        [SerializeField]
        private Transform bodyTransform;

        [SerializeField]
        private Animator bodyAnimator;

        [SerializeField]
        private Camera mainCamera;

        [Header("Currency")]
        [SerializeField]
        private int batteryCurrency = 10;

        private PlayerLightSystem lightSystem;
        private PlayerLastStand lastStand;

        private Rigidbody2D rb;
        private SpriteRenderer bodyRenderer;

        private Vector2 movement;
        private Vector2 mousePos;
        private Vector2 knockbackDir;
        private Vector3 initialBodyScale;
        private Vector3 initialWeaponScale;

        private bool isPlayerDead;
        private bool isInvulnerable;
        private bool isKnockedBack;
        private bool freezeWeapon;
        private bool inputDisabled;
        private bool hasShield;

        public float CurrentLightEnergy => lightSystem != null ? lightSystem.CurrentEnergy : 0f;
        public float MaxLightEnergy => lightSystem != null ? lightSystem.MaxEnergy : 100f;
        public bool IsLastStand => lastStand != null && lastStand.IsActive;
        public int BatteryCurrency => batteryCurrency;
        public float BatteryDropChanceBonus =>
            lightSystem != null ? lightSystem.BatteryDropChanceBonus : 0f;
        public float MagnetRange => lightSystem != null ? lightSystem.MagnetRange : 0f;
        public float LastStandEndTime => lastStand != null ? lastStand.EndTime : 0f;
        public float LightRadius => lightSystem != null ? lightSystem.LightRadius : 0f;
        public Gun Gun => gun;
        public PlayerLightSystem LightSystem => lightSystem;

        public void SetFreezeWeapon(bool value) => freezeWeapon = value;

        public void SetInputDisabled(bool value) => inputDisabled = value;

        public void ActivateShield() => hasShield = true;

        void OnEnable()
        {
            GameEvents.OnEnemyKilled += HandleEnemyKilled;
        }

        void OnDisable()
        {
            GameEvents.OnEnemyKilled -= HandleEnemyKilled;
        }

        void HandleEnemyKilled(Enemy enemy)
        {
            if (lightSystem != null)
                lightSystem.RestoreLight(
                    enemy.LightGivenOnDeath * lightSystem.GetCollectionMultiplier()
                );
        }

        void Start()
        {
            rb = GetComponent<Rigidbody2D>();
            rb.gravityScale = 0f;
            rb.collisionDetectionMode = CollisionDetectionMode2D.Continuous;
            rb.constraints = RigidbodyConstraints2D.FreezeRotation;

            if (bodyTransform != null)
            {
                initialBodyScale = bodyTransform.localScale;
                bodyRenderer = bodyTransform.GetComponent<SpriteRenderer>();
            }
            if (weaponPivot != null)
                initialWeaponScale = weaponPivot.localScale;

            if (mainCamera == null)
                mainCamera = Camera.main;

            if (mainCamera != null)
            {
                mainCamera.clearFlags = CameraClearFlags.SolidColor;
                mainCamera.backgroundColor = new Color(0.01f, 0.01f, 0.02f, 1f);
            }

            lightSystem = GetComponent<PlayerLightSystem>();
            if (lightSystem == null)
                lightSystem = gameObject.AddComponent<PlayerLightSystem>();
            lightSystem.Initialize(mainCamera);
            lightSystem.OnEnergyDepleted += HandleEnergyDepleted;

            lastStand = GetComponent<PlayerLastStand>();
            if (lastStand == null)
                lastStand = gameObject.AddComponent<PlayerLastStand>();
            lastStand.Initialize(lightSystem);
            lastStand.OnExpired += Die;
        }

        void OnDestroy()
        {
            if (lightSystem != null)
                lightSystem.OnEnergyDepleted -= HandleEnergyDepleted;
            if (lastStand != null)
                lastStand.OnExpired -= Die;
        }

        void Update()
        {
            if (isPlayerDead || Time.timeScale == 0f)
                return;

            bool waveActive = WaveSpawner.Instance != null && WaveSpawner.Instance.IsWaveActive;
            lightSystem?.Tick(waveActive);
            lightSystem?.UpdateVignette(mainCamera);

            if (!inputDisabled)
            {
                HandleInput();
                HandleAnimation();
                HandleWeapon();
            }
        }

        void FixedUpdate()
        {
            if (isPlayerDead || inputDisabled || Time.timeScale == 0f)
                return;

            Vector2 nextPosition;

            if (isKnockedBack)
                nextPosition = rb.position + knockbackDir * knockbackForce * Time.fixedDeltaTime;
            else
                nextPosition = rb.position + movement * moveSpeed * Time.fixedDeltaTime;

            if (MapGenerator.Instance != null)
                nextPosition = MapGenerator.ClampToMap(nextPosition);

            rb.MovePosition(nextPosition);
        }

        void LateUpdate()
        {
            if (mainCamera == null)
                return;

            Vector3 targetPos = transform.position;
            targetPos.z = mainCamera.transform.position.z;
            mainCamera.transform.position = Vector3.Lerp(
                mainCamera.transform.position,
                targetPos,
                Time.deltaTime * cameraFollowSpeed
            );
        }

        public void TakeDamage(float damageAmount, Transform damageSource = null)
        {
            if (isPlayerDead || isInvulnerable)
                return;

            if (hasShield)
            {
                hasShield = false;
                return;
            }

            if (damageAudioSource != null)
                damageAudioSource.Play();

            StartCoroutine(DamageFeedbackRoutine(damageSource));

            if (IsLastStand)
            {
                Die();
                return;
            }

            lightSystem?.TakeDamage(damageAmount);
        }

        IEnumerator DamageFeedbackRoutine(Transform damageSource)
        {
            isInvulnerable = true;

            if (damageSource != null)
            {
                isKnockedBack = true;
                knockbackDir = (transform.position - damageSource.position).normalized;
            }

            float timer = 0f;
            while (timer < invulnerabilityDuration)
            {
                if (bodyRenderer != null)
                    bodyRenderer.enabled = !bodyRenderer.enabled;
                if (weaponRenderer != null)
                    weaponRenderer.enabled = !weaponRenderer.enabled;

                yield return new WaitForSeconds(blinkInterval);
                timer += blinkInterval;

                if (timer >= knockbackDuration && isKnockedBack)
                    isKnockedBack = false;
            }

            isKnockedBack = false;
            isInvulnerable = false;
            if (bodyRenderer != null)
                bodyRenderer.enabled = true;
            if (weaponRenderer != null)
                weaponRenderer.enabled = true;
        }

        void HandleEnergyDepleted()
        {
            if (lastStand != null && lastStand.TryStart())
                return;
            Die();
        }

        void Shoot()
        {
            bool waveActive = WaveSpawner.Instance != null && WaveSpawner.Instance.IsWaveActive;
            if (!waveActive)
                return;

            if (IsLastStand)
            {
                if (lastStand.CanShoot())
                {
                    lastStand.RecordShot();
                    gun?.FireBullet(mousePos);
                }
                return;
            }

            if (lightSystem == null || lightSystem.CurrentEnergy <= 0)
                return;

            float actualCost = lightSystem.EnergyCostPerShot;
            if (gun != null && gun.HasState(Bullet.BulletEffect.Shotgun))
                actualCost *= lightSystem.ShotgunCostMultiplier;

            lightSystem.ConsumeEnergy(actualCost);
            gun?.FireBullet(mousePos);
        }

        void HandleInput()
        {
            if (Keyboard.current != null)
            {
                float x =
                    Keyboard.current.dKey.isPressed ? 1
                    : Keyboard.current.aKey.isPressed ? -1
                    : 0;
                float y =
                    Keyboard.current.wKey.isPressed ? 1
                    : Keyboard.current.sKey.isPressed ? -1
                    : 0;
                movement = new Vector2(x, y);
                if (movement.sqrMagnitude > 1f)
                    movement.Normalize();
            }

            if (Mouse.current != null)
            {
                mousePos = mainCamera.ScreenToWorldPoint(Mouse.current.position.ReadValue());
                if (Mouse.current.leftButton.wasPressedThisFrame)
                    Shoot();
            }
        }

        void HandleAnimation()
        {
            if (bodyAnimator)
                bodyAnimator.SetFloat("Speed", movement.magnitude);
            if (movement.x != 0)
            {
                float facing = movement.x > 0 ? 1 : -1;
                bodyTransform.localScale = new Vector3(
                    facing * Mathf.Abs(initialBodyScale.x),
                    initialBodyScale.y,
                    initialBodyScale.z
                );
            }
        }

        void HandleWeapon()
        {
            if (freezeWeapon)
                return;

            Vector2 dir = mousePos - (Vector2)weaponPivot.position;
            float angle = Mathf.Atan2(dir.y, dir.x) * Mathf.Rad2Deg;
            weaponPivot.rotation = Quaternion.Euler(0, 0, angle + weaponOffsetAngle);

            float yScale = (Mathf.Abs(angle) > 90) ? -1 : 1;
            weaponPivot.localScale = new Vector3(
                initialWeaponScale.x,
                yScale * initialWeaponScale.y,
                initialWeaponScale.z
            );

            if (weaponRenderer != null)
                weaponRenderer.sortingOrder = (mousePos.y > weaponPivot.position.y) ? 1 : 3;
        }

        void Die()
        {
            if (isPlayerDead)
                return;

            lastStand?.Cancel();
            isPlayerDead = true;
            lightSystem?.DisableLight();
            GameEvents.PlayerDied();
        }

        public void AddBatteryCurrency(int amount) => batteryCurrency += amount;

        public void SpendBatteryCurrency(int amount) =>
            batteryCurrency = Mathf.Max(0, batteryCurrency - amount);

        public void PlayBatterySound()
        {
            if (batteryAudioSource != null)
                batteryAudioSource.Play();
        }

        public void AddSpeed(float amount) => moveSpeed += amount;

        public void RestoreLight(float amount) => lightSystem?.RestoreLight(amount);

        public void AddBaseLight(float amount) => lightSystem?.AddBaseLight(amount);

        public void AddLightCollection(float amount) => lightSystem?.AddLightCollection(amount);

        public void AddBatteryDropChance(float amount) => lightSystem?.AddBatteryDropChance(amount);

        public void AddMagnetism(float amount) => lightSystem?.AddMagnetism(amount);

        public void RecoverFromLastStand(float recoverEnergyAmount)
        {
            lastStand?.Recover(recoverEnergyAmount);
        }

        public void RefillLightToMax()
        {
            if (IsLastStand)
                lastStand.ForceEnd();
            lightSystem?.RefillToMax();
        }

        public void ResetLastStandChance()
        {
            lastStand?.ResetForNewWave();
        }
    }
}
