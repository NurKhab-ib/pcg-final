using System;
using UnityEngine;
using World.Gen;

namespace World.Terrain {
    public class TerrainBlendMap {
        public const int SurfaceCount = 6;

        private const int NaturalCount = 3;
        private const int BlurRadius = 7;
        private const float BlurSigma = 2.7f;

        private readonly int width;
        private readonly int height;
        private readonly int seed;
        private readonly float[][,] natural = new float[NaturalCount][,];
        private readonly float[,] soil;
        private readonly float[,] stone;
        private readonly float[,] water;

        public TerrainBlendMap(WorldGrid world, int seed) {
            width = world.Width;
            height = world.Height;
            this.seed = seed;
            soil = new float[width, height];
            stone = new float[width, height];
            water = new float[width, height];

            int[,] source = new int[width, height];
            for (int x = 0; x < width; x++)
            for (int y = 0; y < height; y++) {
                // wall cells copy the closest inner cell, so edges have no strange colors
                int cx = Mathf.Clamp(x, 1, width - 2);
                int cy = Mathf.Clamp(y, 1, height - 2);
                CellData cell = world.GetCell(x, y);
                if (cell.terrain == TerrainType.Wall) cell = world.GetCell(cx, cy);

                source[x, y] = NaturalIndex(cell);
                if (cell.isWater) water[x, y] = 1f;
                else if (cell.terrain == TerrainType.GardenSoil) soil[x, y] = 1f;
                else if (cell.terrain == TerrainType.StoneFloor && cell.biome == BiomeType.AncientGarden)
                    stone[x, y] = 1f;
            }

            BlurNaturalSurfaces(source);
        }

        // returns 0, 1 or 2 for meadow, marsh, grove and -1 for man made surfaces
        private static int NaturalIndex(CellData cell) {
            if (cell.terrain == TerrainType.MeadowFloor) return (int)SurfaceType.Meadow;
            if (cell.terrain == TerrainType.MarshFloor) return (int)SurfaceType.Marsh;
            if (cell.terrain == TerrainType.GroveFloor) return (int)SurfaceType.Grove;

            // transition stone and water use the ground of their biome
            if (cell.biome == BiomeType.BloomingMeadow) return (int)SurfaceType.Meadow;
            if (cell.biome == BiomeType.WhisperingMarsh) return (int)SurfaceType.Marsh;
            if (cell.biome == BiomeType.ResonanceGrove) return (int)SurfaceType.Grove;
            return -1;
        }

        // gaussian blur makes a wide soft zone between two biomes
        private void BlurNaturalSurfaces(int[,] source) {
            for (int i = 0; i < NaturalCount; i++) natural[i] = new float[width, height];

            float[] sum = new float[NaturalCount];
            for (int x = 0; x < width; x++)
            for (int y = 0; y < height; y++) {
                Array.Clear(sum, 0, NaturalCount);
                float total = 0f;

                for (int dx = -BlurRadius; dx <= BlurRadius; dx++)
                for (int dy = -BlurRadius; dy <= BlurRadius; dy++) {
                    int nx = x + dx;
                    int ny = y + dy;
                    if (nx < 0 || ny < 0 || nx >= width || ny >= height || source[nx, ny] < 0) continue;

                    float weight = Mathf.Exp(-(dx * dx + dy * dy) / (2f * BlurSigma * BlurSigma));
                    sum[source[nx, ny]] += weight;
                    total += weight;
                }

                for (int i = 0; i < NaturalCount; i++)
                    natural[i][x, y] = total > 0f ? sum[i] / total : (i == 0 ? 1f : 0f);
            }
        }

        // writes SurfaceCount weights, their sum is 1
        public void Sample(float x, float y, float[] weights) {
            // domain warping: we move the sample point with noise, so borders are not straight
            float bigX = x + (ProceduralNoise.Fbm(x * 0.28f, y * 0.28f, seed + 11, 2) - 0.5f) * 3.2f
                           + (ProceduralNoise.Value(x * 1.4f, y * 1.4f, seed + 13) - 0.5f) * 0.6f;
            float bigY = y + (ProceduralNoise.Fbm(x * 0.28f, y * 0.28f, seed + 23, 2) - 0.5f) * 3.2f
                           + (ProceduralNoise.Value(x * 1.4f, y * 1.4f, seed + 29) - 0.5f) * 0.6f;

            // noise raises one surface and lowers another, this makes patches inside the border zone
            float s0 = Score(0, bigX, bigY, x, y);
            float s1 = Score(1, bigX, bigY, x, y);
            float s2 = Score(2, bigX, bigY, x, y);
            float best = Mathf.Max(s0, Mathf.Max(s1, s2));

            float p0 = Mathf.Max(0f, s0 - best + 0.55f);
            float p1 = Mathf.Max(0f, s1 - best + 0.55f);
            float p2 = Mathf.Max(0f, s2 - best + 0.55f);
            float patchSum = p0 + p1 + p2;
            weights[0] = p0 / patchSum;
            weights[1] = p1 / patchSum;
            weights[2] = p2 / patchSum;

            // man made surfaces and water must stay close to their real cells
            float smallX = x + (ProceduralNoise.Value(x * 1.7f, y * 1.7f, seed + 31) - 0.5f) * 0.3f;
            float smallY = y + (ProceduralNoise.Value(x * 1.7f, y * 1.7f, seed + 37) - 0.5f) * 0.3f;
            float ragged = (ProceduralNoise.Value(x * 4.5f, y * 4.5f, seed + 41) - 0.5f) * 0.16f;

            float stoneCover = Smooth(0.38f, 0.62f, Bilinear(stone, smallX, smallY) + ragged);
            float soilCover = Smooth(0.43f, 0.57f, Bilinear(soil, smallX, smallY) + ragged);
            // water gets one more warp, so ponds do not have long straight shores
            float shoreX = smallX + (ProceduralNoise.Value(x * 0.8f, y * 0.8f, seed + 43) - 0.5f) * 0.7f;
            float shoreY = smallY + (ProceduralNoise.Value(x * 0.8f, y * 0.8f, seed + 47) - 0.5f) * 0.7f;
            float waterCover = Smooth(0.33f, 0.43f, Bilinear(water, shoreX, shoreY) + ragged);

            float rest = (1f - stoneCover) * (1f - soilCover) * (1f - waterCover);
            weights[0] *= rest;
            weights[1] *= rest;
            weights[2] *= rest;
            weights[(int)SurfaceType.Stone] = stoneCover * (1f - soilCover) * (1f - waterCover);
            weights[(int)SurfaceType.Soil] = soilCover * (1f - waterCover);
            weights[(int)SurfaceType.Water] = waterCover;
        }

        private float Score(int index, float warpedX, float warpedY, float x, float y) {
            float weight = Bilinear(natural[index], warpedX, warpedY);
            if (weight <= 0.02f) return 0f;
            float patches = ProceduralNoise.Fbm(x * 0.9f, y * 0.9f, seed + 101 + index * 7, 3) - 0.5f;
            // the min() keeps patches close to the border
            return weight + patches * 1.15f * Mathf.Min(1f, weight * 3f);
        }

        private float Bilinear(float[,] field, float x, float y) {
            x = Mathf.Clamp(x, 0f, width - 1.001f);
            y = Mathf.Clamp(y, 0f, height - 1.001f);
            int ix = (int)x;
            int iy = (int)y;
            float fx = x - ix;
            float fy = y - iy;
            float bottom = Mathf.Lerp(field[ix, iy], field[ix + 1, iy], fx);
            float top = Mathf.Lerp(field[ix, iy + 1], field[ix + 1, iy + 1], fx);
            return Mathf.Lerp(bottom, top, fy);
        }

        public static float Smooth(float from, float to, float value) {
            float t = Mathf.Clamp01((value - from) / (to - from));
            return t * t * (3f - 2f * t);
        }
    }
}