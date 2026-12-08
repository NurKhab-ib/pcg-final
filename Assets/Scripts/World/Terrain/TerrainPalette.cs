using System;
using UnityEngine;

namespace World.Terrain {
    public enum SurfaceType {
        Meadow,
        Marsh,
        Grove,
        Soil,
        Stone,
        Water
    }

// 2 colors for each surface
    [Serializable]
    public class TerrainPalette {
        [Header("Meadow")] public Color meadow = new Color32(98, 156, 76, 255);
        public Color meadowAccent = new Color32(119, 163, 76, 255);

        [Header("Marsh")] public Color marsh = new Color32(70, 86, 54, 255);
        public Color marshAccent = new Color32(63, 83, 60, 255);

        [Header("Grove")] public Color grove = new Color32(154, 91, 76, 255);
        public Color groveAccent = new Color32(159, 101, 75, 255);

        [Header("Garden soil")] public Color soil = new Color32(116, 71, 54, 255);
        public Color soilAccent = new Color32(101, 62, 51, 255);

        [Header("Stone")] public Color stone = new Color32(82, 101, 98, 255);
        public Color stoneAccent = new Color32(101, 110, 100, 255);

        [Header("Water")] public Color water = new Color32(62, 108, 116, 255);
        public Color waterAccent = new Color32(50, 90, 106, 255);

        public Color Main(SurfaceType surface) {
            switch (surface) {
                case SurfaceType.Meadow: return meadow;
                case SurfaceType.Marsh: return marsh;
                case SurfaceType.Grove: return grove;
                case SurfaceType.Soil: return soil;
                case SurfaceType.Stone: return stone;
                default: return water;
            }
        }

        public Color Accent(SurfaceType surface) {
            switch (surface) {
                case SurfaceType.Meadow: return meadowAccent;
                case SurfaceType.Marsh: return marshAccent;
                case SurfaceType.Grove: return groveAccent;
                case SurfaceType.Soil: return soilAccent;
                case SurfaceType.Stone: return stoneAccent;
                default: return waterAccent;
            }
        }
    }
}