using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using UnityEngine;
using UnityEngine.Tilemaps;
using World.Gen;
using World.Terrain;
using Object = UnityEngine.Object;

namespace World {
    public class PlantasonWorldRenderer : MonoBehaviour {
        private const int ChunkCells = 12;

        [Header("Tilemaps")] [SerializeField] private Tilemap groundTilemap;
        [SerializeField] private Tilemap waterTilemap;
        [SerializeField] private Tilemap wallTilemap;

        [Header("Procedural ground")] [SerializeField, Range(24, 80)]
        private int pixelsPerCell = 48;

        [SerializeField] private TerrainPalette palette = new TerrainPalette();

        [Header("Hand drawn details")] [SerializeField, Range(0.3f, 1.2f)]
        private float detailSpacing = 0.46f;

        [SerializeField, Range(0f, 1f)] private float detailDensity = 0.7f;
        [SerializeField, Range(0f, 1.2f)] private float detailStrength = 0.9f;

        [Header("Debug (use the context menu to repaint)")] [SerializeField]
        private GroundViewMode viewMode = GroundViewMode.Final;

        private readonly List<Object> generatedAssets = new List<Object>();
        private readonly Dictionary<Vector2Int, GameObject> plantPatches = new Dictionary<Vector2Int, GameObject>();
        private Transform groundRoot;
        private Sprite patchSprite;
        private WorldGrid currentWorld;
        private int worldSeed;

        public void DrawWorld(WorldGrid world, int seed) {
            if (!HasRequiredReferences()) return;
            currentWorld = world;
            worldSeed = seed;

            groundTilemap.ClearAllTiles();
            waterTilemap.ClearAllTiles();
            wallTilemap.ClearAllTiles();
            ClearEdgeDetailTiles(world);
            ClearGeneratedAssets();

            groundRoot = new GameObject("Procedural Ground").transform;
            groundRoot.SetParent(groundTilemap.transform.parent, true);

            DrawWalls(world);
            DrawGround(world, seed);

            patchSprite = CreatePatchSprite(seed);

            // for (int x = 0; x < world.Width; x++) {
            //     for (int y = 0; y < world.Height; y++) {
            //         RefreshCell(world, new Vector2Int(x, y));
            //     }
            // }
        }

        // adds or removes the soft shadow under a plant
        // public void RefreshCell(WorldGrid world, Vector2Int cell) {
        //     if (world == null || patchSprite == null || !world.InBounds(cell.x, cell.y)) return;
        //     CellData data = world.GetCell(cell.x, cell.y);
        //     if (data == null || data.terrain == TerrainType.Wall) return;
        //
        //     GameObject patch;
        //     bool exists = plantPatches.TryGetValue(cell, out patch);
        //
        //     if (data.plantCount > 0 && !exists) {
        //         patch = CreateSpriteObject("Plant Patch", patchSprite,
        //             CellCenter(cell.x, cell.y) + new Vector3(0f, -0.08f, 0f), 1);
        //         patch.transform.localScale = new Vector3(0.9f, 0.65f, 1f);
        //         plantPatches.Add(cell, patch);
        //     }
        //     else if (data.plantCount <= 0 && exists) {
        //         Destroy(patch);
        //         plantPatches.Remove(cell);
        //     }
        // }

        [ContextMenu("Repaint ground (play mode)")]
        private void Repaint() {
            if (Application.isPlaying && currentWorld != null) DrawWorld(currentWorld, worldSeed);
        }

        private void DrawGround(WorldGrid world, int seed) {
            TerrainBlendMap map = new TerrainBlendMap(world, seed);
            TerrainPainter painter = new TerrainPainter(world, map, palette, seed);
            TerrainCanvas canvas = new TerrainCanvas(world.Width, world.Height, pixelsPerCell);
            PaintPixels(canvas, painter);

            if (viewMode == GroundViewMode.Final) {
                TerrainDecorator decorator = new TerrainDecorator(canvas, map, painter, seed, detailStrength);
                decorator.Decorate(world, detailSpacing, detailDensity);
            }

            CreateChunks(world, canvas);
        }

        private void PaintPixels(TerrainCanvas canvas, TerrainPainter painter) {
            GroundViewMode mode = viewMode;
            Action<int> paintRow = py => {
                float[] weights = new float[TerrainBlendMap.SurfaceCount];
                float y = (py + 0.5f) / canvas.PixelsPerCell - 0.5f;
                for (int px = 0; px < canvas.Width; px++) {
                    float x = (px + 0.5f) / canvas.PixelsPerCell - 0.5f;
                    canvas.Pixels[py * canvas.Width + px] = painter.Pixel(x, y, weights, mode);
                }
            };

#if UNITY_WEBGL
        for (int py = 0; py < canvas.Height; py++) paintRow(py);
#else
            Parallel.For(0, canvas.Height, paintRow);
#endif
        }

        // one huge texture can be too big for the gpu, so we cut the canvas into chunks
        private void CreateChunks(WorldGrid world, TerrainCanvas canvas) {
            int ppu = canvas.PixelsPerCell;
            Vector3 origin = CellCenter(0, 0) - new Vector3(0.5f, 0.5f, 0f);

            for (int cellX = 0; cellX < world.Width; cellX += ChunkCells)
            for (int cellY = 0; cellY < world.Height; cellY += ChunkCells) {
                int width = Mathf.Min(ChunkCells, world.Width - cellX) * ppu;
                int height = Mathf.Min(ChunkCells, world.Height - cellY) * ppu;

                Color32[] pixels = new Color32[width * height];
                for (int row = 0; row < height; row++)
                    Array.Copy(canvas.Pixels, (cellY * ppu + row) * canvas.Width + cellX * ppu, pixels, row * width,
                        width);

                Texture2D texture = new Texture2D(width, height, TextureFormat.RGBA32, true, false);
                texture.name = "Ground chunk " + cellX + " " + cellY;
                texture.wrapMode = TextureWrapMode.Clamp;
                texture.filterMode = FilterMode.Trilinear;
                texture.SetPixels32(pixels);
                texture.Apply(true, true);

                Sprite sprite = Sprite.Create(texture, new Rect(0, 0, width, height), Vector2.zero, ppu, 0,
                    SpriteMeshType.FullRect);
                generatedAssets.Add(texture);
                generatedAssets.Add(sprite);
                CreateSpriteObject(texture.name, sprite, origin + new Vector3(cellX, cellY, 0f), 0);
            }
        }

        // the new sprites use the same sorting layer and material as the old ground tilemap
        private GameObject CreateSpriteObject(string objectName, Sprite sprite, Vector3 position, int orderOffset) {
            GameObject item = new GameObject(objectName);
            item.transform.SetParent(groundRoot, true);
            item.transform.position = position;

            SpriteRenderer spriteRenderer = item.AddComponent<SpriteRenderer>();
            spriteRenderer.sprite = sprite;

            TilemapRenderer groundRenderer = groundTilemap.GetComponent<TilemapRenderer>();
            if (groundRenderer != null) {
                spriteRenderer.sharedMaterial = groundRenderer.sharedMaterial;
                spriteRenderer.sortingLayerID = groundRenderer.sortingLayerID;
                spriteRenderer.sortingOrder = groundRenderer.sortingOrder + orderOffset;
            }

            return item;
        }

        private Vector3 CellCenter(int x, int y) {
            return groundTilemap.GetCellCenterWorld(new Vector3Int(x, y, 0));
        }

        // irregular soft spot, like turned earth around a plant
        private Sprite CreatePatchSprite(int seed) {
            const int size = 64;
            Texture2D texture = new Texture2D(size, size, TextureFormat.RGBA32, false, false);
            texture.wrapMode = TextureWrapMode.Clamp;

            Color[] pixels = new Color[size * size];
            for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++) {
                float nx = (x + 0.5f) / size * 2f - 1f;
                float ny = (y + 0.5f) / size * 2f - 1f;
                float distance = Mathf.Sqrt(nx * nx + ny * ny)
                                 + (ProceduralNoise.Fbm(nx * 3f, ny * 3f, seed + 701, 3) - 0.5f) * 0.5f;
                float alpha = (1f - TerrainBlendMap.Smooth(0.35f, 0.85f, distance)) * 0.24f;
                pixels[y * size + x] = new Color(0.08f, 0.05f, 0.04f, alpha);
            }

            texture.SetPixels(pixels);
            texture.Apply(false, true);

            Sprite sprite = Sprite.Create(texture, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), size);
            generatedAssets.Add(texture);
            generatedAssets.Add(sprite);
            return sprite;
        }

        private void DrawWalls(WorldGrid world) {
            TileBase boundary = CreateBoundaryTile();
            for (int x = 0; x < world.Width; x++)
            for (int y = 0; y < world.Height; y++) {
                if (world.GetCell(x, y).terrain == TerrainType.Wall)
                    wallTilemap.SetTile(new Vector3Int(x, y, 0), boundary);
            }
        }

        // flat color, the same as the dark edge of the painted ground
        private TileBase CreateBoundaryTile() {
            var texture = new Texture2D(4, 4, TextureFormat.RGBA32, false, false);
            texture.wrapMode = TextureWrapMode.Clamp;

            Color32[] pixels = new Color32[16];
            for (int i = 0; i < pixels.Length; i++) pixels[i] = new Color32(20, 21, 22, 255);
            texture.SetPixels32(pixels);
            texture.Apply(false, true);

            var sprite = Sprite.Create(texture, new Rect(0, 0, 4, 4), new Vector2(0.5f, 0.5f), 4, 0,
                SpriteMeshType.FullRect);
            var tile = ScriptableObject.CreateInstance<Tile>();
            tile.sprite = sprite;
            tile.colliderType = Tile.ColliderType.None;

            generatedAssets.Add(texture);
            generatedAssets.Add(sprite);
            generatedAssets.Add(tile);
            return tile;
        }

        private void ClearEdgeDetailTiles(WorldGrid world) {
            Transform grid = groundTilemap.transform.parent;
            if (grid == null) return;
            Transform detailTransform = grid.Find("DetailTilemap");
            Tilemap detail = detailTransform != null ? detailTransform.GetComponent<Tilemap>() : null;
            if (detail == null) return;

            foreach (Vector3Int point in detail.cellBounds.allPositionsWithin) {
                if (point.x <= 0 || point.y <= 0 || point.x >= world.Width - 1 || point.y >= world.Height - 1)
                    detail.SetTile(point, null);
            }
        }

        private void ClearGeneratedAssets() {
            if (groundRoot != null) Destroy(groundRoot.gameObject);
            groundRoot = null;
            plantPatches.Clear();
            patchSprite = null;

            for (int i = 0; i < generatedAssets.Count; i++)
                if (generatedAssets[i] != null)
                    Destroy(generatedAssets[i]);
            generatedAssets.Clear();
        }

        private void OnDestroy() {
            ClearGeneratedAssets();
        }

        private bool HasRequiredReferences() {
            if (groundTilemap == null || waterTilemap == null || wallTilemap == null) {
                Debug.LogError("Plantason: assign Ground, Water and Wall Tilemaps to PlantasonWorldRenderer.");
                return false;
            }

            return true;
        }
    }
}