using System.Collections;
using System.Collections.Generic;
using Prototype4.Core;
using Prototype4.Items;
using Prototype4.World;
using UnityEngine;
using UnityEngine.UI;

namespace Prototype4.UI
{
    /// <summary>
    /// Self-contained minimap overlay drawn on the HUD canvas.
    /// Subscribes to <see cref="GameEvents"/> for chest spawn/remove notifications
    /// and updates the player dot each frame from <see cref="Update"/>.
    /// </summary>
    public class MinimapWidget : MonoBehaviour
    {
        private const float MINIMAP_SIZE = 312f;
        private const float MINIMAP_PADDING = 8f;

        private Canvas hudCanvas;
        private Transform playerTransform;

        private bool minimapCreated;
        private RectTransform minimapPanel;
        private RectTransform minimapPlayerDot;
        private readonly Dictionary<ChestPickup, RectTransform> minimapChestDots =
            new Dictionary<ChestPickup, RectTransform>();
        private readonly Dictionary<ChestPickup, Coroutine> chestFlashCoroutines =
            new Dictionary<ChestPickup, Coroutine>();

        private Sprite ringSprite;
        private float minimapScale;
        private Vector2 minimapMapCenter;

        // ------------------------------------------------------------------
        // Lifecycle
        // ------------------------------------------------------------------

        public void Initialize(Canvas canvas, Transform player)
        {
            hudCanvas = canvas;
            playerTransform = player;
        }

        void OnEnable()
        {
            GameEvents.OnChestSpawned += HandleChestSpawned;
            GameEvents.OnChestRemoved += HandleChestRemoved;
        }

        void OnDisable()
        {
            GameEvents.OnChestSpawned -= HandleChestSpawned;
            GameEvents.OnChestRemoved -= HandleChestRemoved;
        }

        void Update()
        {
            if (!minimapCreated && MapGenerator.Instance != null && hudCanvas != null)
            {
                TryCreate(hudCanvas.gameObject);
            }

            UpdateMinimap(playerTransform);
        }

        // ------------------------------------------------------------------
        // Public API
        // ------------------------------------------------------------------

        /// <summary>
        /// Tears down the current minimap so it can be recreated next frame
        /// (e.g. after map regeneration).
        /// </summary>
        public void RebuildMinimap()
        {
            if (minimapPanel != null)
                Destroy(minimapPanel.gameObject);

            minimapPanel = null;
            minimapPlayerDot = null;

            foreach (Coroutine co in chestFlashCoroutines.Values)
            {
                if (co != null)
                    StopCoroutine(co);
            }

            chestFlashCoroutines.Clear();
            minimapChestDots.Clear();
            minimapCreated = false;
        }

        // ------------------------------------------------------------------
        // Event handlers
        // ------------------------------------------------------------------

        private void HandleChestSpawned(ChestPickup chest, bool withFlash) =>
            OnChestSpawned(chest, withFlash);

        private void HandleChestRemoved(ChestPickup chest) => OnChestRemoved(chest);

        // ------------------------------------------------------------------
        // Creation
        // ------------------------------------------------------------------

        private void TryCreate(GameObject canvasObj)
        {
            CreateMinimap(canvasObj);
            minimapCreated = true;

            if (ChestSpawner.Instance != null)
                ChestSpawner.Instance.ReregisterChests();
        }

        private void CreateMinimap(GameObject canvasObj)
        {
            MapGenerator map = MapGenerator.Instance;
            if (map == null || map.roomRects == null)
                return;

            float mapW = map.mapBounds.size.x;
            float mapH = map.mapBounds.size.y;
            float drawArea = MINIMAP_SIZE - MINIMAP_PADDING * 2f;
            minimapScale = Mathf.Min(drawArea / mapW, drawArea / mapH);
            minimapMapCenter = new Vector2(map.mapBounds.center.x, map.mapBounds.center.y);

            GameObject panelObj = UIHelper.CreateChild(canvasObj, "MinimapPanel");
            minimapPanel = panelObj.AddComponent<RectTransform>();
            minimapPanel.anchorMin = new Vector2(1, 1);
            minimapPanel.anchorMax = new Vector2(1, 1);
            minimapPanel.pivot = new Vector2(1, 1);
            minimapPanel.anchoredPosition = new Vector2(-10, -100);
            minimapPanel.sizeDelta = new Vector2(MINIMAP_SIZE, MINIMAP_SIZE);

            Image panelBg = panelObj.AddComponent<Image>();
            panelBg.color = new Color(0.02f, 0.02f, 0.06f, 0.8f);

            float borderW = 2f;
            CreateMinimapBorderEdge(
                panelObj,
                "BorderTop",
                new Vector2(0, 1),
                new Vector2(1, 1),
                new Vector2(0.5f, 1),
                new Vector2(0, borderW)
            );
            CreateMinimapBorderEdge(
                panelObj,
                "BorderBot",
                new Vector2(0, 0),
                new Vector2(1, 0),
                new Vector2(0.5f, 0),
                new Vector2(0, borderW)
            );
            CreateMinimapBorderEdge(
                panelObj,
                "BorderL",
                new Vector2(0, 0),
                new Vector2(0, 1),
                new Vector2(0, 0.5f),
                new Vector2(borderW, 0)
            );
            CreateMinimapBorderEdge(
                panelObj,
                "BorderR",
                new Vector2(1, 0),
                new Vector2(1, 1),
                new Vector2(1, 0.5f),
                new Vector2(borderW, 0)
            );

            Color roomColor = new Color(0.06f, 0.06f, 0.10f, 0.9f);
            foreach (Rect room in map.roomRects)
                CreateMinimapRect(panelObj, room, roomColor);

            Color bwColor = new Color(0.65f, 0.50f, 0.15f, 0.9f);
            foreach (Rect wall in map.boundaryWallRects)
                CreateMinimapRect(panelObj, wall, bwColor);

            Color iwColor = new Color(0.50f, 0.38f, 0.12f, 0.85f);
            foreach (Rect wall in map.interiorWallRectList)
                CreateMinimapRect(panelObj, wall, iwColor);

            GameObject dotObj = UIHelper.CreateChild(panelObj, "PlayerDot");
            minimapPlayerDot = dotObj.AddComponent<RectTransform>();
            minimapPlayerDot.anchorMin = new Vector2(0.5f, 0.5f);
            minimapPlayerDot.anchorMax = new Vector2(0.5f, 0.5f);
            minimapPlayerDot.pivot = new Vector2(0.5f, 0.5f);
            minimapPlayerDot.sizeDelta = new Vector2(7, 7);
            Image dotImg = dotObj.AddComponent<Image>();
            dotImg.color = new Color(0.9f, 0.85f, 0.5f, 1f);
        }

        // ------------------------------------------------------------------
        // Per-frame update
        // ------------------------------------------------------------------

        private void UpdateMinimap(Transform player)
        {
            if (minimapPlayerDot == null || player == null)
                return;

            minimapPlayerDot.anchoredPosition = WorldToMinimap(player.position);

            List<ChestPickup> stale = null;
            foreach (KeyValuePair<ChestPickup, RectTransform> kvp in minimapChestDots)
            {
                if (kvp.Key == null)
                {
                    if (kvp.Value != null)
                        Destroy(kvp.Value.gameObject);
                    if (stale == null)
                        stale = new List<ChestPickup>();
                    stale.Add(kvp.Key);
                }
                else if (kvp.Value != null)
                {
                    kvp.Value.anchoredPosition = WorldToMinimap(kvp.Key.transform.position);
                }
            }

            if (stale != null)
            {
                foreach (ChestPickup key in stale)
                    minimapChestDots.Remove(key);
            }
        }

        // ------------------------------------------------------------------
        // Chest dot management
        // ------------------------------------------------------------------

        private void OnChestSpawned(ChestPickup chest, bool withFlash)
        {
            if (minimapPanel == null || chest == null)
                return;

            Vector2 mmPos = WorldToMinimap(chest.transform.position);
            Color dotColor = chest.isExpiring
                ? new Color(0.7f, 0.4f, 0.95f, 1f)
                : new Color(0.9f, 0.7f, 0.2f, 1f);

            GameObject dotObj = UIHelper.CreateChild(minimapPanel.gameObject, "ChestDot");
            RectTransform rt = dotObj.AddComponent<RectTransform>();
            rt.anchorMin = new Vector2(0.5f, 0.5f);
            rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = mmPos;
            rt.sizeDelta = new Vector2(6, 6);
            Image img = dotObj.AddComponent<Image>();
            img.color = dotColor;

            minimapChestDots[chest] = rt;

            if (withFlash)
                chestFlashCoroutines[chest] = StartCoroutine(ChestFlashRoutine(chest));
        }

        private void OnChestRemoved(ChestPickup chest)
        {
            if (chest != null && chestFlashCoroutines.TryGetValue(chest, out Coroutine co))
            {
                if (co != null)
                    StopCoroutine(co);
                chestFlashCoroutines.Remove(chest);
            }

            if (chest != null && minimapChestDots.TryGetValue(chest, out RectTransform rt))
            {
                if (rt != null)
                    Destroy(rt.gameObject);
                minimapChestDots.Remove(chest);
            }
        }

        // ------------------------------------------------------------------
        // Flash animation coroutines
        // ------------------------------------------------------------------

        private IEnumerator ChestFlashRoutine(ChestPickup chest)
        {
            for (int r = 0; r < 3; r++)
            {
                if (chest == null || minimapPanel == null)
                    yield break;
                yield return StartCoroutine(FlashCircles(chest));
            }

            while (chest != null && minimapPanel != null)
            {
                yield return new WaitForSeconds(5f);
                for (int r = 0; r < 2; r++)
                {
                    if (chest == null || minimapPanel == null)
                        yield break;
                    yield return StartCoroutine(FlashCircles(chest));
                }
            }
        }

        private IEnumerator FlashCircles(ChestPickup chest)
        {
            if (minimapPanel == null || chest == null)
                yield break;

            if (!minimapChestDots.TryGetValue(chest, out RectTransform dotRt) || dotRt == null)
                yield break;

            if (ringSprite == null)
                ringSprite = ProceduralTextureFactory.CreateRingSprite();

            Color ringColor = chest.isExpiring
                ? new Color(0.7f, 0.4f, 0.95f, 1f)
                : new Color(1f, 0.85f, 0.2f, 1f);

            float[] sizes = { 16f, 26f, 36f };
            GameObject[] rings = new GameObject[3];

            for (int i = 0; i < 3; i++)
            {
                if (dotRt == null)
                    yield break;
                GameObject obj = UIHelper.CreateChild(dotRt.gameObject, "Ring");
                RectTransform rt = obj.AddComponent<RectTransform>();
                rt.anchorMin = new Vector2(0.5f, 0.5f);
                rt.anchorMax = new Vector2(0.5f, 0.5f);
                rt.pivot = new Vector2(0.5f, 0.5f);
                rt.anchoredPosition = Vector2.zero;
                rt.sizeDelta = new Vector2(sizes[i], sizes[i]);
                Image img = obj.AddComponent<Image>();
                img.sprite = ringSprite;
                img.color = ringColor;
                rings[i] = obj;
                if (i < 2)
                    yield return new WaitForSeconds(0.5f);
            }

            yield return new WaitForSeconds(0.5f);

            for (int i = 0; i < 3; i++)
            {
                if (rings[i] != null)
                    Destroy(rings[i]);
            }
        }

        // ------------------------------------------------------------------
        // Helpers
        // ------------------------------------------------------------------

        private GameObject CreateMinimapRect(GameObject parent, Rect worldRect, Color color)
        {
            Vector2 minCorner = WorldToMinimap(new Vector2(worldRect.xMin, worldRect.yMin));
            Vector2 maxCorner = WorldToMinimap(new Vector2(worldRect.xMax, worldRect.yMax));

            float w = Mathf.Max(Mathf.Abs(maxCorner.x - minCorner.x), 3f);
            float h = Mathf.Max(Mathf.Abs(maxCorner.y - minCorner.y), 3f);
            Vector2 center = (minCorner + maxCorner) / 2f;

            GameObject obj = UIHelper.CreateChild(parent, "MRect");
            RectTransform rt = obj.AddComponent<RectTransform>();
            rt.anchorMin = new Vector2(0.5f, 0.5f);
            rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = center;
            rt.sizeDelta = new Vector2(w, h);
            Image img = obj.AddComponent<Image>();
            img.color = color;
            return obj;
        }

        private void CreateMinimapBorderEdge(
            GameObject parent,
            string name,
            Vector2 anchorMin,
            Vector2 anchorMax,
            Vector2 pivot,
            Vector2 sizeDelta
        )
        {
            GameObject obj = UIHelper.CreateChild(parent, name);
            RectTransform rt = obj.AddComponent<RectTransform>();
            rt.anchorMin = anchorMin;
            rt.anchorMax = anchorMax;
            rt.pivot = pivot;
            rt.anchoredPosition = Vector2.zero;
            rt.sizeDelta = sizeDelta;
            Image img = obj.AddComponent<Image>();
            img.color = new Color(0.78f, 0.63f, 0.2f, 0.7f);
        }

        private Vector2 WorldToMinimap(Vector2 worldPos)
        {
            float x = (worldPos.x - minimapMapCenter.x) * minimapScale;
            float y = (worldPos.y - minimapMapCenter.y) * minimapScale;
            return new Vector2(x, y);
        }
    }
}
