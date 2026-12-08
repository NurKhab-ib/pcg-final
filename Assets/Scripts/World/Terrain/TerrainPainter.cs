using UnityEngine;
using World.Gen;

namespace World.Terrain {
    public enum GroundViewMode {
        Final,
        WithoutDetails,
        SurfaceWeights
    }

    public class TerrainPainter {
        private static readonly Color CaveColor = new Color32(20, 21, 22, 255);
        private static readonly Color FoamColor = new Color32(176, 204, 192, 255);

        private static readonly Color[] DebugColors = {
            Color.green, Color.blue, Color.red, Color.yellow, Color.gray, Color.cyan
        };

        private readonly WorldGrid world;
        private readonly TerrainBlendMap map;
        private readonly TerrainPalette palette;
        private readonly int seed;
        private readonly Color[] main = new Color[TerrainBlendMap.SurfaceCount];
        private readonly Color[] accent = new Color[TerrainBlendMap.SurfaceCount];

        public TerrainPainter(WorldGrid world, TerrainBlendMap map, TerrainPalette palette, int seed) {
            this.world = world;
            this.map = map;
            this.palette = palette;
            this.seed = seed;

            for (int i = 0; i < TerrainBlendMap.SurfaceCount; i++) {
                main[i] = this.palette.Main((SurfaceType)i);
                accent[i] = this.palette.Accent((SurfaceType)i);
            }
        }

        // the color of the ground without small details
        public Color BaseColor(float x, float y, float[] weights) {
            // large stains choose between the main and the accent color
            float stain =
                TerrainBlendMap.Smooth(0.38f, 0.66f, ProceduralNoise.Fbm(x * 0.42f, y * 0.42f, seed + 201, 3));

            Color color = new Color(0f, 0f, 0f, 0f);
            for (int i = 0; i < TerrainBlendMap.SurfaceCount; i++) {
                if (weights[i] <= 0.001f) continue;
                color += Color.Lerp(main[i], accent[i], stain) * weights[i];
            }

            // soft light and dark washes
            float wash = ProceduralNoise.Fbm(x * 1.15f, y * 1.15f, seed + 211, 3) - 0.5f;

            // watercolor leaves a thin darker line where a wet stain ends
            float edgeNoise = ProceduralNoise.Fbm(x * 0.8f, y * 0.8f, seed + 223, 3);
            float rim = 1f - TerrainBlendMap.Smooth(0f, 0.035f, Mathf.Abs(edgeNoise - 0.58f));
            float inside = TerrainBlendMap.Smooth(0.56f, 0.6f, edgeNoise);

            float brightness = 1f + wash * 0.17f - rim * 0.045f - inside * 0.025f;
            color.r *= brightness;
            color.g *= brightness;
            color.b *= brightness;
            color.a = 1f;
            return color;
        }

        public Color32 Pixel(float x, float y, float[] weights, GroundViewMode mode) {
            // wall cells stay transparent, the wall tilemap draws them
            CellData cell = world.GetCell(Mathf.RoundToInt(x), Mathf.RoundToInt(y));
            if (cell == null || cell.terrain == TerrainType.Wall) return new Color32(0, 0, 0, 0);

            map.Sample(x, y, weights);

            if (mode == GroundViewMode.SurfaceWeights) {
                Color debug = new Color(0f, 0f, 0f, 0f);
                for (int i = 0; i < TerrainBlendMap.SurfaceCount; i++) debug += DebugColors[i] * weights[i];
                debug.a = 1f;
                return debug;
            }

            Color color = BaseColor(x, y, weights);

            // paper grain, very weak and both lighter and darker
            float grain = (ProceduralNoise.Value(x * 17f, y * 17f, seed + 307) - 0.5f) * 0.055f
                          + (ProceduralNoise.Value(x * 6f, y * 23f, seed + 311) - 0.5f) * 0.025f;
            color *= 1f + grain;

            // shore: dark wet ground outside and a broken light line inside the water
            float water = weights[(int)SurfaceType.Water];
            if (water > 0.001f && water < 0.999f) {
                float wet = Mathf.Clamp01(1f - Mathf.Abs(water - 0.22f) / 0.22f);
                color = Color.Lerp(color, color * 0.68f, wet);
                float foam = Mathf.Clamp01(1f - Mathf.Abs(water - 0.78f) / 0.18f);
                float broken = TerrainBlendMap.Smooth(0.38f, 0.65f, ProceduralNoise.Value(x * 3f, y * 3f, seed + 331));
                color = Color.Lerp(color, FoamColor, foam * broken * 0.55f);
            }

            // soft pencil like line around the garden beds
            float soil = weights[(int)SurfaceType.Soil];
            float soilEdge = Mathf.Clamp01(1f - Mathf.Abs(soil - 0.5f) * 2.4f);
            color = Color.Lerp(color, color * 0.74f, soilEdge);

            // the ground slowly goes into darkness near the cave wall
            float border = Mathf.Min(Mathf.Min(x - 0.5f, world.Width - 1.5f - x),
                Mathf.Min(y - 0.5f, world.Height - 1.5f - y));
            border += (ProceduralNoise.Fbm(x * 0.9f, y * 0.9f, seed + 401, 3) - 0.5f) * 1.4f;
            bool entrance = x < 2.5f && Mathf.Abs(y - world.Height / 2) < 2.5f;
            if (!entrance) color = Color.Lerp(CaveColor, color, TerrainBlendMap.Smooth(-0.2f, 1.7f, border));

            color.a = 1f;
            return color;
        }
    }
}