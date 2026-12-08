using System.Collections.Generic;
using UnityEngine;
using Random = System.Random;

namespace World.Gen {
    public static class PoissonDiskSampler {
        private const int Attempts = 20;

        public static List<Vector2> Sample(float width, float height, float minDistance, Random random) {
            float cellSize = minDistance / Mathf.Sqrt(2f);
            int columns = Mathf.CeilToInt(width / cellSize);
            int rows = Mathf.CeilToInt(height / cellSize);

            // background grid, it stores point index + 1, 0 - empty
            int[,] grid = new int[columns, rows];
            List<Vector2> points = new List<Vector2>();
            List<Vector2> active = new List<Vector2>();

            Add(new Vector2(Next(random) * width, Next(random) * height), points, active, grid, cellSize);

            while (active.Count > 0) {
                int index = random.Next(active.Count);
                Vector2 origin = active[index];
                bool found = false;

                for (int i = 0; i < Attempts; i++) {
                    float angle = Next(random) * Mathf.PI * 2f;
                    float radius = minDistance * (1f + Next(random));
                    Vector2 candidate = origin + new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * radius;

                    if (candidate.x < 0f || candidate.y < 0f || candidate.x >= width || candidate.y >= height) continue;
                    if (HasNeighbour(candidate, points, grid, cellSize, minDistance)) continue;

                    Add(candidate, points, active, grid, cellSize);
                    found = true;
                    break;
                }

                if (!found) {
                    active[index] = active[active.Count - 1];
                    active.RemoveAt(active.Count - 1);
                }
            }

            return points;
        }

        private static float Next(Random random) {
            return (float)random.NextDouble();
        }

        private static void Add(Vector2 point, List<Vector2> points, List<Vector2> active, int[,] grid,
            float cellSize) {
            points.Add(point);
            active.Add(point);
            int x = Mathf.Min((int)(point.x / cellSize), grid.GetLength(0) - 1);
            int y = Mathf.Min((int)(point.y / cellSize), grid.GetLength(1) - 1);
            grid[x, y] = points.Count;
        }

        private static bool HasNeighbour(Vector2 point, List<Vector2> points, int[,] grid, float cellSize,
            float minDistance) {
            int cx = (int)(point.x / cellSize);
            int cy = (int)(point.y / cellSize);
            for (int x = Mathf.Max(0, cx - 2); x <= Mathf.Min(grid.GetLength(0) - 1, cx + 2); x++)
            for (int y = Mathf.Max(0, cy - 2); y <= Mathf.Min(grid.GetLength(1) - 1, cy + 2); y++) {
                int stored = grid[x, y];
                if (stored != 0 && (points[stored - 1] - point).sqrMagnitude < minDistance * minDistance) return true;
            }

            return false;
        }
    }
}