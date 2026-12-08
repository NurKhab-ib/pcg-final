using System.Collections.Generic;
using UnityEngine;
using World;

namespace Game {
    public static class PlantasonCatalog {
        public static List<PlantDefinition> Create() {
            List<PlantDefinition> plants = new List<PlantDefinition>();

            plants.Add(Make("rustlepod", "Rustlepod", "A dry seed grass that makes a soft shaker rhythm.",
                PlantRarity.Common,
                new[] { BiomeType.BloomingMeadow, BiomeType.WhisperingMarsh }, MusicCategory.Rhythm,
                InstrumentType.Shaker,
                0.10f, 0.20f, 0.20f, -1f, false, new[] { -1, -1, -1, -1, -1, -1, -1, -1 },
                new[] { 0f, 0.5f, 1f, 1.5f, 2f, 2.5f, 3f, 3.5f }, 0.18f, new Color(0.75f, 0.72f, 0.38f)));

            plants.Add(Make("tambourbloom", "Tambourbloom", "Round wooden pods make warm frame-drum hits.",
                PlantRarity.Common,
                new[] { BiomeType.BloomingMeadow }, MusicCategory.Rhythm, InstrumentType.Drum,
                0.15f, 0.25f, 0.25f, -1f, false, new[] { -1, -1, -1, -1 },
                new[] { 0f, 1.5f, 2f, 3f }, 0.28f, new Color(0.79f, 0.48f, 0.28f)));

            plants.Add(Make("cracklegrass", "Cracklegrass", "Dry seed boxes make small wooden clicks.",
                PlantRarity.Common,
                new[] { BiomeType.BloomingMeadow, BiomeType.WhisperingMarsh }, MusicCategory.Rhythm,
                InstrumentType.Shaker,
                0.10f, 0.15f, 0.15f, -1f, false, new[] { -1, -1, -1 },
                new[] { 0.75f, 2.5f, 3.5f }, 0.13f, new Color(0.77f, 0.66f, 0.34f)));

            plants.Add(Make("thrumroot", "Thrumroot", "Hollow roots make deep wooden drum sounds.",
                PlantRarity.Uncommon,
                new[] { BiomeType.ResonanceGrove }, MusicCategory.Rhythm, InstrumentType.Drum,
                0.20f, 0.30f, 0.10f, 0.75f, false, new[] { -1, -1 },
                new[] { 0f, 2f }, 0.42f, new Color(0.51f, 0.36f, 0.27f)));

            plants.Add(Make("bassvine", "Bassvine", "A thick vine gives warm plucked bass notes.", PlantRarity.Common,
                new[] { BiomeType.ResonanceGrove }, MusicCategory.Bass, InstrumentType.PluckedBass,
                0.20f, 0.45f, 0.10f, -1f, false, new[] { 43, 50, 52, 48 },
                new[] { 0f, 1f, 2f, 3f }, 0.75f, new Color(0.46f, 0.65f, 0.35f)));

            plants.Add(Make("hummbulb", "Hummbulb", "A hollow bulb makes a low and calm drone.", PlantRarity.Uncommon,
                new[] { BiomeType.WhisperingMarsh, BiomeType.ResonanceGrove }, MusicCategory.Bass, InstrumentType.Drone,
                0.45f, 0.30f, 0.05f, -1f, false, new[] { 43, 38 },
                new[] { 0f, 2f }, 1.4f, new Color(0.48f, 0.57f, 0.39f)));

            plants.Add(Make("resonanceoak", "Resonance Oak", "A rare tree with deep wooden resonance.",
                PlantRarity.Rare,
                new[] { BiomeType.ResonanceGrove }, MusicCategory.Bass, InstrumentType.Drone,
                0.20f, 0.60f, 0.05f, 0.68f, false, new[] { 31 },
                new[] { 0f }, 2.0f, new Color(0.42f, 0.48f, 0.29f)));

            plants.Add(Make("strumleaf", "Strumleaf", "Long leaves act like strings and play soft guitar patterns.",
                PlantRarity.Common,
                new[] { BiomeType.BloomingMeadow, BiomeType.ResonanceGrove }, MusicCategory.Strings,
                InstrumentType.PluckedString,
                0.15f, 0.30f, 0.30f, -1f, false, new[] { 55, 59, 62, 59, 55, 59, 64, 59 },
                new[] { 0f, 0.5f, 1f, 1.5f, 2f, 2.5f, 3f, 3.5f }, 0.38f, new Color(0.38f, 0.70f, 0.50f)));

            plants.Add(Make("chordbloom", "Chordbloom", "Wide petals form warm acoustic guitar chords.",
                PlantRarity.Uncommon,
                new[] { BiomeType.ResonanceGrove }, MusicCategory.Strings, InstrumentType.Chord,
                0.25f, 0.45f, 0.10f, -1f, false, new[] { 55, 60, 62, 55 },
                new[] { 0f, 0.5f, 1f, 2f }, 0.75f, new Color(0.73f, 0.51f, 0.65f)));

            plants.Add(Make("wanderstring", "Wanderstring", "A rare vine plays short and free string phrases.",
                PlantRarity.Rare,
                new[] { BiomeType.BloomingMeadow, BiomeType.ResonanceGrove }, MusicCategory.Strings,
                InstrumentType.PluckedString,
                0.15f, 0.35f, 0.10f, 0.72f, false, new[] { 62, 67, 69, 74, 69 },
                new[] { 0f, 0.75f, 1.5f, 2.25f, 3f }, 0.48f, new Color(0.62f, 0.57f, 0.80f)));

            plants.Add(Make("bellflower", "Bellflower", "Hanging flowers ring like small clear bells.",
                PlantRarity.Common,
                new[] { BiomeType.BloomingMeadow, BiomeType.WhisperingMarsh }, MusicCategory.Melody,
                InstrumentType.Bell,
                0.15f, 0.20f, 0.48f, -1f, false, new[] { 67, 71, 74, 71 },
                new[] { 0f, 1f, 2f, 3f }, 0.8f, new Color(0.91f, 0.78f, 0.42f)));

            plants.Add(Make("whistlebloom", "Whistlebloom", "Hollow flowers make short wooden flute phrases.",
                PlantRarity.Uncommon,
                new[] { BiomeType.WhisperingMarsh }, MusicCategory.Melody, InstrumentType.Flute,
                0.35f, 0.30f, 0.20f, -1f, false, new[] { 67, 69, 71, 74 },
                new[] { 0f, 1.5f, 2f, 3.25f }, 0.65f, new Color(0.49f, 0.76f, 0.74f)));

            plants.Add(Make("glasspetal", "Glasspetal", "Clear petals make bright glass and kalimba tones.",
                PlantRarity.Rare,
                new[] { BiomeType.WhisperingMarsh }, MusicCategory.Melody, InstrumentType.Bell,
                0.40f, 0.35f, 0.10f, 0.70f, false, new[] { 76, 79, 83, 79 },
                new[] { 0f, 0.75f, 1.5f, 2.5f }, 1.0f, new Color(0.65f, 0.89f, 0.90f)));

            plants.Add(Make("whisperdandelion", "Whisperdandelion", "Soft seeds carry a quiet wind sound.",
                PlantRarity.Common,
                new[] { BiomeType.BloomingMeadow, BiomeType.WhisperingMarsh }, MusicCategory.Ambient,
                InstrumentType.Ambient,
                0.10f, 0.15f, 0.25f, -1f, false, new[] { 67 },
                new[] { 0f }, 2.4f, new Color(0.79f, 0.83f, 0.75f)));

            plants.Add(Make("echolily", "Echolily", "A glowing water lily adds echo to nearby sounds.",
                PlantRarity.Uncommon,
                new[] { BiomeType.WhisperingMarsh }, MusicCategory.Ambient, InstrumentType.Ambient,
                0.48f, 0.20f, 0.05f, -1f, true, new[] { 55 },
                new[] { 0f }, 2.2f, new Color(0.45f, 0.79f, 0.81f)));

            plants.Add(Make("starseed", "Starseed", "Rare floating seeds add bright notes at the end of a phrase.",
                PlantRarity.Unique,
                new[] { BiomeType.ResonanceGrove }, MusicCategory.Ambient, InstrumentType.Bell,
                0.15f, 0.45f, 0.00f, 0.40f, false, new[] { 79, 86 },
                new[] { 2.5f, 3.5f }, 1.1f, new Color(0.85f, 0.84f, 0.55f)));

            plants.Add(Make("moonshard", "Moonshard", "Silver petals make a soft choir-like sound in dark places.",
                PlantRarity.Unique,
                new[] { BiomeType.ResonanceGrove, BiomeType.WhisperingMarsh }, MusicCategory.Ambient,
                InstrumentType.Ambient,
                0.15f, 0.30f, 0.00f, 0.30f, false, new[] { 67, 74 },
                new[] { 0f, 2f }, 2.0f, new Color(0.73f, 0.79f, 0.91f)));

            return plants;
        }

        private static PlantDefinition Make(
            string id,
            string name,
            string description,
            PlantRarity rarity,
            BiomeType[] biomes,
            MusicCategory category,
            InstrumentType instrument,
            float minMoisture,
            float minFertility,
            float minLight,
            float maxLight,
            bool nearbyWater,
            int[] notes,
            float[] beats,
            float noteLength,
            Color color) {
            return new PlantDefinition {
                id = id,
                displayName = name,
                latinName = name.Replace(" ", ""),
                description = description,
                rarity = rarity,
                biomes = biomes,
                category = category,
                instrument = instrument,
                minMoisture = minMoisture,
                minFertility = minFertility,
                minLight = minLight,
                maxLight = maxLight,
                requiresNearbyWater = nearbyWater,
                notes = notes,
                beats = beats,
                noteLength = noteLength,
                color = color
            };
        }
    }
}