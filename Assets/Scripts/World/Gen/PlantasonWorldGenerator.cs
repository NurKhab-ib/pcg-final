using System.Collections.Generic;
using UnityEngine;

namespace World.Gen {
    public static class PlantasonWorldGenerator {
        public const int MapWidth = 72;
        public const int MapHeight = 48;

        public static readonly Vector2Int MeadowCenter = new Vector2Int(14, 35);
        public static readonly Vector2Int MarshCenter = new Vector2Int(57, 32);
        public static readonly Vector2Int GroveCenter = new Vector2Int(53, 8);

        public static WorldGrid Generate(int seed) {
            WorldGrid world = new WorldGrid(MapWidth, MapHeight);
            Vector2Int garden = new Vector2Int(MapWidth / 2, MapHeight / 2);
            world.GardenCenter = garden;

            for (int x = 0; x < MapWidth; x++) {
                for (int y = 0; y < MapHeight; y++) {
                    CellData cell = world.GetCell(x, y);
                    Vector2Int point = new Vector2Int(x, y);
                    bool edge = x == 0 || y == 0 || x == MapWidth - 1 || y == MapHeight - 1;
                    bool entrance = x == 0 && Mathf.Abs(y - MapHeight / 2) <= 2;

                    if (edge && !entrance) {
                        cell.terrain = TerrainType.Wall;
                        cell.walkable = false;
                        cell.biome = BiomeType.AncientGarden;
                        continue;
                    }

                    float moistureNoise = Noise(x, y, seed, 0.075f, 11);
                    float fertilityNoise = Noise(x, y, seed, 0.061f, 29);
                    float lightNoise = Noise(x, y, seed, 0.083f, 47);
                    float heightNoise = Noise(x, y, seed, 0.045f, 73);

                    BiomeType biome = GetBiome(point, seed);
                    cell.biome = biome;
                    cell.elevation = heightNoise;
                    cell.moisture = GetMoisture(biome, moistureNoise);
                    cell.fertility = GetFertility(biome, fertilityNoise);
                    cell.light = GetLight(biome, lightNoise);
                    cell.walkable = true;
                    cell.terrain = GetFloor(biome);

                    float gardenDistance = Vector2.Distance(point, garden);
                    bool gardenCell = Mathf.Abs(x - garden.x) <= 6 && Mathf.Abs(y - garden.y) <= 4;
                    if (gardenCell) {
                        cell.biome = BiomeType.AncientGarden;
                        cell.isGarden = true;
                        cell.terrain = TerrainType.GardenSoil;
                        cell.moisture = x <= garden.x - 3 ? 0.82f : 0.50f;
                        cell.fertility = 0.82f;
                        cell.light = x >= garden.x + 3 ? 0.24f : (x <= garden.x - 3 ? 0.82f : 0.55f);
                    }
                    else if (gardenDistance < 8f) {
                        cell.biome = BiomeType.AncientGarden;
                    }

                    if (Mathf.Abs(x - garden.x) <= 1 && Mathf.Abs(y - garden.y) <= 1) {
                        cell.isGarden = false;
                        cell.terrain = TerrainType.StoneFloor;
                        cell.biome = BiomeType.AncientGarden;
                    }

                    if (biome == BiomeType.WhisperingMarsh && moistureNoise > 0.80f && !gardenCell) {
                        cell.terrain = TerrainType.ShallowWater;
                        cell.isWater = true;
                    }

                    if (entrance) {
                        cell.biome = BiomeType.BloomingMeadow;
                        cell.terrain = TerrainType.StoneFloor;
                        cell.walkable = true;
                    }
                }
            }

            ApplyTileRules(world);
            AddGardenWater(world);
            return world;
        }

        private static void ApplyTileRules(WorldGrid world) {
            List<Vector2Int> isolatedWater = new List<Vector2Int>();

            for (int x = 1; x < world.Width - 1; x++) {
                for (int y = 1; y < world.Height - 1; y++) {
                    CellData cell = world.GetCell(x, y);
                    if (cell.isWater) {
                        int waterNeighbors = 0;
                        for (int dx = -1; dx <= 1; dx++) {
                            for (int dy = -1; dy <= 1; dy++) {
                                if (dx == 0 && dy == 0) continue;
                                CellData nearby = world.GetCell(x + dx, y + dy);
                                if (nearby != null && nearby.isWater) waterNeighbors++;
                            }
                        }

                        if (waterNeighbors == 0) isolatedWater.Add(new Vector2Int(x, y));
                    }
                }
            }

            for (int i = 0; i < isolatedWater.Count; i++) {
                Vector2Int point = isolatedWater[i];
                CellData cell = world.GetCell(point.x, point.y);
                cell.isWater = false;
                cell.terrain = GetFloor(cell.biome);
            }

            for (int x = 1; x < world.Width - 1; x++) {
                for (int y = 1; y < world.Height - 1; y++) {
                    CellData cell = world.GetCell(x, y);
                    if (cell.biome == BiomeType.AncientGarden || cell.isWater) continue;

                    int otherBiomeNeighbors = 0;
                    for (int dx = -1; dx <= 1; dx++) {
                        for (int dy = -1; dy <= 1; dy++) {
                            if (dx == 0 && dy == 0) continue;
                            CellData nearby = world.GetCell(x + dx, y + dy);
                            if (nearby != null && nearby.biome != cell.biome &&
                                nearby.biome != BiomeType.AncientGarden) {
                                otherBiomeNeighbors++;
                            }
                        }
                    }

                    if (otherBiomeNeighbors >= 4) cell.terrain = TerrainType.StoneFloor;
                }
            }
        }

        private static void AddGardenWater(WorldGrid world) {
            Vector2Int center = world.GardenCenter;
            Vector2Int[] waterCells = {
                new Vector2Int(center.x - 7, center.y),
                new Vector2Int(center.x - 7, center.y + 1),
                new Vector2Int(center.x - 6, center.y + 5),
                new Vector2Int(center.x + 7, center.y - 2)
            };

            for (int i = 0; i < waterCells.Length; i++) {
                CellData cell = world.GetCell(waterCells[i].x, waterCells[i].y);
                if (cell == null) continue;
                cell.isWater = true;
                cell.terrain = TerrainType.ShallowWater;
                cell.walkable = true;
            }
        }

        private static BiomeType GetBiome(Vector2Int point, int seed) {
            float warp = (Noise(point.x, point.y, seed, 0.035f, 91) - 0.5f) * 8f;
            Vector2 p = new Vector2(point.x, point.y + warp);
            float meadow = Vector2.Distance(p, MeadowCenter) + (Noise(point.x, point.y, seed, 0.05f, 13) - 0.5f) * 5f;
            float marsh = Vector2.Distance(p, MarshCenter) + (Noise(point.x, point.y, seed, 0.05f, 31) - 0.5f) * 5f;
            float grove = Vector2.Distance(p, GroveCenter) + (Noise(point.x, point.y, seed, 0.05f, 59) - 0.5f) * 5f;

            if (meadow <= marsh && meadow <= grove) return BiomeType.BloomingMeadow;
            if (marsh <= grove) return BiomeType.WhisperingMarsh;
            return BiomeType.ResonanceGrove;
        }

        private static float Noise(int x, int y, int seed, float scale, int offset) {
            float sx = (x + seed * 0.013f + offset * 3.1f) * scale;
            float sy = (y - seed * 0.009f + offset * 1.7f) * scale;
            return Mathf.PerlinNoise(sx, sy);
        }

        private static float GetMoisture(BiomeType biome, float noise) {
            if (biome == BiomeType.BloomingMeadow) return 0.20f + noise * 0.52f;
            if (biome == BiomeType.WhisperingMarsh) return 0.56f + noise * 0.40f;
            return 0.30f + noise * 0.55f;
        }

        private static float GetFertility(BiomeType biome, float noise) {
            if (biome == BiomeType.BloomingMeadow) return 0.35f + noise * 0.55f;
            if (biome == BiomeType.WhisperingMarsh) return 0.32f + noise * 0.60f;
            return 0.45f + noise * 0.50f;
        }

        private static float GetLight(BiomeType biome, float noise) {
            if (biome == BiomeType.BloomingMeadow) return 0.52f + noise * 0.43f;
            if (biome == BiomeType.WhisperingMarsh) return 0.24f + noise * 0.58f;
            return 0.18f + noise * 0.56f;
        }

        private static TerrainType GetFloor(BiomeType biome) {
            if (biome == BiomeType.BloomingMeadow) return TerrainType.MeadowFloor;
            if (biome == BiomeType.WhisperingMarsh) return TerrainType.MarshFloor;
            return TerrainType.GroveFloor;
        }
    }
}