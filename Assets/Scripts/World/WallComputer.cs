using System.Collections.Generic;
using UnityEngine;

namespace Prototype4.World
{
    public static class WallComputer
    {
        public static void ComputeBoundaryWallRects(
            Rect[] roomRects,
            float wallThickness,
            List<Rect> outBoundaryWallRects
        )
        {
            outBoundaryWallRects.Clear();

            SortedSet<float> xSet = new SortedSet<float>();
            SortedSet<float> ySet = new SortedSet<float>();
            foreach (var room in roomRects)
            {
                xSet.Add(room.xMin);
                xSet.Add(room.xMax);
                ySet.Add(room.yMin);
                ySet.Add(room.yMax);
            }

            List<float> xCoords = new List<float>(xSet);
            List<float> yCoords = new List<float>(ySet);

            for (int i = xCoords.Count - 1; i > 0; i--)
                if (xCoords[i] - xCoords[i - 1] < 0.01f)
                    xCoords.RemoveAt(i);
            for (int i = yCoords.Count - 1; i > 0; i--)
                if (yCoords[i] - yCoords[i - 1] < 0.01f)
                    yCoords.RemoveAt(i);

            int cols = xCoords.Count - 1;
            int rows = yCoords.Count - 1;

            bool[,] inside = new bool[cols, rows];
            for (int c = 0; c < cols; c++)
            {
                for (int r = 0; r < rows; r++)
                {
                    float cx = (xCoords[c] + xCoords[c + 1]) / 2f;
                    float cy = (yCoords[r] + yCoords[r + 1]) / 2f;
                    Vector2 pt = new Vector2(cx, cy);
                    for (int ri = 0; ri < roomRects.Length; ri++)
                    {
                        if (roomRects[ri].Contains(pt))
                        {
                            inside[c, r] = true;
                            break;
                        }
                    }
                }
            }

            var hSegs = new List<(float xMin, float xMax, float y)>();
            for (int r = 0; r <= rows; r++)
            for (int c = 0; c < cols; c++)
            {
                bool below = (r > 0) && inside[c, r - 1];
                bool above = (r < rows) && inside[c, r];
                if (below != above)
                    hSegs.Add((xCoords[c], xCoords[c + 1], yCoords[r]));
            }

            var vSegs = new List<(float yMin, float yMax, float x)>();
            for (int c = 0; c <= cols; c++)
            for (int r = 0; r < rows; r++)
            {
                bool left = (c > 0) && inside[c - 1, r];
                bool right = (c < cols) && inside[c, r];
                if (left != right)
                    vSegs.Add((yCoords[r], yCoords[r + 1], xCoords[c]));
            }

            hSegs.Sort(
                (a, b) =>
                {
                    int cmp = a.y.CompareTo(b.y);
                    return cmp != 0 ? cmp : a.xMin.CompareTo(b.xMin);
                }
            );

            var mergedH = new List<(float xMin, float xMax, float y)>();
            foreach (var seg in hSegs)
            {
                if (mergedH.Count > 0)
                {
                    var last = mergedH[mergedH.Count - 1];
                    if (
                        Mathf.Abs(last.y - seg.y) < 0.001f
                        && Mathf.Abs(last.xMax - seg.xMin) < 0.001f
                    )
                    {
                        mergedH[mergedH.Count - 1] = (last.xMin, seg.xMax, last.y);
                        continue;
                    }
                }
                mergedH.Add(seg);
            }

            vSegs.Sort(
                (a, b) =>
                {
                    int cmp = a.x.CompareTo(b.x);
                    return cmp != 0 ? cmp : a.yMin.CompareTo(b.yMin);
                }
            );

            var mergedV = new List<(float yMin, float yMax, float x)>();
            foreach (var seg in vSegs)
            {
                if (mergedV.Count > 0)
                {
                    var last = mergedV[mergedV.Count - 1];
                    if (
                        Mathf.Abs(last.x - seg.x) < 0.001f
                        && Mathf.Abs(last.yMax - seg.yMin) < 0.001f
                    )
                    {
                        mergedV[mergedV.Count - 1] = (last.yMin, seg.yMax, last.x);
                        continue;
                    }
                }
                mergedV.Add(seg);
            }

            float wt = wallThickness;
            float halfWt = wt / 2f;

            foreach (var seg in mergedH)
            {
                float length = seg.xMax - seg.xMin + wt;
                float cx2 = (seg.xMin + seg.xMax) / 2f;
                outBoundaryWallRects.Add(new Rect(cx2 - length / 2f, seg.y - halfWt, length, wt));
            }

            foreach (var seg in mergedV)
            {
                float length = seg.yMax - seg.yMin + wt;
                float cy2 = (seg.yMin + seg.yMax) / 2f;
                outBoundaryWallRects.Add(new Rect(seg.x - halfWt, cy2 - length / 2f, wt, length));
            }
        }

        public static void ComputeInteriorWallRects(
            Rect[] roomRects,
            List<Rect> boundaryWallRects,
            Rect passage01,
            Rect passage02,
            float wallThickness,
            int interiorWallCount,
            float minWallLength,
            float maxWallLength,
            float wallMargin,
            List<Rect> outInteriorWallRects
        )
        {
            outInteriorWallRects.Clear();
            float iwt = wallThickness * 0.8f;

            int placed = 0,
                hCount = 0,
                vCount = 0;
            int attempts = 0;
            int maxAttempts = interiorWallCount * 20;
            int minPerOrientation = Mathf.CeilToInt(interiorWallCount * 0.4f);

            while (placed < interiorWallCount && attempts < maxAttempts)
            {
                attempts++;
                int roomIdx = Random.Range(0, 3);
                Rect room = roomRects[roomIdx];

                int remaining = interiorWallCount - placed;
                bool horizontal;
                if (hCount < minPerOrientation && remaining <= minPerOrientation - hCount)
                    horizontal = true;
                else if (vCount < minPerOrientation && remaining <= minPerOrientation - vCount)
                    horizontal = false;
                else
                    horizontal = Random.value > 0.5f;

                float length = Random.Range(minWallLength, maxWallLength);
                Rect wallRect;

                if (horizontal)
                {
                    float x = Random.Range(room.xMin + wallMargin, room.xMax - wallMargin - length);
                    float y = Random.Range(room.yMin + wallMargin, room.yMax - wallMargin);
                    wallRect = new Rect(x, y - iwt / 2f, length, iwt);
                }
                else
                {
                    float x = Random.Range(room.xMin + wallMargin, room.xMax - wallMargin);
                    float y = Random.Range(room.yMin + wallMargin, room.yMax - wallMargin - length);
                    wallRect = new Rect(x - iwt / 2f, y, iwt, length);
                }

                if (RectOverlaps(wallRect, passage01) || RectOverlaps(wallRect, passage02))
                    continue;

                bool tooClose = false;
                foreach (var bw in boundaryWallRects)
                    if (RectOverlaps(Expand(wallRect, 1f), bw))
                    {
                        tooClose = true;
                        break;
                    }
                if (tooClose)
                    continue;

                bool overlapsExisting = false;
                foreach (var iw in outInteriorWallRects)
                    if (RectOverlaps(Expand(wallRect, 1.5f), iw))
                    {
                        overlapsExisting = true;
                        break;
                    }
                if (overlapsExisting)
                    continue;

                outInteriorWallRects.Add(wallRect);
                if (horizontal)
                    hCount++;
                else
                    vCount++;
                placed++;
            }
        }

        public static bool RectOverlaps(Rect a, Rect b)
        {
            return a.xMin < b.xMax && a.xMax > b.xMin && a.yMin < b.yMax && a.yMax > b.yMin;
        }

        public static Rect Expand(Rect r, float amount)
        {
            return new Rect(
                r.x - amount,
                r.y - amount,
                r.width + 2f * amount,
                r.height + 2f * amount
            );
        }
    }
}
