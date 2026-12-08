using UnityEngine;

namespace World.Gen {
    public static class ProceduralNoise {
        // turns 2 integers and a seed into a pseudo random number from 0 to 1
        public static float Hash(int x, int y, int seed) {
            unchecked {
                uint h = (uint)seed;
                h ^= (uint)x * 374761393u;
                h = (h << 13) | (h >> 19);
                h ^= (uint)y * 668265263u;
                h *= 1274126177u;
                h ^= h >> 16;
                h *= 2246822519u;
                h ^= h >> 13;
                return (h & 0xFFFFFF) / 16777215f;
            }
        }

        // smooth noise from 0 to 1
        public static float Value(float x, float y, int seed) {
            int ix = Mathf.FloorToInt(x);
            int iy = Mathf.FloorToInt(y);
            float fx = x - ix;
            float fy = y - iy;
            fx = fx * fx * (3f - 2f * fx);
            fy = fy * fy * (3f - 2f * fy);

            float bottom = Mathf.Lerp(Hash(ix, iy, seed), Hash(ix + 1, iy, seed), fx);
            float top = Mathf.Lerp(Hash(ix, iy + 1, seed), Hash(ix + 1, iy + 1, seed), fx);
            return Mathf.Lerp(bottom, top, fy);
        }

        // fractal noise
        public static float Fbm(float x, float y, int seed, int octaves) {
            float sum = 0f;
            float amplitude = 0.5f;
            float total = 0f;
            for (int i = 0; i < octaves; i++) {
                sum += Value(x, y, seed + i * 1013) * amplitude;
                total += amplitude;
                x = x * 2.03f + 17.1f;
                y = y * 2.03f + 31.7f;
                amplitude *= 0.5f;
            }

            return sum / total;
        }
    }
}