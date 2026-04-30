using System.Collections;
using Prototype4.Player;
using Prototype4.World;
using UnityEngine;
using UnityEngine.AI;
using Random = UnityEngine.Random;

namespace Prototype4.Combat
{
    public class Enemy : MonoBehaviour, IDamageable
    {
        [Header("Stats")]
        [SerializeField]
        private int health = 3;

        [Header("Big Enemy Variant")]
        [SerializeField]
        private bool isBigEnemy = false;

        [Tooltip("How much smaller it gets when hit (e.g., 0.6 is 60% of its big size)")]
        [SerializeField]
        private float shrunkScaleMultiplier = 0.6f;

        [Tooltip("How much faster it gets after shedding its big size")]
        [SerializeField]
        private float shrunkSpeedMultiplier = 1.25f;

        [Header("Loot Settings")]
        [SerializeField]
        private GameObject batteryPrefab;

        [Range(0f, 1f)]
        [SerializeField]
        private float minDropRate = 0.05f;

        [Range(0f, 1f)]
        [SerializeField]
        private float maxDropRate = 0.80f;

        [Header("Light Reward")]
        [SerializeField]
        private float lightGivenOnDeath = 1.5f;

        [Header("Death Animation")]
        [SerializeField]
        private float corpseDisplayTime = 0.5f;

        [SerializeField]
        private float poofDuration = 0.3f;

        [Header("References")]
        [SerializeField]
        private Animator animator;

        [Header("Combat Settings")]
        [SerializeField]
        private float damageToPlayer = 20f;

        [Header("Death Shake")]
        [SerializeField]
        private float deathShakeDuration = 0.2f;

        [SerializeField]
        private float deathShakeMagnitude = 0.3f;

        public float LightGivenOnDeath => lightGivenOnDeath;
        public bool IsDead => isDead;
        public bool IsFrozen => isFrozen;

        protected Transform playerTransform;
        protected PlayerController playerScript;
        private bool isDead = false;
        private bool isFrozen = false;
        protected bool hasShrunk = false;
        protected Collider2D myCollider;
        protected Vector3 initialScale;
        protected SpriteRenderer spriteRenderer;

        protected NavMeshAgent navMeshAgent;

        protected virtual void Start()
        {
            initialScale = transform.localScale;
            myCollider = GetComponent<Collider2D>();
            spriteRenderer = GetComponentInChildren<SpriteRenderer>();
            navMeshAgent = GetComponent<NavMeshAgent>();
            if (navMeshAgent != null)
            {
                navMeshAgent.updateRotation = false;
                navMeshAgent.updateUpAxis = false;
            }

            GameObject playerObj = GameObject.FindGameObjectWithTag("Player");
            if (playerObj != null)
            {
                playerTransform = playerObj.transform;
                playerScript = playerObj.GetComponent<PlayerController>();
            }
        }

        void Update()
        {
            if (isDead || isFrozen || playerTransform == null)
                return;

            UpdateMovement();
            UpdateRotation();
        }

        protected virtual void UpdateMovement()
        {
            if (navMeshAgent != null)
                navMeshAgent.destination = playerTransform.position;
        }

        private void UpdateRotation()
        {
            Vector2 currentPos = transform.position;
            float faceX = playerTransform.position.x;
            if (faceX > currentPos.x)
                transform.localScale = new Vector3(
                    Mathf.Abs(initialScale.x),
                    initialScale.y,
                    initialScale.z
                );
            else
                transform.localScale = new Vector3(
                    -Mathf.Abs(initialScale.x),
                    initialScale.y,
                    initialScale.z
                );
        }

        public virtual void Freeze()
        {
            isFrozen = true;
            if (navMeshAgent != null)
                navMeshAgent.isStopped = true;
        }

        protected virtual void OnCollisionEnter2D(Collision2D collision)
        {
            if (isDead || isFrozen)
                return;

            if (collision.gameObject.CompareTag("Player"))
            {
                if (playerScript != null)
                {
                    playerScript.TakeDamage(damageToPlayer, transform);
                }
            }
        }

        public void TakeDamage(int damage)
        {
            if (isDead)
                return;

            if (isBigEnemy && !hasShrunk)
            {
                hasShrunk = true;

                initialScale *= shrunkScaleMultiplier;

                if (navMeshAgent != null)
                    navMeshAgent.speed *= shrunkSpeedMultiplier;

                StartCoroutine(DamageFlash());

                return;
            }

            health -= damage;

            if (health <= 0)
            {
                Die();
            }
            else
            {
                StartCoroutine(DamageFlash());
            }
        }

        IEnumerator DamageFlash()
        {
            if (spriteRenderer != null)
            {
                Color originalColor = spriteRenderer.color;
                spriteRenderer.color = new Color(1f, 0.4f, 0.4f, 1f);
                yield return new WaitForSecondsRealtime(0.1f);
                if (!isDead && spriteRenderer != null)
                    spriteRenderer.color = originalColor;
            }
        }

        void Die()
        {
            isDead = true;
            if (navMeshAgent != null)
                navMeshAgent.enabled = false;
            if (animator != null)
                animator.SetBool("IsDead", true);
            if (myCollider != null)
                myCollider.enabled = false;

            AudioSource audioSource = GetComponent<AudioSource>();
            if (audioSource != null)
            {
                audioSource.Play();
            }

            GameEvents.EnemyKilled(this);

            StartCoroutine(DeathShakeRoutine());
        }

        private IEnumerator DeathShakeRoutine()
        {
            Vector3 originalPos = transform.position;
            float elapsed = 0f;

            while (elapsed < deathShakeDuration)
            {
                Vector2 offset = Random.insideUnitCircle * deathShakeMagnitude;
                transform.position = originalPos + new Vector3(offset.x, offset.y, 0f);
                elapsed += Time.unscaledDeltaTime;
                yield return null;
            }

            transform.position = originalPos;

            StartCoroutine(DeathSequence());
        }

        IEnumerator DeathSequence()
        {
            yield return new WaitForSecondsRealtime(corpseDisplayTime);

            float elapsed = 0f;
            Vector3 startScale = transform.localScale;
            Vector3 poofScale = startScale * 1.4f;
            Color startColor = Color.white;
            if (spriteRenderer != null)
                startColor = spriteRenderer.color;

            while (elapsed < poofDuration)
            {
                elapsed += Time.unscaledDeltaTime;
                float t = elapsed / poofDuration;

                transform.localScale = Vector3.Lerp(startScale, poofScale, t);

                if (spriteRenderer != null)
                {
                    Color c = startColor;
                    c.a = Mathf.Lerp(1f, 0f, t);
                    spriteRenderer.color = c;
                }

                yield return null;
            }

            if (spriteRenderer != null)
            {
                Color c = spriteRenderer.color;
                c.a = 0f;
                spriteRenderer.color = c;
            }

            TryDropLoot();

            yield return new WaitForSecondsRealtime(0.1f);
            Destroy(gameObject);
        }

        void TryDropLoot()
        {
            if (batteryPrefab == null || playerScript == null)
                return;

            float finalDropChance = 0f;

            if (playerScript.IsLastStand)
            {
                finalDropChance = maxDropRate;
            }
            else
            {
                float lightPercentage = Mathf.Clamp01(
                    playerScript.CurrentLightEnergy / playerScript.MaxLightEnergy
                );
                finalDropChance = Mathf.Lerp(maxDropRate, minDropRate, lightPercentage);
            }

            finalDropChance += playerScript.BatteryDropChanceBonus;
            finalDropChance = Mathf.Clamp01(finalDropChance);

            if (Random.value <= finalDropChance)
            {
                Instantiate(batteryPrefab, transform.position, Quaternion.identity);
            }
        }

        public void KillAtWaveEnd()
        {
            if (isDead)
                return;
            isDead = true;

            StopAllCoroutines();

            if (navMeshAgent != null)
                navMeshAgent.enabled = false;
            if (myCollider != null)
                myCollider.enabled = false;

            Destroy(gameObject);
        }

        private void OnDestroy()
        {
            if (WaveSpawner.Instance != null)
                WaveSpawner.Instance.RemoveEnemy(this);
        }
    }
}
