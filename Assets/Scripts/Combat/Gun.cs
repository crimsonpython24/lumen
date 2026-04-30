using System.Collections.Generic;
using Prototype4.Core;
using UnityEngine;

namespace Prototype4.Combat
{
    public class Gun : MonoBehaviour
    {
        [Header("References")]
        [SerializeField]
        private GameObject bulletPrefab;

        [SerializeField]
        private List<Transform> firePoints;

        [SerializeField]
        private Transform weaponPivot;

        [Header("Pool Settings")]
        [SerializeField]
        private int poolPrewarmCount = 20;

        [Header("Testing - Hide Later")]
        [SerializeField]
        private Bullet.BulletEffect weaponMutations;

        private ObjectPool<Bullet> bulletPool;

        void Awake()
        {
            weaponMutations = Bullet.BulletEffect.None;

            if (bulletPrefab != null)
            {
                Bullet prefabBullet = bulletPrefab.GetComponent<Bullet>();
                if (prefabBullet != null)
                    bulletPool = new ObjectPool<Bullet>(prefabBullet, poolPrewarmCount);
            }
        }

        public void FireBullet(Vector2 mousePos)
        {
            int firePointsRange = HasState(Bullet.BulletEffect.Shotgun) ? firePoints.Count : 1;
            for (int i = 0; i < firePointsRange; i++)
            {
                SpawnBullet(mousePos, i);
            }
        }

        private void SpawnBullet(Vector2 mousePos, int firePointIndex)
        {
            if (firePointIndex >= firePoints.Count)
                return;

            Vector2 dir =
                new Vector2(
                    firePoints[firePointIndex].position.x,
                    firePoints[firePointIndex].position.y
                ) - (Vector2)weaponPivot.position;
            float angle = Mathf.Atan2(dir.y, dir.x) * Mathf.Rad2Deg;

            Bullet bullet = bulletPool.Get(
                firePoints[firePointIndex].position,
                Quaternion.Euler(0, 0, angle)
            );
            bullet.Initialize(weaponMutations, b => bulletPool.Release(b));
            GameEvents.ShotFired();
        }

        public void ReleaseAllBullets()
        {
            bulletPool?.ReleaseAll();
        }

        public bool HasState(Bullet.BulletEffect effect)
        {
            return (weaponMutations & effect) != 0;
        }

        public void AddState(Bullet.BulletEffect effect)
        {
            weaponMutations |= effect;
        }
    }
}
