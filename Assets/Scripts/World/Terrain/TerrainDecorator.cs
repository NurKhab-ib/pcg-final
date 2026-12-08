using System.Collections.Generic;
using UnityEngine;
using World.Gen;
using Random = System.Random;

namespace World.Terrain {
    public class TerrainDecorator {
        private readonly TerrainCanvas canvas;
        private readonly TerrainBlendMap map;
        private readonly TerrainPainter painter;
        private readonly Random random;
        private readonly int seed;
        private readonly float strength;
        private Color ground;

        public TerrainDecorator(TerrainCanvas canvas, TerrainBlendMap map, TerrainPainter painter, int seed,
            float strength) {
            this.canvas = canvas;
            this.map = map;
            this.painter = painter;
            this.seed = seed;
            this.strength = strength;
            random = new Random(seed + 5051);
        }

        public void Decorate(WorldGrid world, float spacing, float density) {
            List<Vector2> points = PoissonDiskSampler.Sample(world.Width, world.Height, spacing, random);
            float[] weights = new float[TerrainBlendMap.SurfaceCount];

            for (int i = 0; i < points.Count; i++) {
                Vector2 p = points[i] - new Vector2(0.5f, 0.5f);

                // low frequency noise makes groups of details and calm empty places
                float cluster = ProceduralNoise.Fbm(p.x * 0.33f, p.y * 0.33f, seed + 601, 2);
                if (Next() > density * TerrainBlendMap.Smooth(0.25f, 0.7f, cluster) * 1.6f) continue;

                map.Sample(p.x, p.y, weights);
                SurfaceType surface = Pick(weights);
                ground = painter.BaseColor(p.x, p.y, weights);

                // one scale for the whole motif
                canvas.Pivot = p;
                canvas.Scale = Range(1.1f, 1.55f);

                switch (surface) {
                    case SurfaceType.Meadow: Meadow(p); break;
                    case SurfaceType.Marsh: Marsh(p); break;
                    case SurfaceType.Grove: Grove(p); break;
                    case SurfaceType.Soil: Soil(p); break;
                    case SurfaceType.Stone: Stone(p); break;
                    default:
                        // water details only far from the shore
                        if (weights[(int)SurfaceType.Water] > 0.95f) Water(p);
                        break;
                }
            }
        }

        private SurfaceType Pick(float[] weights) {
            float roll = Next();
            for (int i = 0; i < weights.Length; i++) {
                roll -= weights[i];
                if (roll <= 0f) return (SurfaceType)i;
            }

            return SurfaceType.Meadow;
        }

        private void Meadow(Vector2 p) {
            float roll = Next();
            if (roll < 0.68f) Tuft(p, 3 + random.Next(3), Range(0.14f, 0.27f), 0.7f);
            else if (roll < 0.80f) Flower(p);
            else if (roll < 0.92f) Clover(p);
            else Speckles(p, 4, Light(1.22f));
        }

        private void Marsh(Vector2 p) {
            float roll = Next();
            if (roll < 0.45f) Reeds(p);
            else if (roll < 0.70f) Speckles(p, 7, Light(1.28f));
            else if (roll < 0.85f) Ripple(p, Light(1.3f), 0.45f);
            else Tuft(p, 3, Range(0.12f, 0.2f), 0.9f);
        }

        private void Grove(Vector2 p) {
            float roll = Next();
            if (roll < 0.42f) Leaf(p);
            else if (roll < 0.58f) Twig(p);
            else if (roll < 0.66f) Mushroom(p);
            else if (roll < 0.86f) Tuft(p, 3, Range(0.1f, 0.17f), 1f);
            else Speckles(p, 5, Dark(0.76f));
        }

        private void Soil(Vector2 p) {
            if (Next() < 0.55f) {
                // short furrow with a light edge under it
                float length = Range(0.2f, 0.42f);
                Vector2 start = p - new Vector2(length * 0.5f, 0f);
                Vector2 end = p + new Vector2(length * 0.5f, Range(-0.03f, 0.03f));
                Vector2 middle = p + new Vector2(0f, Range(-0.05f, 0.05f));
                Line(start, middle, end, 0.035f, 0.015f, Dark(0.74f), 0.65f);
                Vector2 down = new Vector2(0f, -0.035f);
                Line(start + down, middle + down, end + down, 0.018f, 0.008f, Light(1.18f), 0.5f);
            }
            else Speckles(p, 5, Next() < 0.5f ? Dark(0.74f) : Light(1.22f));
        }

        private void Stone(Vector2 p) {
            float roll = Next();
            if (roll < 0.5f) Pebble(p);
            else if (roll < 0.8f) {
                // thin crack made of two connected curves
                Vector2 middle = p + Direction() * Range(0.08f, 0.16f);
                Vector2 end = middle + Direction() * Range(0.06f, 0.14f);
                Line(p, (p + middle) * 0.5f + Direction() * 0.04f, middle, 0.025f, 0.018f, Dark(0.68f), 0.65f);
                Line(middle, (middle + end) * 0.5f + Direction() * 0.03f, end, 0.018f, 0.006f, Dark(0.68f), 0.65f);
            }
            else Speckles(p, 5, Light(1.2f));
        }

        private void Water(Vector2 p) {
            if (Next() < 0.85f) Ripple(p, Light(1.35f), 0.55f);
            else {
                float radius = Range(0.07f, 0.11f);
                Color pad = Color.Lerp(ground, new Color32(106, 140, 72, 255), 0.7f);
                Disc(p, radius, radius * 0.7f, Range(0f, 3.14f), pad, 0.85f);
                Line(p, p + new Vector2(radius * 0.4f, 0.01f), p + new Vector2(radius * 0.85f, 0.02f), 0.018f, 0.012f,
                    ground, 0.9f);
            }
        }

        private void Tuft(Vector2 p, int blades, float length, float darkChance) {
            Color color = Next() < darkChance ? Dark(Range(0.72f, 0.82f)) : Light(Range(1.18f, 1.3f));
            for (int i = 0; i < blades; i++) {
                float side = (i - (blades - 1) * 0.5f) / blades;
                Vector2 root = p + new Vector2(side * 0.12f, Range(-0.015f, 0.015f));
                Vector2 tip = root + new Vector2(side * 0.16f + Range(-0.04f, 0.04f), length * Range(0.65f, 1f));
                Vector2 control = root + new Vector2(Range(-0.02f, 0.02f), length * 0.65f);
                Line(root, control, tip, 0.035f, 0.006f, color, 0.78f);
            }
        }

        private void Flower(Vector2 p) {
            Color[] petals = {
                new Color32(238, 230, 196, 255),
                new Color32(232, 196, 104, 255),
                new Color32(206, 168, 208, 255)
            };
            Color petal = Color.Lerp(ground, petals[random.Next(petals.Length)], 0.7f);
            int count = 4 + random.Next(2);
            float angle = Range(0f, 6.28f);
            float size = Range(0.03f, 0.045f);
            for (int i = 0; i < count; i++) {
                float a = angle + i * Mathf.PI * 2f / count;
                Vector2 offset = new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * size;
                Disc(p + offset, size * 0.85f, size * 0.6f, a, petal, 0.88f);
            }

            Disc(p, size * 0.55f, size * 0.55f, 0f, new Color32(190, 132, 62, 255), 0.85f);
        }

        private void Clover(Vector2 p) {
            Color color = Light(Range(1.12f, 1.22f));
            float angle = Range(0f, 6.28f);
            for (int i = 0; i < 3; i++) {
                float a = angle + i * Mathf.PI * 2f / 3f;
                Disc(p + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * 0.045f, 0.045f, 0.032f, a, color, 0.7f);
            }
        }

        private void Reeds(Vector2 p) {
            Color color = Next() < 0.5f ? Light(1.32f) : Dark(0.7f);
            int count = 2 + random.Next(3);
            for (int i = 0; i < count; i++) {
                Vector2 root = p + new Vector2((i - count * 0.5f) * 0.055f, Range(-0.02f, 0.02f));
                Vector2 tip = root + new Vector2(Range(-0.07f, 0.07f), Range(0.18f, 0.36f));
                Line(root, root + new Vector2(0f, 0.14f), tip, 0.028f, 0.01f, color, 0.72f);
                if (Next() < 0.25f)
                    Disc(tip, 0.018f, 0.045f, 0f, Color.Lerp(ground, new Color32(150, 112, 70, 255), 0.75f), 0.85f);
            }
        }

        private void Leaf(Vector2 p) {
            Color[] colors = {
                new Color32(190, 130, 66, 255),
                new Color32(178, 84, 66, 255),
                new Color32(112, 66, 66, 255),
                new Color32(196, 156, 92, 255)
            };
            Color color = Color.Lerp(ground, colors[random.Next(colors.Length)], 0.72f);
            float angle = Range(0f, 6.28f);
            float length = Range(0.07f, 0.12f);
            Vector2 axis = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle));
            Disc(p, length, length * 0.5f, angle, color, 0.85f);
            Line(p - axis * length * 1.25f, p, p + axis * length * 0.8f, 0.016f, 0.008f, Dark(0.7f), 0.7f);
        }

        private void Twig(Vector2 p) {
            Vector2 axis = Direction();
            float length = Range(0.16f, 0.3f);
            Vector2 normal = new Vector2(-axis.y, axis.x);
            Vector2 end = p + axis * length;
            Vector2 middle = p + axis * length * 0.5f + normal * Range(-0.05f, 0.05f);
            Line(p, middle, end, 0.028f, 0.012f, Dark(0.66f), 0.7f);
            Line(middle, middle + axis * 0.04f + normal * 0.02f, middle + axis * 0.07f + normal * 0.07f, 0.016f, 0.008f,
                Dark(0.66f), 0.7f);
        }

        private void Mushroom(Vector2 p) {
            Color cap = Color.Lerp(ground, new Color32(224, 196, 160, 255), 0.7f);
            int count = 1 + random.Next(3);
            for (int i = 0; i < count; i++) {
                Vector2 foot = p + new Vector2(i * 0.075f, Range(-0.04f, 0.04f));
                Vector2 head = foot + new Vector2(Range(-0.015f, 0.015f), Range(0.045f, 0.075f));
                Line(foot, (foot + head) * 0.5f, head, 0.022f, 0.02f, cap, 0.7f);
                Disc(head, Range(0.032f, 0.048f), 0.025f, 0f, cap, 0.88f);
            }
        }

        private void Pebble(Vector2 p) {
            float rx = Range(0.05f, 0.12f);
            float ry = rx * Range(0.55f, 0.8f);
            float angle = Range(-0.6f, 0.6f);
            Disc(p + new Vector2(0.012f, -0.018f), rx, ry, angle, Dark(0.7f), 0.65f);
            Disc(p, rx, ry, angle, Light(Range(1.06f, 1.18f)), 0.85f);
            Line(p + new Vector2(-rx * 0.6f, ry * 0.2f), p + new Vector2(-rx * 0.1f, ry * 0.75f),
                p + new Vector2(rx * 0.5f, ry * 0.35f), 0.014f, 0.006f, Light(1.35f), 0.55f);
        }

        private void Ripple(Vector2 p, Color color, float alpha) {
            float half = Range(0.08f, 0.18f);
            Line(p - new Vector2(half, 0f), p + new Vector2(0f, Range(0.03f, 0.07f)), p + new Vector2(half, 0f), 0.022f,
                0.01f, color, alpha);
        }

        private void Speckles(Vector2 p, int count, Color color) {
            for (int i = 0; i < count; i++) {
                Vector2 offset = Direction() * Range(0f, 0.17f);
                float radius = Range(0.01f, 0.024f);
                Disc(p + offset, radius, radius, 0f, color, 0.65f);
            }
        }

        private void Line(Vector2 start, Vector2 control, Vector2 end, float startWidth, float endWidth, Color color,
            float alpha) {
            canvas.Stroke(start, control, end, startWidth, endWidth, color, alpha * strength);
        }

        private void Disc(Vector2 center, float rx, float ry, float angle, Color color, float alpha) {
            canvas.Ellipse(center, rx, ry, angle, color, alpha * strength);
        }

        // detail colors come from the ground color, so details do not stand out
        private Color Dark(float factor) {
            return new Color(ground.r * factor, ground.g * factor, ground.b * (factor + 0.03f), 1f);
        }

        private Color Light(float factor) {
            return new Color(Mathf.Clamp01(ground.r * (factor + 0.03f)), Mathf.Clamp01(ground.g * factor),
                Mathf.Clamp01(ground.b * (factor - 0.05f)), 1f);
        }

        private Vector2 Direction() {
            float angle = Range(0f, Mathf.PI * 2f);
            return new Vector2(Mathf.Cos(angle), Mathf.Sin(angle));
        }

        private float Next() {
            return (float)random.NextDouble();
        }

        private float Range(float min, float max) {
            return Mathf.Lerp(min, max, Next());
        }
    }
}