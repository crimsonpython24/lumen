using System.Collections.Generic;
using UnityEngine;

namespace Prototype4.World
{
    public static class ProceduralTextureFactory
    {
        public static Sprite CreatePixelSprite()
        {
            Texture2D tex = new Texture2D(1, 1);
            tex.SetPixel(0, 0, Color.white);
            tex.Apply();
            return Sprite.Create(tex, new Rect(0, 0, 1, 1), new Vector2(0.5f, 0.5f), 1f);
        }

        public static Sprite CreateStoneBrickSprite(Color stoneColor)
        {
            const int w = 32,
                h = 32;
            const float ppu = 32f;

            Texture2D tex = new Texture2D(w, h);
            tex.filterMode = FilterMode.Point;
            tex.wrapMode = TextureWrapMode.Repeat;

            Color mortar = new Color(
                stoneColor.r * 0.45f,
                stoneColor.g * 0.45f,
                stoneColor.b * 0.42f,
                1f
            );

            for (int y = 0; y < h; y++)
            {
                int row = y / 6;
                bool isOffset = (row % 2) == 1;

                for (int x = 0; x < w; x++)
                {
                    int bx = isOffset ? (x + 5) % w : x;
                    bool isMortarH = (y % 6 == 0);
                    bool isMortarV = (bx % 10 == 0);

                    if (isMortarH || isMortarV)
                    {
                        tex.SetPixel(x, y, mortar);
                    }
                    else
                    {
                        int blockId = (bx / 10) + row * 3;
                        float v = ((blockId * 11) % 7) * 0.012f - 0.024f;
                        tex.SetPixel(
                            x,
                            y,
                            new Color(
                                Mathf.Clamp01(stoneColor.r + v),
                                Mathf.Clamp01(stoneColor.g + v),
                                Mathf.Clamp01(stoneColor.b + v * 0.8f),
                                1f
                            )
                        );
                    }
                }
            }

            tex.Apply();
            return Sprite.Create(
                tex,
                new Rect(0, 0, w, h),
                new Vector2(0.5f, 0.5f),
                ppu,
                0,
                SpriteMeshType.FullRect
            );
        }

        public static Sprite CreateInteriorWallSprite(float worldW, float worldH, Color brickColor)
        {
            const int ppu = 32;
            int texW = Mathf.Max(Mathf.CeilToInt(worldW * ppu), 4);
            int texH = Mathf.Max(Mathf.CeilToInt(worldH * ppu), 4);

            Texture2D tex = new Texture2D(texW, texH);
            tex.filterMode = FilterMode.Point;

            Color mortar = new Color(
                brickColor.r * 0.4f,
                brickColor.g * 0.35f,
                brickColor.b * 0.3f,
                1f
            );

            for (int y = 0; y < texH; y++)
            {
                int row = y / 4;
                bool isOffset = (row % 2) == 1;
                for (int x = 0; x < texW; x++)
                {
                    int bx = isOffset ? (x + 4) : x;
                    bool isMortarH = (y % 4 == 0);
                    bool isMortarV = (bx % 8 == 0);
                    if (isMortarH || isMortarV)
                    {
                        tex.SetPixel(x, y, mortar);
                    }
                    else
                    {
                        int brickId = (bx / 8) + row * 5;
                        float v = ((brickId * 7) % 5) * 0.015f - 0.015f;
                        tex.SetPixel(
                            x,
                            y,
                            new Color(
                                Mathf.Clamp01(brickColor.r + v),
                                Mathf.Clamp01(brickColor.g + v * 0.8f),
                                Mathf.Clamp01(brickColor.b + v * 0.5f),
                                1f
                            )
                        );
                    }
                }
            }

            DrawVinesOnWall(tex, texW, texH);
            tex.Apply();
            return Sprite.Create(tex, new Rect(0, 0, texW, texH), new Vector2(0.5f, 0.5f), ppu);
        }

        public static Sprite CreateRingSprite()
        {
            const int size = 64;
            Texture2D tex = new Texture2D(size, size);
            tex.filterMode = FilterMode.Bilinear;
            Vector2 center = new Vector2(size / 2f, size / 2f);
            const float outerR = 30f;
            const float innerR = 22f;

            for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                float dist = Vector2.Distance(new Vector2(x + 0.5f, y + 0.5f), center);
                tex.SetPixel(x, y, (dist >= innerR && dist <= outerR) ? Color.white : Color.clear);
            }

            tex.Apply();
            return Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), size);
        }

        private static void DrawVinesOnWall(Texture2D tex, int w, int h)
        {
            Color stem = new Color(0.18f, 0.45f, 0.12f, 1f);
            Color leafDark = new Color(0.22f, 0.52f, 0.15f, 1f);
            Color leafMid = new Color(0.30f, 0.65f, 0.20f, 1f);
            Color leafBright = new Color(0.42f, 0.80f, 0.30f, 1f);

            bool horizontal = w > h;
            int longLen = horizontal ? w : h;
            int shortLen = horizontal ? h : w;

            if (longLen < 6)
                return;

            int maxVines = Mathf.Max(1, longLen / 16);
            int vineCount = Random.Range(1, maxVines + 1);

            List<Vector2Int> vineRanges = new List<Vector2Int>();
            int minVineLen = 6;
            int attempts = 0;

            while (vineRanges.Count < vineCount && attempts < vineCount * 10)
            {
                attempts++;
                int vineLen = Random.Range(minVineLen, Mathf.Max(minVineLen + 1, longLen / 2 + 1));
                int vineStart = Random.Range(0, longLen - vineLen);
                int vineEnd = vineStart + vineLen;

                bool overlaps = false;
                for (int i = 0; i < vineRanges.Count; i++)
                {
                    if (vineStart <= vineRanges[i].y + 2 && vineEnd >= vineRanges[i].x - 2)
                    {
                        overlaps = true;
                        break;
                    }
                }
                if (!overlaps)
                    vineRanges.Add(new Vector2Int(vineStart, vineEnd));
            }

            for (int v = 0; v < vineRanges.Count; v++)
            {
                int vStart = vineRanges[v].x;
                int vEnd = vineRanges[v].y;
                int vLen = vEnd - vStart;

                int crossPos = shortLen / 2 + Random.Range(-shortLen / 4, shortLen / 4 + 1);
                List<Vector2Int> stemPts = new List<Vector2Int>();

                for (int i = vStart; i < vEnd; i++)
                {
                    int cp = Mathf.Clamp(crossPos, 1, shortLen - 2);
                    int px = horizontal ? i : cp;
                    int py = horizontal ? cp : i;

                    stemPts.Add(new Vector2Int(px, py));
                    SetPixelSafe(tex, w, h, px, py, stem);
                    if (horizontal)
                        SetPixelSafe(tex, w, h, px, py + 1, stem);
                    else
                        SetPixelSafe(tex, w, h, px + 1, py, stem);
                    if (Random.value < 0.3f)
                    {
                        if (horizontal)
                            SetPixelSafe(tex, w, h, px, py - 1, stem);
                        else
                            SetPixelSafe(tex, w, h, px - 1, py, stem);
                    }

                    float r = Random.value;
                    if (r < 0.25f)
                        crossPos--;
                    else if (r < 0.50f)
                        crossPos++;
                }

                int leafCount = Mathf.Max(1, vLen / 12);
                for (int i = 0; i < leafCount && stemPts.Count > 4; i++)
                {
                    int idx = Random.Range(2, stemPts.Count - 2);
                    int lx = stemPts[idx].x;
                    int ly = stemPts[idx].y;
                    int dir = Random.value > 0.5f ? 1 : -1;

                    if (horizontal)
                    {
                        for (int d = 1; d <= 3; d++)
                        {
                            Color c = d == 3 ? leafBright : (d == 2 ? leafMid : leafDark);
                            SetPixelSafe(tex, w, h, lx, ly + dir * d, c);
                            SetPixelSafe(
                                tex,
                                w,
                                h,
                                lx + 1,
                                ly + dir * d,
                                d == 2 ? leafBright : leafMid
                            );
                        }
                        SetPixelSafe(tex, w, h, lx - 1, ly + dir * 2, leafDark);
                        SetPixelSafe(tex, w, h, lx + 2, ly + dir * 2, leafDark);
                    }
                    else
                    {
                        for (int d = 1; d <= 3; d++)
                        {
                            Color c = d == 3 ? leafBright : (d == 2 ? leafMid : leafDark);
                            SetPixelSafe(tex, w, h, lx + dir * d, ly, c);
                            SetPixelSafe(
                                tex,
                                w,
                                h,
                                lx + dir * d,
                                ly + 1,
                                d == 2 ? leafBright : leafMid
                            );
                        }
                        SetPixelSafe(tex, w, h, lx + dir * 2, ly - 1, leafDark);
                        SetPixelSafe(tex, w, h, lx + dir * 2, ly + 2, leafDark);
                    }
                }
            }
        }

        private static void SetPixelSafe(Texture2D tex, int w, int h, int x, int y, Color c)
        {
            if (x >= 0 && x < w && y >= 0 && y < h)
                tex.SetPixel(x, y, c);
        }
    }
}
