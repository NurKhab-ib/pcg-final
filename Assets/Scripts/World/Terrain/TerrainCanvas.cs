using UnityEngine;

namespace World.Terrain {
    public class TerrainCanvas {
        public readonly int Width;
        public readonly int Height;
        public readonly int PixelsPerCell;
        public readonly Color32[] Pixels;

        private const int CurveSteps = 8;

        // current motive is scaled around this point
        public Vector2 Pivot;
        public float Scale = 1f;

        private readonly Vector2[] curve = new Vector2[CurveSteps + 1];

        public TerrainCanvas(int cellsX, int cellsY, int pixelsPerCell) {
            PixelsPerCell = pixelsPerCell;
            Width = cellsX * pixelsPerCell;
            Height = cellsY * pixelsPerCell;
            Pixels = new Color32[Width * Height];
        }

        // curved line, it is thick at the start and thin at the end
        public void Stroke(Vector2 start, Vector2 control, Vector2 end, float startWidth, float endWidth, Color color,
            float alpha) {
            for (int i = 0; i <= CurveSteps; i++) {
                float t = i / (float)CurveSteps;
                Vector2 point = Vector2.Lerp(Vector2.Lerp(start, control, t), Vector2.Lerp(control, end, t), t);
                curve[i] = ToPixels(Pivot + (point - Pivot) * Scale);
            }

            float radiusA = startWidth * Scale * PixelsPerCell * 0.5f;
            float radiusB = endWidth * Scale * PixelsPerCell * 0.5f;
            float reach = Mathf.Max(radiusA, radiusB) + 1f;

            Vector2 min = curve[0];
            Vector2 max = curve[0];
            for (int i = 1; i <= CurveSteps; i++) {
                min = Vector2.Min(min, curve[i]);
                max = Vector2.Max(max, curve[i]);
            }

            for (int y = Mathf.Max(0, (int)(min.y - reach)); y <= Mathf.Min(Height - 1, (int)(max.y + reach)); y++)
            for (int x = Mathf.Max(0, (int)(min.x - reach)); x <= Mathf.Min(Width - 1, (int)(max.x + reach)); x++) {
                // take the best coverage of all segments, so joints do not become darker
                Vector2 p = new Vector2(x + 0.5f, y + 0.5f);
                float coverage = 0f;
                for (int i = 0; i < CurveSteps; i++) {
                    Vector2 segment = curve[i + 1] - curve[i];
                    float h = Mathf.Clamp01(Vector2.Dot(p - curve[i], segment) /
                                            Mathf.Max(0.0001f, segment.sqrMagnitude));
                    float distance = (p - curve[i] - segment * h).magnitude;
                    float radius = Mathf.Lerp(radiusA, radiusB, (i + h) / CurveSteps);
                    coverage = Mathf.Max(coverage, Mathf.Clamp01(radius - distance + 0.5f));
                }

                Blend(x, y, color, coverage * alpha);
            }
        }

        // rotated filled ellipse
        public void Ellipse(Vector2 center, float radiusX, float radiusY, float angle, Color color, float alpha) {
            Vector2 c = ToPixels(Pivot + (center - Pivot) * Scale);
            float rx = radiusX * Scale * PixelsPerCell;
            float ry = radiusY * Scale * PixelsPerCell;
            float reach = Mathf.Max(rx, ry) + 1f;
            float cos = Mathf.Cos(angle);
            float sin = Mathf.Sin(angle);

            for (int y = Mathf.Max(0, (int)(c.y - reach)); y <= Mathf.Min(Height - 1, (int)(c.y + reach)); y++)
            for (int x = Mathf.Max(0, (int)(c.x - reach)); x <= Mathf.Min(Width - 1, (int)(c.x + reach)); x++) {
                float dx = x + 0.5f - c.x;
                float dy = y + 0.5f - c.y;
                float u = (dx * cos + dy * sin) / rx;
                float v = (-dx * sin + dy * cos) / ry;
                float coverage = Mathf.Clamp01((1f - Mathf.Sqrt(u * u + v * v)) * Mathf.Min(rx, ry) + 0.5f);
                Blend(x, y, color, coverage * alpha);
            }
        }

        private Vector2 ToPixels(Vector2 cellPoint) {
            return new Vector2((cellPoint.x + 0.5f) * PixelsPerCell, (cellPoint.y + 0.5f) * PixelsPerCell);
        }

        private void Blend(int x, int y, Color color, float alpha) {
            if (alpha <= 0.004f) return;
            int index = y * Width + x;
            Color32 old = Pixels[index];
            if (old.a == 0) return; // wall area stays empty
            Color32 result = Color32.Lerp(old, color, alpha);
            result.a = old.a;
            Pixels[index] = result;
        }
    }
}