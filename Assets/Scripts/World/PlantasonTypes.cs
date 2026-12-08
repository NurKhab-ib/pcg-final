using System;
using UnityEngine;

namespace World {
    public enum BiomeType {
        AncientGarden,
        BloomingMeadow,
        WhisperingMarsh,
        ResonanceGrove
    }

    public enum MusicCategory {
        Rhythm,
        Bass,
        Strings,
        Melody,
        Ambient
    }

    public enum PlantRarity {
        Common,
        Uncommon,
        Rare,
        Unique
    }

    public enum InstrumentType {
        Shaker,
        Drum,
        PluckedBass,
        Drone,
        PluckedString,
        Chord,
        Bell,
        Flute,
        Ambient
    }

    public enum TerrainType {
        Wall,
        MeadowFloor,
        MarshFloor,
        GroveFloor,
        GardenSoil,
        ShallowWater,
        StoneFloor
    }

    public enum MusicSectionType {
        Intro,
        Main,
        Variation,
        Ending
    }

    [Serializable]
    public class CellData {
        public BiomeType biome;
        public TerrainType terrain;
        public bool walkable;
        public bool isGarden;
        public bool isWater;
        public int plantCount;
        public float moisture;
        public float fertility;
        public float light;
        public float elevation;
    }

    [Serializable]
    public class PlantDefinition {
        public string id;
        public string displayName;
        public string latinName;
        public string description;
        public PlantRarity rarity;
        public BiomeType[] biomes;
        public MusicCategory category;
        public InstrumentType instrument;
        public float minMoisture;
        public float minFertility;
        public float minLight;
        public float maxLight;
        public bool requiresNearbyWater;
        public int[] notes;
        public float[] beats;
        public float noteLength;
        public Color color;
        public Sprite sprite;

        public bool CanGrowAt(WorldGrid world, Vector2Int cell) {
            if (!world.InBounds(cell.x, cell.y)) return false;
            CellData data = world.GetCell(cell.x, cell.y);
            if (!data.walkable || data.isWater || !data.isGarden) return false;
            if (data.moisture < minMoisture || data.fertility < minFertility || data.light < minLight) return false;
            if (maxLight >= 0f && data.light > maxLight) return false;
            return !requiresNearbyWater || world.HasWaterNear(cell, 1);
        }

        public bool CanSpawnAt(WorldGrid world, Vector2Int cell) {
            if (!world.InBounds(cell.x, cell.y)) return false;
            CellData data = world.GetCell(cell.x, cell.y);
            if (!data.walkable || data.isGarden || data.isWater || !ContainsBiome(data.biome)) return false;
            if (data.moisture < minMoisture || data.fertility < minFertility || data.light < minLight) return false;
            if (maxLight >= 0f && data.light > maxLight) return false;
            return !requiresNearbyWater || world.HasWaterNear(cell, 1);
        }

        public bool ContainsBiome(BiomeType biome) {
            if (biomes == null) return false;
            for (int i = 0; i < biomes.Length; i++)
                if (biomes[i] == biome)
                    return true;
            return false;
        }
    }

    [Serializable]
    public class PlantasonSeedEntry {
        public string id;
        public int count;
    }

    public class WorldGrid {
        private readonly CellData[,] cells;
        public int Width { get; private set; }
        public int Height { get; private set; }
        public Vector2Int GardenCenter { get; set; }

        public WorldGrid(int width, int height) {
            Width = width;
            Height = height;
            cells = new CellData[width, height];
            for (int x = 0; x < width; x++)
            for (int y = 0; y < height; y++)
                cells[x, y] = new CellData();
        }

        public bool InBounds(int x, int y) {
            return x >= 0 && y >= 0 && x < Width && y < Height;
        }

        public CellData GetCell(int x, int y) {
            return InBounds(x, y) ? cells[x, y] : null;
        }

        public bool IsWalkable(Vector2 worldPosition) {
            Vector2Int cell = WorldToCell(worldPosition);
            CellData data = GetCell(cell.x, cell.y);
            return data != null && data.walkable;
        }

        public Vector2Int WorldToCell(Vector2 worldPosition) {
            return new Vector2Int(Mathf.RoundToInt(worldPosition.x), Mathf.RoundToInt(worldPosition.y));
        }

        public Vector3 CellToWorld(Vector2Int cell) {
            return new Vector3(cell.x, cell.y, 0f);
        }

        public bool HasWaterNear(Vector2Int cell, int distance) {
            for (int x = -distance; x <= distance; x++) {
                for (int y = -distance; y <= distance; y++) {
                    if (x == 0 && y == 0) continue;
                    CellData nearby = GetCell(cell.x + x, cell.y + y);
                    if (nearby != null && nearby.isWater) return true;
                }
            }

            return false;
        }

        public bool IsGardenCell(Vector2Int cell) {
            CellData data = GetCell(cell.x, cell.y);
            return data != null && data.isGarden;
        }
    }
}