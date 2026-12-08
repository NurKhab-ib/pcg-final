using System;
using System.Collections.Generic;
using UnityEngine;
using World;
using World.Objects;

namespace Music {
    public class MusicSection {
        public MusicSectionType type;
        public int bars;

        public MusicSection(MusicSectionType sectionType, int barCount) {
            type = sectionType;
            bars = barCount;
        }
    }

    [RequireComponent(typeof(AudioSource))]
    public class MusicSequencer : MonoBehaviour {
        public const float Bpm = 92f;
        public const int BeatsPerBar = 4;
        private const int SampleRate = 22050;

        private AudioSource source;
        private AudioSource oneShotSource;
        private AudioClip currentClip;
        private readonly List<MusicSection> sections = new List<MusicSection>();
        public string LastGrammarText { get; private set; }

        public bool IsPlaying {
            get { return source != null && source.isPlaying; }
        }

        public bool HasComposition {
            get { return source != null && source.clip != null; }
        }

        public void Setup() {
            source = GetComponent<AudioSource>();
            if (oneShotSource == null) oneShotSource = gameObject.AddComponent<AudioSource>();
            source.playOnAwake = false;
            source.loop = true;
            source.spatialBlend = 0f;
            source.volume = 0.82f;
            oneShotSource.playOnAwake = false;
            oneShotSource.loop = false;
            oneShotSource.spatialBlend = 0f;
            oneShotSource.volume = 0.7f;
        }

        public void PlayGardenComposition(List<PlantasonPlant> gardenPlants) {
            if (gardenPlants == null || gardenPlants.Count == 0) {
                return;
            }

            List<PlantDefinition> definitions = new List<PlantDefinition>();
            HashSet<string> ids = new HashSet<string>();
            for (int i = 0; i < gardenPlants.Count; i++) {
                if (gardenPlants[i] == null || gardenPlants[i].Definition == null) continue;
                if (ids.Add(gardenPlants[i].Definition.id)) definitions.Add(gardenPlants[i].Definition);
            }

            if (definitions.Count == 0) return;

            BuildGrammar();
            float[] samples = RenderComposition(definitions, gardenPlants);
            AudioClip clip = AudioClip.Create("Plantason Ancient Garden", samples.Length, 1, SampleRate, false);
            clip.SetData(samples, 0);

            source.Stop();
            if (currentClip != null) Destroy(currentClip);
            currentClip = clip;
            source.clip = currentClip;
            source.loop = true;
            source.Play();

            LastGrammarText = "Song -> Intro Main Variation Main Ending";
        }

        public void TogglePlayback() {
            if (source == null || source.clip == null) return;
            if (source.isPlaying) PauseComposition();
            else ResumeComposition();
        }

        public void PauseComposition() {
            if (source != null && source.isPlaying) source.Pause();
        }

        public void ResumeComposition() {
            if (source == null || source.clip == null || source.isPlaying) return;
            if (source.timeSamples > 0) source.UnPause();
            else source.Play();
        }

        public void Stop() {
            if (source != null) source.Stop();
        }

        public void PlayPuzzleTone(int noteIndex) {
            int[] notes = { 60, 64, 67, 72 };
            int index = Mathf.Clamp(noteIndex, 0, notes.Length - 1);
            PlayShortTone(notes[index], InstrumentType.Bell, 0.48f);
        }

        public void PlayPlantPreview(PlantDefinition definition) {
            if (definition == null || definition.notes == null || definition.notes.Length == 0) return;
            int note = definition.notes[0] < 0 ? 60 : definition.notes[0];
            PlayShortTone(note, definition.instrument, 0.65f);
        }

        private void BuildGrammar() {
            Dictionary<string, string[]> rules = new Dictionary<string, string[]>();
            rules["Song"] = new[] { "Intro", "Main", "Variation", "Main", "Ending" };

            List<string> symbols = new List<string>();
            ExpandSymbol("Song", rules, symbols, 0);
            sections.Clear();

            for (int i = 0; i < symbols.Count; i++) {
                MusicSectionType type;
                int bars;
                if (!Enum.TryParse<MusicSectionType>(symbols[i], out type)) continue;
                bars = type == MusicSectionType.Intro || type == MusicSectionType.Ending ? 2 : 4;
                sections.Add(new MusicSection(type, bars));
            }

            LastGrammarText = "Song -> Intro Main Variation Main Ending";
        }

        private void ExpandSymbol(string symbol, Dictionary<string, string[]> rules, List<string> output, int depth) {
            if (depth > 8) return;

            string[] expansion;
            if (!rules.TryGetValue(symbol, out expansion)) {
                output.Add(symbol);
                return;
            }

            for (int i = 0; i < expansion.Length; i++) {
                ExpandSymbol(expansion[i], rules, output, depth + 1);
            }
        }

        private float[] RenderComposition(List<PlantDefinition> plants, List<PlantasonPlant> gardenPlants) {
            float beatSeconds = 60f / Bpm;
            int totalBars = 0;
            for (int i = 0; i < sections.Count; i++) totalBars += sections[i].bars;
            float duration = totalBars * BeatsPerBar * beatSeconds + 1.4f;
            float[] mix = new float[Mathf.CeilToInt(duration * SampleRate)];

            bool hasEcho = HasAdjacentPair(gardenPlants, "bellflower", "echolily");
            bool strumChord = HasAdjacentPair(gardenPlants, "strumleaf", "chordbloom");
            bool bassHumm = HasAdjacentPair(gardenPlants, "bassvine", "hummbulb");
            bool rhythmPair = HasAdjacentPair(gardenPlants, "cracklegrass", "tambourbloom");
            int barCursor = 0;

            for (int s = 0; s < sections.Count; s++) {
                MusicSection section = sections[s];
                for (int p = 0; p < plants.Count; p++) {
                    PlantDefinition plant = plants[p];
                    if (!UsePlantInSection(plant, section.type)) continue;

                    for (int localBar = 0; localBar < section.bars; localBar++) {
                        int variation = section.type == MusicSectionType.Variation ? 1 : 0;
                        AddPlantBar(mix, plant, barCursor + localBar, beatSeconds, variation, hasEcho);
                    }
                }

                if (strumChord && section.type == MusicSectionType.Variation) {
                    AddExtraNote(mix, 62, InstrumentType.PluckedString,
                        (barCursor + 1) * BeatsPerBar * beatSeconds + 2.0f * beatSeconds, 0.52f);
                    AddExtraNote(mix, 67, InstrumentType.PluckedString,
                        (barCursor + 3) * BeatsPerBar * beatSeconds + 3.0f * beatSeconds, 0.48f);
                }

                if (bassHumm && section.type == MusicSectionType.Main) {
                    for (int b = 0; b < section.bars; b++) {
                        AddExtraNote(mix, 31, InstrumentType.Drone, (barCursor + b) * BeatsPerBar * beatSeconds, 1.7f);
                    }
                }

                if (rhythmPair && section.type == MusicSectionType.Variation) {
                    for (int b = 0; b < section.bars; b++) {
                        float start = (barCursor + b) * BeatsPerBar * beatSeconds;
                        AddExtraNote(mix, -1, InstrumentType.Shaker, start + 1.25f * beatSeconds, 0.13f);
                        AddExtraNote(mix, -1, InstrumentType.Shaker, start + 3.25f * beatSeconds, 0.13f);
                    }
                }

                barCursor += section.bars;
            }

            Normalize(mix);
            return mix;
        }

        private void AddPlantBar(float[] mix, PlantDefinition plant, int bar, float beatSeconds, int variation,
            bool hasEcho) {
            if (plant.notes == null || plant.beats == null) return;
            int count = Mathf.Min(plant.notes.Length, plant.beats.Length);
            float barStart = bar * BeatsPerBar * beatSeconds;

            for (int i = 0; i < count; i++) {
                float beat = plant.beats[i];
                int note = plant.notes[i];
                if (variation == 1 && plant.category == MusicCategory.Melody && i % 2 == 1) continue;
                if (variation == 1 && plant.category == MusicCategory.Rhythm && i % 2 == 0) continue;

                if (plant.instrument == InstrumentType.Chord && note >= 0) {
                    AddExtraNote(mix, note, InstrumentType.PluckedString, barStart + beat * beatSeconds,
                        plant.noteLength * 0.8f);
                    AddExtraNote(mix, note + 4, InstrumentType.PluckedString, barStart + beat * beatSeconds + 0.018f,
                        plant.noteLength * 0.8f);
                    AddExtraNote(mix, note + 7, InstrumentType.PluckedString, barStart + beat * beatSeconds + 0.036f,
                        plant.noteLength * 0.8f);
                }
                else {
                    float duration = plant.noteLength;
                    if (hasEcho && plant.category == MusicCategory.Melody) duration *= 1.35f;
                    AddExtraNote(mix, note, plant.instrument, barStart + beat * beatSeconds, duration);
                    if (hasEcho && plant.id == "bellflower") {
                        AddExtraNote(mix, note, InstrumentType.Bell, barStart + beat * beatSeconds + 0.24f,
                            duration * 0.55f, 0.28f);
                        AddExtraNote(mix, note, InstrumentType.Bell, barStart + beat * beatSeconds + 0.48f,
                            duration * 0.35f, 0.16f);
                    }
                }
            }
        }

        private bool UsePlantInSection(PlantDefinition plant, MusicSectionType section) {
            if (section == MusicSectionType.Intro) {
                return plant.category == MusicCategory.Ambient || plant.category == MusicCategory.Melody;
            }

            if (section == MusicSectionType.Ending) {
                return plant.category == MusicCategory.Ambient || plant.category == MusicCategory.Bass ||
                       plant.category == MusicCategory.Strings;
            }

            return true;
        }

        private bool HasAdjacentPair(List<PlantasonPlant> plants, string firstId, string secondId) {
            for (int i = 0; i < plants.Count; i++) {
                PlantasonPlant first = plants[i];
                if (first == null || first.Definition.id != firstId) continue;

                for (int j = 0; j < plants.Count; j++) {
                    PlantasonPlant second = plants[j];
                    if (second == null || second.Definition.id != secondId) continue;
                    int dx = Mathf.Abs(first.GridCell.x - second.GridCell.x);
                    int dy = Mathf.Abs(first.GridCell.y - second.GridCell.y);
                    if (dx <= 1 && dy <= 1 && (dx + dy) > 0) return true;
                }
            }

            return false;
        }

        private void AddExtraNote(float[] mix, int midi, InstrumentType instrument, float startTime, float duration,
            float volume = 0.15f) {
            RenderVoice(mix, midi, instrument, startTime, duration, volume);
        }

        private void RenderVoice(float[] mix, int midi, InstrumentType instrument, float startTime, float duration,
            float volume) {
            int start = Mathf.Max(0, Mathf.RoundToInt(startTime * SampleRate));
            int length = Mathf.Min(Mathf.RoundToInt(duration * SampleRate), mix.Length - start);
            if (length <= 0) return;

            float frequency = midi < 0 ? 0f : 440f * Mathf.Pow(2f, (midi - 69) / 12f);
            uint noiseState = (uint)(start + 7919 * (midi + 8) + (int)instrument * 104729 + 1);

            for (int i = 0; i < length; i++) {
                float t = i / (float)SampleRate;
                float progress = i / (float)length;
                float envelope = GetEnvelope(instrument, t, progress);
                float sample = 0f;

                if (instrument == InstrumentType.Shaker) {
                    noiseState = noiseState * 1664525u + 1013904223u;
                    float noise = ((noiseState >> 8) / 16777216f) * 2f - 1f;
                    sample = noise * 0.65f;
                }
                else if (instrument == InstrumentType.Drum) {
                    noiseState = noiseState * 1664525u + 1013904223u;
                    float noise = ((noiseState >> 8) / 16777216f) * 2f - 1f;
                    float pitchDrop = frequency <= 0f ? 90f : frequency * Mathf.Exp(-t * 10f);
                    sample = Mathf.Sin(2f * Mathf.PI * pitchDrop * t) * 0.75f + noise * 0.24f;
                }
                else if (instrument == InstrumentType.Bell) {
                    sample = Mathf.Sin(2f * Mathf.PI * frequency * t) * 0.7f;
                    sample += Mathf.Sin(2f * Mathf.PI * frequency * 2.4f * t) * 0.20f;
                    sample += Mathf.Sin(2f * Mathf.PI * frequency * 3.9f * t) * 0.10f;
                }
                else if (instrument == InstrumentType.Flute) {
                    float vibrato = Mathf.Sin(2f * Mathf.PI * 5.2f * t) * 2.2f;
                    float f = frequency * Mathf.Pow(2f, vibrato / 1200f);
                    sample = Mathf.Sin(2f * Mathf.PI * f * t) * 0.78f;
                    sample += Mathf.Sin(2f * Mathf.PI * f * 2f * t) * 0.12f;
                }
                else if (instrument == InstrumentType.Ambient || instrument == InstrumentType.Drone) {
                    sample = Mathf.Sin(2f * Mathf.PI * frequency * t) * 0.52f;
                    sample += Mathf.Sin(2f * Mathf.PI * frequency * 1.5f * t) * 0.16f;
                    sample += Mathf.Sin(2f * Mathf.PI * frequency * 2.01f * t) * 0.08f;
                }
                else {
                    sample = Mathf.Sin(2f * Mathf.PI * frequency * t) * 0.72f;
                    sample += Mathf.Sin(2f * Mathf.PI * frequency * 2f * t) * 0.18f;
                    sample += Mathf.Sin(2f * Mathf.PI * frequency * 3f * t) * 0.06f;
                }

                mix[start + i] += sample * envelope * volume;
            }
        }

        private float GetEnvelope(InstrumentType instrument, float time, float progress) {
            float attack = Mathf.Clamp01(time / 0.025f);
            float decay = 4.5f;
            if (instrument == InstrumentType.Shaker) decay = 13f;
            if (instrument == InstrumentType.Drum) decay = 8f;
            if (instrument == InstrumentType.Bell) decay = 2.1f;
            if (instrument == InstrumentType.Flute) decay = 1.2f;
            if (instrument == InstrumentType.Ambient) decay = 0.55f;
            if (instrument == InstrumentType.Drone) decay = 0.85f;
            if (instrument == InstrumentType.Chord) decay = 2.8f;

            float sustain = Mathf.Exp(-time * decay);
            if (instrument == InstrumentType.Flute || instrument == InstrumentType.Ambient ||
                instrument == InstrumentType.Drone) {
                return Mathf.Lerp(0.1f, 1f, attack) * Mathf.Lerp(0.92f, 0.72f, progress);
            }

            return attack * sustain;
        }

        private void Normalize(float[] mix) {
            float peak = 0f;
            for (int i = 0; i < mix.Length; i++) peak = Mathf.Max(peak, Mathf.Abs(mix[i]));
            if (peak < 0.001f) return;

            float scale = 0.82f / peak;
            for (int i = 0; i < mix.Length; i++) {
                float value = mix[i] * scale;
                mix[i] = Mathf.Clamp(value, -0.95f, 0.95f);
            }
        }

        private void PlayShortTone(int midi, InstrumentType instrument, float duration) {
            if (oneShotSource == null) return;
            float[] samples = new float[Mathf.CeilToInt(duration * SampleRate)];
            RenderVoice(samples, midi, instrument, 0f, duration, 0.38f);
            AudioClip clip = AudioClip.Create("Plantason Note", samples.Length, 1, SampleRate, false);
            clip.SetData(samples, 0);
            oneShotSource.PlayOneShot(clip, 1f);
            Destroy(clip, duration + 0.1f);
        }
    }
}