using Prototype4.Player;
using UnityEngine;

namespace Prototype4.World
{
    public class LightBattery : MonoBehaviour
    {
        [Header("References")]
        [SerializeField]
        private GameObject batteryEffect;

        [Header("Currency Settings")]
        [SerializeField]
        private int currencyValue = 1;

        [SerializeField]
        private float lifetime = 5.0f;

        [SerializeField]
        private float moveToPlayerSpeed = 8f;

        private Transform playerTransform;
        private PlayerController playerController;

        [SerializeField]
        private float lightRestoreAmount = 10f;

        private bool collected = false;

        private float spawnTime;
        private Transform barFillTransform;
        private float fullBarWidth;
        private GameObject barRoot;

        void Start()
        {
            Destroy(gameObject, lifetime);
            spawnTime = Time.time;

            GameObject playerObj = GameObject.FindGameObjectWithTag("Player");
            if (playerObj != null)
            {
                playerTransform = playerObj.transform;
                playerController = playerObj.GetComponent<PlayerController>();
            }

            CreateExpirationBar();
        }

        void Update()
        {
            if (playerTransform == null || playerController == null)
                return;

            float dist = Vector2.Distance(transform.position, playerTransform.position);

            if (dist <= playerController.MagnetRange)
            {
                transform.position = Vector2.MoveTowards(
                    transform.position,
                    playerTransform.position,
                    moveToPlayerSpeed * Time.deltaTime
                );
            }

            UpdateExpirationBar();
        }

        void CreateExpirationBar()
        {
            SpriteRenderer batteryRenderer = GetComponent<SpriteRenderer>();
            float batteryWidth = batteryRenderer != null ? batteryRenderer.bounds.size.x : 0.5f;
            float barWidth = batteryWidth * 1.25f * 0.8855f;
            const float barHeight = 0.06f * 0.7736625f;
            float barY =
                batteryRenderer != null ? batteryRenderer.bounds.extents.y + 0.000278f : 0.003f;
            int sortOrder = batteryRenderer != null ? batteryRenderer.sortingOrder : 0;
            float barLeft = -barWidth / 2f;
            float scaleW = barWidth * 100f;
            float scaleH = barHeight * 100f;

            Texture2D tex = new Texture2D(1, 1);
            tex.SetPixel(0, 0, Color.white);
            tex.Apply();
            Sprite pixel = Sprite.Create(tex, new Rect(0, 0, 1, 1), new Vector2(0.5f, 0.5f), 100f);
            Sprite pixelLeft = Sprite.Create(
                tex,
                new Rect(0, 0, 1, 1),
                new Vector2(0f, 0.5f),
                100f
            );

            barRoot = new GameObject("BarRoot");
            barRoot.transform.SetParent(transform);
            barRoot.transform.localPosition = new Vector3(0f, barY, 0f);

            GameObject bg = new GameObject("BarBG");
            bg.transform.SetParent(barRoot.transform);
            bg.transform.localPosition = Vector3.zero;
            bg.transform.localScale = new Vector3(scaleW, scaleH, 1f);
            SpriteRenderer bgSr = bg.AddComponent<SpriteRenderer>();
            bgSr.sprite = pixel;
            bgSr.color = Color.black;
            bgSr.sortingOrder = sortOrder + 1;
            bgSr.material = new Material(
                Shader.Find("Universal Render Pipeline/2D/Sprite-Lit-Default")
            );

            GameObject fill = new GameObject("BarFill");
            fill.transform.SetParent(barRoot.transform);
            fill.transform.localPosition = new Vector3(barLeft, 0f, 0f);
            fill.transform.localScale = new Vector3(scaleW, scaleH, 1f);
            SpriteRenderer fillSr = fill.AddComponent<SpriteRenderer>();
            fillSr.sprite = pixelLeft;
            fillSr.color = Color.green;
            fillSr.sortingOrder = sortOrder + 2;
            fillSr.material = new Material(
                Shader.Find("Universal Render Pipeline/2D/Sprite-Lit-Default")
            );

            barFillTransform = fill.transform;
            fullBarWidth = scaleW;
        }

        void UpdateExpirationBar()
        {
            if (barFillTransform == null)
                return;

            float remaining = Mathf.Clamp01(1f - (Time.time - spawnTime) / lifetime);
            Vector3 scale = barFillTransform.localScale;
            scale.x = fullBarWidth * remaining;
            barFillTransform.localScale = scale;
        }

        void DestroyBar()
        {
            if (barRoot != null)
                Destroy(barRoot);
            barFillTransform = null;
        }

        void OnTriggerEnter2D(Collider2D other)
        {
            if (other.CompareTag("Player"))
            {
                PlayerController player = other.GetComponent<PlayerController>();

                if (player != null)
                {
                    collected = true;
                    DestroyBar();
                    if (player.IsLastStand)
                        player.RecoverFromLastStand(lightRestoreAmount);
                    else
                        player.RestoreLight(lightRestoreAmount);
                    player.AddBatteryCurrency(currencyValue);
                    player.PlayBatterySound();

                    Debug.Log($"Picked up battery! Total Currency: {player.BatteryCurrency}");
                    Destroy(gameObject);
                }
            }
        }

        private void OnDestroy()
        {
            if (collected && gameObject.scene.isLoaded && batteryEffect != null)
                Instantiate(batteryEffect, transform.position, Quaternion.identity);
        }
    }
}
