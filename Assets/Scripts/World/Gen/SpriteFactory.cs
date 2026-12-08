using UnityEngine;

namespace World.Gen {
    public static class SpriteFactory {
        private static Sprite square;
        private static Sprite circle;
        private static Sprite diamond;
        private static Sprite triangle;
        private static Sprite hexagon;

        private static Sprite Square {
            get {
                if (!square) {
                    square = CreateShape(Shape.Square);
                }

                return square;
            }
        }

        public static Sprite Circle {
            get {
                if (circle == null) circle = CreateShape(Shape.Circle);
                return circle;
            }
        }

        public static Sprite Diamond {
            get {
                if (diamond == null) diamond = CreateShape(Shape.Diamond);
                return diamond;
            }
        }

        public static Sprite Triangle {
            get {
                if (triangle == null) triangle = CreateShape(Shape.Triangle);
                return triangle;
            }
        }

        public static Sprite Hexagon {
            get {
                if (hexagon == null) hexagon = CreateShape(Shape.Hexagon);
                return hexagon;
            }
        }

        public static Sprite ForCategory(MusicCategory category) {
            switch (category) {
                case MusicCategory.Rhythm: return Circle;
                case MusicCategory.Bass: return Square;
                case MusicCategory.Strings: return Diamond;
                case MusicCategory.Melody: return Triangle;
                default: return Hexagon;
            }
        }

        private static Sprite softShadow;

        public static Sprite SoftShadow {
            get {
                if (softShadow == null) softShadow = CreateSoftShadow();
                return softShadow;
            }
        }

        // adds a soft oval shadow under the visible part of the sprite
        public static SpriteRenderer AddShadow(SpriteRenderer owner, float widthFactor) {
            if (owner == null || owner.sprite == null) return null;

            // sprite vertices follow the visible shape better than the full image size
            float minX = float.MaxValue;
            float maxX = float.MinValue;
            float minY = float.MaxValue;
            foreach (Vector2 point in owner.sprite.vertices) {
                minX = Mathf.Min(minX, point.x);
                maxX = Mathf.Max(maxX, point.x);
                minY = Mathf.Min(minY, point.y);
            }

            float width = (maxX - minX) * widthFactor;

            GameObject shadowObject = new GameObject("Shadow");
            shadowObject.transform.SetParent(owner.transform, false);
            shadowObject.transform.localPosition = new Vector3((minX + maxX) * 0.5f, minY + width * 0.06f, 0f);
            shadowObject.transform.localScale = new Vector3(width, width * 0.38f, 1f);

            SpriteRenderer shadow = shadowObject.AddComponent<SpriteRenderer>();
            shadow.sprite = SoftShadow;
            shadow.sortingLayerID = owner.sortingLayerID;
            shadow.sortingOrder = owner.sortingOrder - 1;
            return shadow;
        }

        private static Sprite CreateSoftShadow() {
            const int size = 64;
            Texture2D texture = new Texture2D(size, size, TextureFormat.RGBA32, false);
            texture.filterMode = FilterMode.Bilinear;
            texture.wrapMode = TextureWrapMode.Clamp;

            Color[] pixels = new Color[size * size];
            for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++) {
                float nx = (x + 0.5f) / size * 2f - 1f;
                float ny = (y + 0.5f) / size * 2f - 1f;
                float t = Mathf.Clamp01((Mathf.Sqrt(nx * nx + ny * ny) - 0.35f) / 0.65f);
                float alpha = (1f - t * t * (3f - 2f * t)) * 0.45f;
                pixels[y * size + x] = new Color(0.08f, 0.05f, 0.04f, alpha);
            }

            texture.SetPixels(pixels);
            texture.Apply();
            return Sprite.Create(texture, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), size);
        }

        private enum Shape {
            Square,
            Circle,
            Diamond,
            Triangle,
            Hexagon
        }

        private static Sprite CreateShape(Shape shape) {
            const int size = 32;
            Texture2D texture = new Texture2D(size, size, TextureFormat.RGBA32, false);
            texture.filterMode = FilterMode.Point;
            texture.wrapMode = TextureWrapMode.Clamp;

            Color clear = new Color(1f, 1f, 1f, 0f);
            Color white = Color.white;
            Color[] pixels = new Color[size * size];

            for (int y = 0; y < size; y++) {
                for (int x = 0; x < size; x++) {
                    float nx = (x + 0.5f) / size * 2f - 1f;
                    float ny = (y + 0.5f) / size * 2f - 1f;
                    bool inside = false;

                    if (shape == Shape.Square) inside = Mathf.Abs(nx) < 0.98f && Mathf.Abs(ny) < 0.98f;
                    if (shape == Shape.Circle) inside = nx * nx + ny * ny < 0.72f;
                    if (shape == Shape.Diamond) inside = Mathf.Abs(nx) + Mathf.Abs(ny) < 1.08f;
                    if (shape == Shape.Triangle)
                        inside = ny > -0.75f && ny < 0.82f && Mathf.Abs(nx) < (0.82f - ny) * 0.62f;
                    if (shape == Shape.Hexagon)
                        inside = Mathf.Abs(nx) < 0.78f && Mathf.Abs(ny) < 0.78f &&
                                 Mathf.Abs(nx) + Mathf.Abs(ny) < 1.28f;

                    pixels[y * size + x] = inside ? white : clear;
                }
            }

            texture.SetPixels(pixels);
            texture.Apply();
            return Sprite.Create(texture, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), size);
        }
    }
}