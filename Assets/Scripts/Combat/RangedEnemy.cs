using System.Collections;
using Prototype4.Player;
using Prototype4.World;
using UnityEngine;
using Random = UnityEngine.Random;

namespace Prototype4.Combat
{
    public class RangedEnemy : Enemy
    {
        [Header("Ranged Vars")]
        [SerializeField]
        private GameObject _projectile;

        [SerializeField]
        private float setupTimer = 1.0f;

        [SerializeField]
        private float fireTimer = 0.5f;

        [SerializeField]
        private float cooldownTimer = 1.0f;

        [SerializeField]
        private ParticleSystem _teleportParticle;

        [SerializeField]
        private AudioClip _shootSFX;

        [Header("Teleport")]
        [SerializeField]
        private float radius = 5f;

        [SerializeField]
        private LayerMask wallLayer;

        [SerializeField]
        private int maxAttempts = 20;

        private Coroutine _teleportCoroutine = null;
        private EnemyBullet currBullet = null;

        protected override void Start()
        {
            base.Start();
            if (navMeshAgent != null)
                navMeshAgent.enabled = false;

            var main = _teleportParticle.main;
            main.simulationSpeed = 0.45f;
            main.startSize = new ParticleSystem.MinMaxCurve(main.startSize.constant * 1.3f);
        }

        protected override void UpdateMovement()
        {
            if (IsDead || IsFrozen)
                return;

            if (_teleportCoroutine == null)
            {
                _teleportCoroutine = StartCoroutine(TeleportSequence());
            }

            if (currBullet != null && IsDead)
            {
                Destroy(currBullet.gameObject);
            }
        }

        public override void Freeze()
        {
            base.Freeze();
            if (_teleportCoroutine != null)
            {
                StopCoroutine(_teleportCoroutine);
                _teleportCoroutine = null;
            }
        }

        protected override void OnCollisionEnter2D(Collision2D other) { }

        private IEnumerator TeleportSequence()
        {
            spriteRenderer.enabled = true;
            _teleportParticle.Play();
            yield return new WaitForSeconds(setupTimer);

            GameObject projectile = Instantiate(
                _projectile,
                transform.position,
                transform.rotation
            );
           currBullet = projectile.GetComponent<EnemyBullet>();

            yield return new WaitForSeconds(fireTimer);
            currBullet.ApplySpeed();
            currBullet = null;

            projectile.transform.SetParent(null);
            GetComponent<AudioSource>().PlayOneShot(_shootSFX);

            yield return new WaitForSeconds(cooldownTimer);
            transform.position = RandPos();

            _teleportParticle.Play();
            yield return new WaitForSeconds(1f);

            _teleportCoroutine = null;
        }

        public Vector3 RandPos()
        {
            for (int i = 0; i < maxAttempts; i++)
            {
                Vector2 randCircle = Random.insideUnitCircle.normalized * radius;
                Vector2 candidate = (Vector2)playerTransform.position + randCircle;

                if (!MapGenerator.IsPositionValid(candidate, 0.5f))
                    continue;

                if (Physics2D.OverlapCircle(candidate, 0.5f, wallLayer))
                    continue;

                Vector2 dirToPlayer = (Vector2)playerTransform.position - candidate;
                float dist = dirToPlayer.magnitude;

                if (
                    Physics2D.Raycast(candidate, dirToPlayer.normalized, dist, wallLayer).collider
                    != null
                )
                    continue;

                return new Vector3(candidate.x, candidate.y, 0f);
            }

            Vector2 fallback = MapGenerator.GetRandomValidPosition();
            if (fallback != Vector2.zero)
                return new Vector3(fallback.x, fallback.y, 0f);

            return transform.position;
        }
    }
}
