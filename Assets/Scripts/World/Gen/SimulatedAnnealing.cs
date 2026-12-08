using System.Collections.Generic;
using UnityEngine;
using Random = System.Random;

namespace World.Gen {
    public class RarePlantRequest {
        public PlantDefinition definition;
        public List<Vector2Int> candidates;
    }

    public class AnnealingResult {
        public Vector2Int[] positions;
        public float startScore;
        public float bestScore;
        public int iterations;
    }

    public static class SimulatedAnnealing {
        public static AnnealingResult Optimize(List<RarePlantRequest> requests, Vector2Int start, Vector2Int garden,
            int seed, int iterations) {
            AnnealingResult result = new AnnealingResult();
            result.iterations = iterations;

            if (requests == null || requests.Count == 0) {
                result.positions = new Vector2Int[0];
                return result;
            }

            Random random = new Random(seed);
            Vector2Int[] current = new Vector2Int[requests.Count];

            for (int i = 0; i < requests.Count; i++) {
                List<Vector2Int> candidates = requests[i].candidates;
                current[i] = candidates[random.Next(candidates.Count)];
            }

            float currentScore = Score(current, start, garden);
            float bestScore = currentScore;
            Vector2Int[] best = (Vector2Int[])current.Clone();
            result.startScore = currentScore;

            float temperature = 5f;
            for (int step = 0; step < iterations; step++) {
                int index = random.Next(current.Length);
                List<Vector2Int> options = requests[index].candidates;
                Vector2Int oldPosition = current[index];
                Vector2Int newPosition = options[random.Next(options.Count)];

                current[index] = newPosition;
                float nextScore = Score(current, start, garden);
                float change = nextScore - currentScore;

                bool accept = change >= 0f;
                if (!accept) {
                    float chance = Mathf.Exp(change / Mathf.Max(0.05f, temperature));
                    accept = random.NextDouble() < chance;
                }

                if (accept) {
                    currentScore = nextScore;
                    if (currentScore > bestScore) {
                        bestScore = currentScore;
                        best = (Vector2Int[])current.Clone();
                    }
                }
                else {
                    current[index] = oldPosition;
                }

                temperature *= 0.9975f;
            }

            result.positions = best;
            result.bestScore = bestScore;
            return result;
        }

        private static float Score(Vector2Int[] positions, Vector2Int start, Vector2Int garden) {
            float score = 0f;

            for (int i = 0; i < positions.Length; i++) {
                float fromStart = Vector2Int.Distance(positions[i], start);
                float fromGarden = Vector2Int.Distance(positions[i], garden);

                if (fromStart < 9f) score -= (9f - fromStart) * 5f;
                if (fromStart > 55f) score -= (fromStart - 55f) * 2f;
                if (fromGarden < 9f) score -= (9f - fromGarden) * 4f;
                score += Mathf.Min(fromStart, 30f) * 0.12f;

                for (int j = i + 1; j < positions.Length; j++) {
                    float distance = Vector2Int.Distance(positions[i], positions[j]);
                    if (distance < 10f) score -= Mathf.Pow(10f - distance, 2f) * 2.5f;
                    else score += Mathf.Min(distance, 24f) * 0.18f;
                }
            }

            return score;
        }
    }
}