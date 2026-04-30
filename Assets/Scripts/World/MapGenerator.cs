using System.Collections.Generic;
using Prototype4.Core;
using Unity.AI.Navigation;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.Rendering.Universal;

namespace Prototype4.World
{
    public class MapGenerator : Singleton<MapGenerator>
    {
        [Header("Map Settings")]
        [SerializeField]
        private float baseRoomSize = 20f;

        [SerializeField, Range(0f, 0.5f)]
        private float sizeVariation = 0.25f;

        [SerializeField]
        private float wallThickness = 0.51f;

        [Header("Interior Walls")]
        [SerializeField]
        private int interiorWallCount = 15;

        [SerializeField]
        private float minWallLength = 2f;

        [SerializeField]
        private float maxWallLength = 6f;

        [SerializeField]
        private float wallMargin = 2f;

        [Header("Visual")]
        [SerializeField]
        private Color boundaryColor = new Color(0.55f, 0.55f, 0.52f, 1f);

        [SerializeField]
        private Color interiorWallColor = new Color(0.22f, 0.17f, 0.10f, 1f);

        [SerializeField]
        private Color floorColor = new Color(0.02f, 0.02f, 0.04f, 1f);

        [SerializeField]
        private int wallSortingOrder = 10;

        [SerializeField]
        private int floorSortingOrder = -10;

        [SerializeField]
        private float boundaryThicknessMultiplier = 1.25f;

        [HideInInspector]
        public Rect[] roomRects;

        [HideInInspector]
        public List<Rect> allWallRects = new List<Rect>();

        [HideInInspector]
        public List<Rect> boundaryWallRects = new List<Rect>();

        [HideInInspector]
        public List<Rect> interiorWallRectList = new List<Rect>();

        [HideInInspector]
        public Bounds mapBounds;

        [HideInInspector]
        public Rect passage01;

        [HideInInspector]
        public Rect passage02;

        private const float OUTLINE_THICKNESS = 0.06f;

        private NavMeshSurface bakeSurface;

        public NavMeshSurface BakeSurface
        {
            get
            {
                if (bakeSurface == null)
                    bakeSurface = GameObject.Find("MapMesh").GetComponent<NavMeshSurface>();

                return bakeSurface;
            }
        }

        private Sprite pixelSprite;
        private Sprite stoneBrickSprite;
        private Material unlitMaterial;
        private Material litMaterial;
        private Transform mapParent;

        protected override void Awake()
        {
            base.Awake();
            if (Instance != this)
                return;

            pixelSprite = ProceduralTextureFactory.CreatePixelSprite();
            stoneBrickSprite = ProceduralTextureFactory.CreateStoneBrickSprite(boundaryColor);
            CreateUnlitMaterial();
            CreateLitMaterial();
            GenerateMap();
        }

        private void CreateUnlitMaterial()
        {
            Shader unlitShader = Shader.Find("Universal Render Pipeline/2D/Sprite-Unlit-Default");
            unlitMaterial =
                unlitShader != null
                    ? new Material(unlitShader)
                    : new Material(Shader.Find("Sprites/Default"));
        }

        private void CreateLitMaterial()
        {
            Shader litShader = Shader.Find("Universal Render Pipeline/2D/Sprite-Lit-Default");
            litMaterial =
                litShader != null
                    ? new Material(litShader)
                    : new Material(Shader.Find("Sprites/Default"));
        }

        private void GenerateMap()
        {
            mapParent = new GameObject("MapObjects").transform;
            mapParent.SetParent(transform);

            roomRects = new Rect[3];

            GenerateRooms();
            CalculateMapBounds();

            WallComputer.ComputeBoundaryWallRects(roomRects, wallThickness, boundaryWallRects);

            WallComputer.ComputeInteriorWallRects(
                roomRects,
                boundaryWallRects,
                passage01,
                passage02,
                wallThickness,
                interiorWallCount,
                minWallLength,
                maxWallLength,
                wallMargin,
                interiorWallRectList
            );

            allWallRects.Clear();
            allWallRects.AddRange(boundaryWallRects);
            allWallRects.AddRange(interiorWallRectList);

            CreateVoidFill();
            CreateRoomFloors();
            CreateAllWallObjects();

            NavMeshSurface surface = BakeSurface;
            surface.overrideVoxelSize = true;
            surface.voxelSize = 0.1f;
            surface.BuildNavMesh();
        }

        private void GenerateRooms()
        {
            float s0 = baseRoomSize * Random.Range(1f - sizeVariation, 1f + sizeVariation);
            float s1 = baseRoomSize * Random.Range(1f - sizeVariation, 1f + sizeVariation);
            float s2 = baseRoomSize * Random.Range(1f - sizeVariation, 1f + sizeVariation);

            roomRects[0] = new Rect(-s0 / 2f, -s0 / 2f, s0, s0);

            float overlap1 = Random.Range(0f, Mathf.Min(s0, s1) * 0.25f);
            float minPassageH = Mathf.Min(s0, s1) / 3f;
            float maxOffsetH = (Mathf.Min(s0, s1) - minPassageH) / 2f;
            float yOff1 = Random.Range(-maxOffsetH, maxOffsetH);
            roomRects[1] = new Rect(s0 / 2f - overlap1, -s1 / 2f + yOff1, s1, s1);

            float overlap2 = Random.Range(0f, Mathf.Min(s0, s2) * 0.25f);
            float minPassageV = Mathf.Min(s0, s2) / 3f;
            float maxOffsetV = (Mathf.Min(s0, s2) - minPassageV) / 2f;
            float xOff2 = Random.Range(-maxOffsetV, maxOffsetV);
            roomRects[2] = new Rect(-s2 / 2f + xOff2, -s0 / 2f - s2 + overlap2, s2, s2);

            if (roomRects[1].xMin < roomRects[0].xMax && roomRects[2].yMax > roomRects[0].yMin)
            {
                float gap = roomRects[1].yMin - roomRects[2].yMax;
                if (gap > 0)
                {
                    var r2 = roomRects[2];
                    roomRects[2] = new Rect(r2.x, r2.y, r2.width, r2.height + gap);
                }
            }

            passage01 = RoomIntersection(roomRects[0], roomRects[1]);
            passage02 = RoomIntersection(roomRects[0], roomRects[2]);
        }

        private Rect RoomIntersection(Rect a, Rect b)
        {
            float xMin = Mathf.Max(a.xMin, b.xMin);
            float xMax = Mathf.Min(a.xMax, b.xMax);
            float yMin = Mathf.Max(a.yMin, b.yMin);
            float yMax = Mathf.Min(a.yMax, b.yMax);

            if (xMax - xMin < wallThickness * 2f)
            {
                float mid = (xMin + xMax) / 2f;
                xMin = mid - wallThickness;
                xMax = mid + wallThickness;
            }
            if (yMax - yMin < wallThickness * 2f)
            {
                float mid = (yMin + yMax) / 2f;
                yMin = mid - wallThickness;
                yMax = mid + wallThickness;
            }

            return new Rect(xMin, yMin, xMax - xMin, yMax - yMin);
        }

        private void CalculateMapBounds()
        {
            float minX = float.MaxValue,
                minY = float.MaxValue;
            float maxX = float.MinValue,
                maxY = float.MinValue;

            foreach (var r in roomRects)
            {
                if (r.xMin < minX)
                    minX = r.xMin;
                if (r.yMin < minY)
                    minY = r.yMin;
                if (r.xMax > maxX)
                    maxX = r.xMax;
                if (r.yMax > maxY)
                    maxY = r.yMax;
            }

            mapBounds = new Bounds(
                new Vector3((minX + maxX) / 2f, (minY + maxY) / 2f, 0f),
                new Vector3(maxX - minX, maxY - minY, 0f)
            );
        }

        private void CreateVoidFill()
        {
            const float size = 300f;
            GameObject voidObj = new GameObject("VoidFill");
            voidObj.transform.SetParent(mapParent);
            voidObj.transform.position = new Vector3(mapBounds.center.x, mapBounds.center.y, 0f);
            voidObj.transform.localScale = new Vector3(size, size, 1f);

            SpriteRenderer sr = voidObj.AddComponent<SpriteRenderer>();
            sr.sprite = pixelSprite;
            sr.color = Color.black;
            sr.sortingOrder = floorSortingOrder - 10;
            sr.material = unlitMaterial;
        }

        private void CreateRoomFloors()
        {
            foreach (var room in roomRects)
            {
                GameObject floorObj = new GameObject("RoomFloor");
                floorObj.transform.SetParent(mapParent);
                floorObj.transform.position = new Vector3(room.center.x, room.center.y, 0f);
                floorObj.transform.localScale = new Vector3(room.width, room.height, 1f);

                SpriteRenderer sr = floorObj.AddComponent<SpriteRenderer>();
                sr.sprite = pixelSprite;
                sr.color = floorColor;
                sr.sortingOrder = floorSortingOrder;
            }
        }

        private void CreateAllWallObjects()
        {
            GameObject boundaryParent = new GameObject("BoundaryWalls");
            boundaryParent.transform.SetParent(mapParent);
            boundaryParent.AddComponent<CompositeShadowCaster2D>();

            CreateBoundaryWallObjects(boundaryParent.transform);
            CreateInteriorWallObjects();
        }

        private void CreateBoundaryWallObjects(Transform wallParent)
        {
            foreach (var wall in boundaryWallRects)
            {
                bool isH = wall.width > wall.height;
                float fullW = isH
                    ? wall.width + OUTLINE_THICKNESS * 2f
                    : wall.width * boundaryThicknessMultiplier;
                float fullH = isH
                    ? wall.height * boundaryThicknessMultiplier
                    : wall.height + OUTLINE_THICKNESS * 2f;
                float stoneW = isH ? wall.width : fullW - OUTLINE_THICKNESS * 2f;
                float stoneH = isH ? fullH - OUTLINE_THICKNESS * 2f : wall.height;

                CreateWallWithOutline(
                    wall.center,
                    new Vector2(wall.width, wall.height),
                    new Vector2(fullW, fullH),
                    new Vector2(stoneW, stoneH),
                    stoneBrickSprite,
                    true,
                    wallParent
                );
            }
        }

        private void CreateInteriorWallObjects()
        {
            foreach (var wall in interiorWallRectList)
            {
                Sprite wallSprite = ProceduralTextureFactory.CreateInteriorWallSprite(
                    wall.width,
                    wall.height,
                    interiorWallColor
                );
                Vector2 colliderSize = new Vector2(wall.width, wall.height);
                Vector2 outlineSize = new Vector2(
                    wall.width + OUTLINE_THICKNESS * 2f,
                    wall.height + OUTLINE_THICKNESS * 2f
                );

                CreateWallWithOutline(
                    wall.center,
                    colliderSize,
                    outlineSize,
                    colliderSize,
                    wallSprite,
                    false
                );
            }
        }

        private GameObject CreateWallWithOutline(
            Vector2 position,
            Vector2 colliderSize,
            Vector2 outlineSize,
            Vector2 brickSize,
            Sprite sprite,
            bool tiled = true,
            Transform wallParent = null
        )
        {
            GameObject wallObj = new GameObject("Wall");
            wallObj.transform.SetParent(wallParent != null ? wallParent : mapParent);
            wallObj.transform.position = new Vector3(position.x, position.y, 0f);

            GameObject outlineObj = new GameObject("Outline");
            outlineObj.transform.SetParent(wallObj.transform, false);
            outlineObj.transform.localPosition = Vector3.zero;
            outlineObj.transform.localScale = new Vector3(outlineSize.x, outlineSize.y, 1f);

            SpriteRenderer outlineSr = outlineObj.AddComponent<SpriteRenderer>();
            outlineSr.sprite = pixelSprite;
            outlineSr.color = Color.black;
            outlineSr.sortingOrder = wallSortingOrder - 1;
            outlineSr.material = litMaterial;

            SpriteRenderer sr = wallObj.AddComponent<SpriteRenderer>();
            sr.sprite = sprite;
            sr.color = Color.white;
            sr.material = litMaterial;

            if (tiled)
            {
                sr.drawMode = SpriteDrawMode.Tiled;
                sr.tileMode = SpriteTileMode.Continuous;
                sr.size = brickSize;
            }
            sr.sortingOrder = wallSortingOrder;

            BoxCollider2D col = wallObj.AddComponent<BoxCollider2D>();
            col.size = colliderSize;

            wallObj.tag = "Wall";

            GameObject aStarCollider = new GameObject("AStarCollider");
            aStarCollider.transform.SetParent(wallObj.transform);
            aStarCollider.transform.localPosition = Vector3.zero;
            aStarCollider.layer = LayerMask.NameToLayer("Wall");

            NavMeshObstacle obstacle = aStarCollider.AddComponent<NavMeshObstacle>();
            obstacle.carving = true;
            obstacle.size = new Vector3(outlineSize.x, outlineSize.y, 10f);

            ShadowCaster2D shadowCaster = wallObj.AddComponent<ShadowCaster2D>();
            shadowCaster.castsShadows = true;
            shadowCaster.selfShadows = false;
            shadowCaster.castingOption = ShadowCaster2D.ShadowCastingOptions.CastShadow;
            ShadowCasterHelper.SetBoxShape(shadowCaster, outlineSize);

            return wallObj;
        }

        public void RegenerateMap()
        {
            if (mapParent != null)
                Destroy(mapParent.gameObject);

            allWallRects.Clear();
            boundaryWallRects.Clear();
            interiorWallRectList.Clear();
            GenerateMap();
        }

        public static bool IsPointInMap(Vector2 pos)
        {
            if (Instance == null)
                return true;
            foreach (var room in Instance.roomRects)
            {
                if (room.Contains(pos))
                    return true;
            }
            return false;
        }

        public static bool IsPointInWall(Vector2 pos, float margin = 0f)
        {
            if (Instance == null)
                return false;
            foreach (var wall in Instance.allWallRects)
            {
                Rect expanded =
                    (margin > 0f)
                        ? new Rect(
                            wall.x - margin,
                            wall.y - margin,
                            wall.width + 2f * margin,
                            wall.height + 2f * margin
                        )
                        : wall;
                if (expanded.Contains(pos))
                    return true;
            }
            return false;
        }

        public static bool IsPositionValid(Vector2 pos, float margin = 0f)
        {
            return IsPointInMap(pos) && !IsPointInWall(pos, margin);
        }

        public static Vector2 GetRandomValidPosition(int maxAttempts = 30)
        {
            if (Instance == null)
                return Vector2.zero;
            for (int i = 0; i < maxAttempts; i++)
            {
                int roomIdx = Random.Range(0, Instance.roomRects.Length);
                Rect room = Instance.roomRects[roomIdx];
                float x = Random.Range(room.xMin + 1f, room.xMax - 1f);
                float y = Random.Range(room.yMin + 1f, room.yMax - 1f);
                Vector2 pos = new Vector2(x, y);
                if (!IsPointInWall(pos, 0.5f))
                    return pos;
            }
            return Vector2.zero;
        }

        public static Vector2 ClampToMap(Vector2 pos)
        {
            if (Instance == null)
                return pos;
            if (IsPointInMap(pos))
                return pos;

            float bestDist = float.MaxValue;
            Vector2 bestPos = pos;
            foreach (var room in Instance.roomRects)
            {
                float cx = Mathf.Clamp(pos.x, room.xMin + 0.1f, room.xMax - 0.1f);
                float cy = Mathf.Clamp(pos.y, room.yMin + 0.1f, room.yMax - 0.1f);
                Vector2 clamped = new Vector2(cx, cy);
                float dist = Vector2.Distance(pos, clamped);
                if (dist < bestDist)
                {
                    bestDist = dist;
                    bestPos = clamped;
                }
            }
            return bestPos;
        }
    }
}
