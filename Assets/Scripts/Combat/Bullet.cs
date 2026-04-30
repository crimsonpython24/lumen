using System;
using System.Collections.Generic;
using Prototype4.Core;
using Prototype4.Player;
using Prototype4.World;
using UnityEngine;

namespace Prototype4.Combat
{
    public class Bullet : MonoBehaviour
    {
        [System.Flags]
        public enum BulletEffect
        {
            None = 0,
            TripleShot = 1 << 0, // not yet used
            Shotgun = 1 << 1,
            Magnetic = 1 << 2,
            Penetrating = 1 << 3,
            EnemyExplosion = 1 << 4, // not yet used
            EnemySlowdown = 1 << 5, // not yet used
            Massive = 1 << 6,
        }

        private BulletEffect currentEffects = BulletEffect.None;

        [Header("References")]
        [SerializeField]
        private Rigidbody2D rb;

        [SerializeField]
        private GameObject explodePrefab;

        [Header("Bullet Variables")]
        [SerializeField]
        private float speed = 20f;

        [SerializeField]
        private int damage = 1;

        [SerializeField]
        private float lifeTime = 5f;

        private float currentLifeTime = 0f;
        private bool hit = false;
        private bool resolved = false;
        private bool suppressEffects = false;
        private Transform playerTransform;
        private Action<Bullet> releaseAction;

        [Header("Effect Variables")]
        [SerializeField]
        private float massiveScale = 1.5f;

        [SerializeField]
        private float magneticTurnSpeed = 30f;

        void Start()
        {
            CachePlayerTransform();
        }

        void CachePlayerTransform()
        {
            if (playerTransform != null)
                return;
            GameObject playerObj = GameObject.FindGameObjectWithTag("Player");
            if (playerObj != null)
                playerTransform = playerObj.transform;
        }

        public void Initialize(BulletEffect effects, Action<Bullet> onRelease)
        {
            currentEffects = effects;
            releaseAction = onRelease;
            hit = false;
            resolved = false;
            suppressEffects = false;
            currentLifeTime = 0f;

            CachePlayerTransform();

            if (HasState(BulletEffect.Massive))
                transform.localScale = Vector3.one * massiveScale;
            else
                transform.localScale = Vector3.one;

            rb.angularVelocity = 0f;
            rb.linearVelocity = transform.right * speed;
        }

        void Update()
        {
            currentLifeTime += Time.deltaTime;
            if (currentLifeTime >= lifeTime)
            {
                Release();
                return;
            }

            if (MapGenerator.Instance != null)
            {
                Vector2 pos = transform.position;
                if (!MapGenerator.IsPointInMap(pos) || MapGenerator.IsPointInWall(pos))
                {
                    Release();
                    return;
                }
            }

            if (resolved)
                return;

            if (HasState(BulletEffect.Magnetic) && playerTransform != null)
            {
                ApplyMagnetism();
            }
        }

        void OnTriggerEnter2D(Collider2D hitInfo)
        {
            if (hitInfo.gameObject.layer == LayerMask.NameToLayer("Bullet"))
                return;

            Enemy enemy = hitInfo.GetComponent<Enemy>();
            if (enemy == null)
                return;

            if (!resolved)
            {
                enemy.TakeDamage(damage);
                hit = true;
            }

            if (currentEffects.HasFlag(BulletEffect.Penetrating))
                return;

            resolved = true;
            Release();
        }

        void Release()
        {
            if (!suppressEffects)
                GameEvents.ShotResolved(hit);

            if (!suppressEffects && gameObject.scene.isLoaded && explodePrefab != null)
                Instantiate(explodePrefab, transform.position, Quaternion.identity);

            if (releaseAction != null)
            {
                releaseAction(this);
            }
            else
            {
                Destroy(gameObject);
            }
        }

        public void DestroyClean()
        {
            suppressEffects = true;
            Release();
        }

        #region States

        public void SetStates(BulletEffect effect)
        {
            currentEffects = effect;
        }

        public bool HasState(BulletEffect effect)
        {
            return (currentEffects & effect) != 0;
        }

        #endregion

        void ApplyMagnetism()
        {
            Transform target = FindNearestEnemyToPlayer();
            if (target == null)
                return;

            Vector2 dirToTarget = ((Vector2)target.position - rb.position).normalized;
            Vector2 currentDir = rb.linearVelocity.normalized;
            float currentSpeed = rb.linearVelocity.magnitude;

            Vector2 newDir = Vector2
                .Lerp(currentDir, dirToTarget, magneticTurnSpeed * Time.deltaTime)
                .normalized;
            rb.linearVelocity = newDir * currentSpeed;
            rb.angularVelocity = 0f;

            float angle = Mathf.Atan2(newDir.y, newDir.x) * Mathf.Rad2Deg;
            transform.rotation = Quaternion.Euler(0, 0, angle);
        }

        Transform FindNearestEnemyToPlayer()
        {
            if (playerTransform == null)
                return null;
            List<Enemy> enemies = WaveSpawner.Instance.Enemies;
            if (enemies.Count == 0)
                return null;

            Transform closest = null;
            float closestSqr = float.MaxValue;
            Vector3 playerPos = playerTransform.position;
            foreach (var e in enemies)
            {
                if (e == null)
                    continue;
                float sqr = (e.transform.position - playerPos).sqrMagnitude;
                if (sqr < closestSqr)
                {
                    closestSqr = sqr;
                    closest = e.transform;
                }
            }
            return closest;
        }
    }
}
