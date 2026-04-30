using System;
using Prototype4.Player;
using UnityEngine;

namespace Prototype4
{
    public class EnemyBullet : MonoBehaviour
    {
        [SerializeField]
        private float _speed;

        [SerializeField]
        private float _damage;

        [SerializeField]
        private float _lifeTime = 0.5f;

        [SerializeField]
        private GameObject explodePrefab;
        private PlayerController playerScript;

        private new Rigidbody2D rigidbody2D;

        private void Start()
        {
            rigidbody2D = GetComponent<Rigidbody2D>();
            GameObject playerObj = GameObject.FindGameObjectWithTag("Player");
            if (playerObj != null)
            {
                playerScript = playerObj.GetComponent<PlayerController>();
            }

            Destroy(gameObject, _lifeTime);

            transform.position = new Vector3(transform.position.x, transform.position.y, 0);
            //rigidbody2D.constraints = RigidbodyConstraints2D.FreezeAll;
        }

        public void ApplySpeed()
        {
            if (transform == null)
                return;

            Vector3 toPlayer = playerScript.transform.position - transform.position;
            toPlayer = new Vector3(toPlayer.x, toPlayer.y, 0f);
            rigidbody2D.linearVelocity = toPlayer.normalized * _speed;
        }

        void OnCollisionEnter2D(Collision2D collision)
        {
            if (collision.gameObject.CompareTag("Player"))
            {
                if (playerScript != null)
                {
                    playerScript.TakeDamage(_damage, transform);
                }

                Destroy(gameObject);
            }
            else if (collision.gameObject.CompareTag("Wall"))
            {
                Destroy(gameObject);
            }
        }

        void OnTriggerEnter2D(Collider2D other)
        {
            if (other.gameObject.CompareTag("Player"))
            {
                if (playerScript != null)
                {
                    playerScript.TakeDamage(_damage, transform);
                }

                Destroy(gameObject);
            }
            else if (other.gameObject.CompareTag("Wall"))
            {
                Destroy(gameObject);
            }
        }

        private void OnDestroy()
        {
            GameObject.Instantiate(explodePrefab, transform.position, Quaternion.identity);
        }
    }
}
