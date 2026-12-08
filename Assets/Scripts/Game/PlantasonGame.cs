using System;
using System.Collections;
using System.Collections.Generic;
using Music;
using UnityEngine;
using World;
using World.Objects;

namespace Game {
    public class PlantasonGame : MonoBehaviour {
        public const int HotbarSize = 7;

        public WorldGrid World { get; private set; }
        public List<PlantDefinition> PlantDefinitions { get; private set; }
        public List<PlantasonPlant> GardenPlants { get; private set; }
        public PlantasonPlayer Player { get; private set; }
        public MusicSequencer Music { get; private set; }
        public bool PlantingMode { get; private set; }
        public bool ChestMode { get; private set; }
        public bool DebugView { get; private set; }

        public bool PuzzleActive {
            get { return puzzleActive; }
        }

        public string DebugSummary { get; private set; }
        public bool GardenRestored { get; private set; }
        public int ResonanceShards { get; private set; }
        public string Message { get; private set; }
        public float MessageTime { get; private set; }
        public int SelectedHotbarSlot { get; private set; }

        public string SelectedSeedId {
            get { return hotbar[SelectedHotbarSlot]; }
        }

        public int WorldSeed { get; private set; }
        public HashSet<string> CollectedWildIds { get; private set; }
        public HashSet<string> DiscoveredPlantIds { get; private set; }
        public PlantasonPlant PlantPrefab { get; private set; }

        private Transform generatedPlantsRoot;
        private PlantasonWorldRenderer worldRenderer;

        private readonly Dictionary<string, PlantDefinition> definitionsById = new();
        private readonly Dictionary<string, int> chestSeeds = new();
        private readonly Dictionary<string, int> carriedSeeds = new();

        private readonly string[] hotbar = new string[HotbarSize];
        private readonly HashSet<string> solvedShrines = new();
        private readonly List<PlantasonInteractable> interactables = new();
        private PlantasonShrine activeShrine;
        private int puzzleIndex;
        private bool puzzleActive;
        private bool puzzleCanAnswer;
        private bool puzzleSequencePlaying;
        private bool resumeMusicAfterPuzzle;

        public void Setup(
            WorldGrid world,
            List<PlantDefinition> definitions,
            MusicSequencer music,
            PlantasonPlant plantPrefab,
            Transform plantRoot,
            int seed,
            PlantasonWorldRenderer renderer) {
            World = world;
            PlantDefinitions = definitions;
            Music = music;
            worldRenderer = renderer;
            definitionsById.Clear();
            chestSeeds.Clear();
            carriedSeeds.Clear();
            solvedShrines.Clear();
            interactables.Clear();
            Array.Clear(hotbar, 0, hotbar.Length);
            SelectedHotbarSlot = 0;
            ResonanceShards = 0;
            GardenRestored = false;
            PlantingMode = false;
            ChestMode = false;
            DebugView = false;
            puzzleActive = false;
            puzzleCanAnswer = false;
            puzzleSequencePlaying = false;
            resumeMusicAfterPuzzle = false;
            activeShrine = null;
            PlantPrefab = plantPrefab;
            generatedPlantsRoot = plantRoot;
            WorldSeed = seed;
            GardenPlants = new List<PlantasonPlant>();
            CollectedWildIds = new HashSet<string>();
            DiscoveredPlantIds = new HashSet<string>();

            for (int i = 0; i < definitions.Count; i++) {
                if (definitions[i] != null && !string.IsNullOrEmpty(definitions[i].id))
                    definitionsById[definitions[i].id] = definitions[i];
            }

            SetMessage("You enter the hidden cave! An ancient garden waits in the dark...");
        }

        private void Update() {
            if (MessageTime > 0f) MessageTime = Mathf.Max(0f, MessageTime - Time.deltaTime);
            if (puzzleActive && puzzleCanAnswer) ReadPuzzleInput();
        }

        public void SetPlayer(PlantasonPlayer player) {
            Player = player;
        }

        public void RegisterPlantAt(Vector2Int cell) {
            CellData data = World != null ? World.GetCell(cell.x, cell.y) : null;
            if (data == null) return;
            data.plantCount++;
            // if (worldRenderer != null) worldRenderer.RefreshCell(World, cell);
        }

        public void UnregisterPlantAt(Vector2Int cell) {
            CellData data = World != null ? World.GetCell(cell.x, cell.y) : null;
            if (data == null) return;
            data.plantCount = Mathf.Max(0, data.plantCount - 1);
            // if (worldRenderer != null) worldRenderer.RefreshCell(World, cell);
        }

        public void RegisterInteractable(PlantasonInteractable item) {
            if (item != null && !interactables.Contains(item)) interactables.Add(item);
        }

        public void UnregisterInteractable(PlantasonInteractable item) {
            if (item != null) interactables.Remove(item);
        }

        public void InteractNearest(Vector3 position) {
            if (puzzleActive) {
                SetMessage("Finish the tone puzzle first.");
                return;
            }

            PlantasonInteractable nearest = GetNearestInteractable(position);
            if (nearest == null) {
                SetMessage("There is nothing close enough to interact with.");
                return;
            }

            nearest.Interact();
        }

        public PlantasonInteractable GetNearestInteractable(Vector3 position) {
            PlantasonInteractable nearest = null;
            float bestDistance = 2.25f;

            for (int i = interactables.Count - 1; i >= 0; i--) {
                PlantasonInteractable item = interactables[i];
                if (item == null) {
                    interactables.RemoveAt(i);
                    continue;
                }

                float distance = Vector2.Distance(position, item.transform.position);
                if (distance < bestDistance) {
                    bestDistance = distance;
                    nearest = item;
                }
            }

            return nearest;
        }

        public void CollectPlant(PlantasonPlant plant) {
            if (plant == null || plant.Definition == null) return;

            string id = plant.Definition.id;
            if (!TryGiveSeed(id, 1)) {
                SetMessage("Hotbar is full!");
                return;
            }

            DiscoveredPlantIds.Add(id);
            if (!string.IsNullOrEmpty(plant.PersistentId)) CollectedWildIds.Add(plant.PersistentId);

            Music.PlayPlantPreview(plant.Definition);
            SetMessage("Collected " + plant.Definition.displayName + ".");
            plant.RemoveFromWorld();
        }

        public void EnterChestMode() {
            ChestMode = true;
            PlantingMode = false;
            SetMessage("Seed chest open.", 3f);
        }

        public void HandleChestInput() {
            if (!ChestMode) return;

            if (Input.GetKeyDown(KeyCode.Escape) || Input.GetKeyDown(KeyCode.E)) {
                ExitChestMode();
                return;
            }

            bool all = Input.GetKey(KeyCode.LeftShift) || Input.GetKey(KeyCode.RightShift);
            for (int i = 0; i < HotbarSize; i++)
                if (Input.GetKeyDown((KeyCode)((int)KeyCode.Alpha1 + i)))
                    StoreSlot(i, all);

            if (Input.GetKeyDown(KeyCode.Q)) StoreEverything();
            if (Input.GetKeyDown(KeyCode.R)) TakeEverything();
        }

        public void ExitChestMode() {
            ChestMode = false;
            SetMessage("Seed chest closed.");
        }

        // hotbar -> chest
        public void StoreSlot(int slot, bool all) {
            string id = hotbar[slot];
            int carried = GetSeedCount(id);
            if (carried <= 0) return;

            int amount = all ? carried : 1;
            TakeSeed(id, amount);
            AddSeed(chestSeeds, id, amount);
            SetMessage("Stored " + GetDefinition(id).displayName + " x" + amount + ".", 3f);
        }

        public void StoreEverything() {
            for (int i = 0; i < HotbarSize; i++) StoreSlot(i, true);
            SetMessage("All seeds are in the chest.", 3f);
        }

        // chest -> hotbar
        public bool TakeFromChest(string id, bool all) {
            int stored;
            if (!chestSeeds.TryGetValue(id, out stored) || stored <= 0) return false;

            int amount = all ? stored : 1;
            if (!TryGiveSeed(id, amount)) {
                SetMessage("Your hotbar is full.", 3f);
                return false;
            }

            RemoveSeed(chestSeeds, id, amount);
            SetMessage("Took " + GetDefinition(id).displayName + " x" + amount + ".", 3f);
            return true;
        }

        public void TakeEverything() {
            int left = 0;
            foreach (PlantasonSeedEntry entry in GetChestEntries())
                if (!TakeFromChest(entry.id, true))
                    left++;

            SetMessage(left == 0 ? "You took everything." : "Hotbar is full. Types left in the chest: " + left + ".", 3f);
        }

        // adds seeds to the player, every carried type needs a hotbar slot
        private bool TryGiveSeed(string id, int amount) {
            int slot = FindHotbarSlot(id);
            if (slot < 0) slot = FindEmptyHotbarSlot();
            if (slot < 0) return false;

            hotbar[slot] = id;
            AddSeed(carriedSeeds, id, amount);
            return true;
        }

        // removes seeds from the player and frees the slot when nothing is left
        private void TakeSeed(string id, int amount) {
            RemoveSeed(carriedSeeds, id, amount);
            if (GetSeedCount(id) > 0) return;

            int slot = FindHotbarSlot(id);
            if (slot >= 0) hotbar[slot] = string.Empty;
        }

        public void TogglePlantingMode() {
            if (ChestMode) ExitChestMode();
            PlantingMode = !PlantingMode;
            SetMessage(PlantingMode ? "Planting mode on." : "Planting mode off.");
        }

        public void SelectHotbarSlot(int slot) {
            if (slot < 0 || slot >= HotbarSize) return;
            SelectedHotbarSlot = slot;
            string id = hotbar[slot];
            if (string.IsNullOrEmpty(id)) {
                SetMessage("Hotbar slot " + (slot + 1) + " is empty");
                return;
            }

            PlantDefinition definition = GetDefinition(id);
            int count = GetSeedCount(id);
            SetMessage(definition.displayName + " selected (" + count + " seeds)", 3f);
        }

        public void TryPlantAt(Vector2Int cell) {
            if (!PlantingMode) {
                SetMessage("Press P to enter planting mode.");
                return;
            }

            string id = SelectedSeedId;
            if (string.IsNullOrEmpty(id) || GetSeedCount(id) <= 0) {
                SetMessage("Select a hotbar slot with seeds first.");
                return;
            }

            PlantDefinition definition = GetDefinition(id);
            if (definition == null) return;

            if (!World.IsGardenCell(cell)) {
                SetMessage("Plants can only grow inside the ancient garden.");
                return;
            }

            if (IsGardenCellOccupied(cell)) {
                SetMessage("This garden tile is already used.");
                return;
            }

            if (!definition.CanGrowAt(World, cell)) {
                SetMessage(GetGrowthReason(definition, cell));
                return;
            }

            PlantasonPlant planted = Instantiate(PlantPrefab, generatedPlantsRoot);
            planted.name = "Garden Plant - " + definition.displayName;
            planted.Setup(this, definition, false, "", cell, false);
            GardenPlants.Add(planted);
            TakeSeed(id, 1);
            // RemoveSeed(chestSeeds, id, 1);
            //
            // if (GetSeedCount(id) <= 0) {
            //     hotbar[SelectedHotbarSlot] = string.Empty;
            // }

            SetMessage(definition.displayName + " is now part of your garden");
        }

        public void RemoveGardenPlant(Vector2Int cell) {
            for (int i = 0; i < GardenPlants.Count; i++) {
                PlantasonPlant plant = GardenPlants[i];
                if (plant == null || plant.GridCell != cell) continue;

                if (!TryGiveSeed(plant.Definition.id, 1)) {
                    SetMessage("Horbar is full!");
                    return;
                }

                GardenPlants.RemoveAt(i);
                plant.RemoveFromWorld();
                SetMessage("Picked up " + plant.Definition.displayName);
                return;
            }

            SetMessage("There is no garden plant on this tile");
        }

        public void StartPuzzle(PlantasonShrine shrine) {
            if (shrine == null || shrine.IsSolved) return;
            activeShrine = shrine;
            puzzleIndex = 0;
            puzzleActive = true;
            puzzleCanAnswer = false;
            resumeMusicAfterPuzzle = Music != null && Music.IsPlaying;
            if (resumeMusicAfterPuzzle) Music.PauseComposition();
            SetMessage("The resonance stone plays a tone pattern");
            StartCoroutine(PlayPuzzleSequence());
        }

        private IEnumerator PlayPuzzleSequence() {
            puzzleSequencePlaying = true;
            puzzleCanAnswer = false;
            yield return new WaitForSeconds(0.35f);

            for (int i = 0; i < activeShrine.Sequence.Length; i++) {
                Music.PlayPuzzleTone(activeShrine.Sequence[i]);
                yield return new WaitForSeconds(0.58f);
            }

            puzzleSequencePlaying = false;
            puzzleCanAnswer = true;
            SetMessage("The tone pattern is ready.");
        }

        private void ReadPuzzleInput() {
            if (Input.GetKeyDown(KeyCode.Escape)) {
                EndPuzzle();
                SetMessage("You step away");

                return;
            }

            int key = -1;
            if (Input.GetKeyDown(KeyCode.Z)) key = 0;
            if (Input.GetKeyDown(KeyCode.X)) key = 1;
            if (Input.GetKeyDown(KeyCode.C)) key = 2;
            if (Input.GetKeyDown(KeyCode.V)) key = 3;
            if (key < 0) return;

            int expected = activeShrine.Sequence[puzzleIndex];
            if (key == expected) {
                Music.PlayPuzzleTone(key);
                puzzleIndex++;
                if (puzzleIndex >= activeShrine.Sequence.Length) {
                    activeShrine.MarkSolved();
                    solvedShrines.Add(activeShrine.ShrineId);
                    ResonanceShards++;
                    EndPuzzle();
                    SetMessage("Resonance restored. You found a Resonance Shard.");
                }
                else {
                    SetMessage("Correct tone: " + puzzleIndex + " / " + activeShrine.Sequence.Length + ".");
                }
            }
            else {
                puzzleIndex = 0;
                SetMessage("The pattern was not correct. Listen again.");
                if (!puzzleSequencePlaying) StartCoroutine(PlayPuzzleSequence());
            }
        }

        public void UseAltar() {
            if (GardenRestored) {
                Music.TogglePlayback();
                SetMessage(Music.IsPlaying ? "The garden song is playing" : "The garden song is paused");
                return;
            }

            if (Music.HasComposition && Music.IsPlaying) {
                Music.PauseComposition();
                SetMessage("Preview paused");
                return;
            }

            if (GardenPlants.Count == 0) {
                SetMessage("Plant musical seeds in the garden before you play.");
                return;
            }

            HashSet<MusicCategory> categories = new HashSet<MusicCategory>();
            for (int i = 0; i < GardenPlants.Count; i++) {
                if (GardenPlants[i] != null) categories.Add(GardenPlants[i].Definition.category);
            }

            bool hasAllResonance = ResonanceShards >= 3;
            bool hasAllCategories = categories.Count >= 5;
            if (hasAllResonance && hasAllCategories) {
                Music.PlayGardenComposition(GardenPlants);
                GardenRestored = true;
                SetMessage("The ancient garden is awake!");
                return;
            }

            if (Music.HasComposition) {
                Music.TogglePlayback();
                SetMessage(Music.IsPlaying
                    ? "Preview resumed, but the garden song is not restored yet!"
                    : "Preview paused, but the garden song is not restored yet!");
                return;
            }

            Music.PlayGardenComposition(GardenPlants);
            if (!hasAllResonance && !hasAllCategories)
                SetMessage("Preview playing - solve 3 Resonance Stones and plant all 5 music groups to restore the garden");
            else if (!hasAllResonance)
                SetMessage("Preview playing - solve 3 Resonance Stones to restore the garden");
            else
                SetMessage("Preview playing - plant Rhythm, Bass, Strings, Melody and Ambient plants to restore the garden");
        }

        private void EndPuzzle() {
            puzzleActive = false;
            puzzleCanAnswer = false;
            puzzleSequencePlaying = false;
            activeShrine = null;
            if (resumeMusicAfterPuzzle) {
                resumeMusicAfterPuzzle = false;
                StartCoroutine(ResumeGardenMusicAfterPuzzle());
            }
        }

        private IEnumerator ResumeGardenMusicAfterPuzzle() {
            yield return new WaitForSeconds(0.55f);
            if (!puzzleActive && Music != null) Music.ResumeComposition();
        }

        public void SetMessage(string text, float duration = 5f) {
            Message = text != null ? text.TrimEnd().TrimEnd('.') : string.Empty;
            MessageTime = duration;
        }

        public void SetDebugSummary(string summary) {
            DebugSummary = summary;
        }

        public string GetObjective() {
            if (GardenRestored) return "The ancient garden is awake!";
            if (ResonanceShards < 3) return "Find and solve 3 Resonance Stones.";

            return !HasAllMusicCategories()
                ? "Plant one seed from each of the five music groups"
                : "Return to the ancient altar and play your song";
        }

        public string GetBiomeName(Vector2 position) {
            Vector2Int cell = World.WorldToCell(position);
            CellData data = World.GetCell(cell.x, cell.y);
            if (data == null) return "Unknown cave";
            if (data.biome == BiomeType.BloomingMeadow) return "Blooming Meadow";
            if (data.biome == BiomeType.WhisperingMarsh) return "Whispering Marsh";
            if (data.biome == BiomeType.ResonanceGrove) return "Resonance Grove";
            return "Ancient Garden";
        }

        public void ToggleDebugView() {
            DebugView = !DebugView;
            SetMessage(DebugView ? "Debug view on." : "Debug view off.");
        }

        public bool IsShrineSolved(string id) {
            return solvedShrines.Contains(id);
        }

        private bool IsGardenCellOccupied(Vector2Int cell) {
            for (int i = 0; i < GardenPlants.Count; i++)
                if (GardenPlants[i] != null && GardenPlants[i].GridCell == cell)
                    return true;
            return false;
        }

        private string GetGrowthReason(PlantDefinition definition, Vector2Int cell) {
            CellData data = World.GetCell(cell.x, cell.y);
            if (data == null || data.isWater) return "This tile is too wet for planting.";
            if (data.moisture < definition.minMoisture) return "This plant needs more moisture.";
            if (data.fertility < definition.minFertility) return "This plant needs richer soil.";
            if (data.light < definition.minLight) return "This plant needs more light.";
            if (definition.maxLight >= 0f && data.light > definition.maxLight) return "This plant needs a darker place.";
            if (definition.requiresNearbyWater && !World.HasWaterNear(cell, 1)) return "This plant needs water nearby.";
            return "This plant cannot grow here.";
        }

        private bool HasAllMusicCategories() {
            HashSet<MusicCategory> categories = new HashSet<MusicCategory>();
            for (int i = 0; i < GardenPlants.Count; i++)
                if (GardenPlants[i] != null)
                    categories.Add(GardenPlants[i].Definition.category);
            return categories.Count == 5;
        }

        public int GetSeedCount(string id) {
            return !string.IsNullOrEmpty(id) && carriedSeeds.TryGetValue(id, out var count) ? count : 0;
        }

        public string GetHotbarPlantId(int slot) {
            return slot >= 0 && slot < HotbarSize ? hotbar[slot] : string.Empty;
        }

        public PlantDefinition GetPlantDefinition(string id) {
            return GetDefinition(id);
        }

        public PlantDefinition GetDefinition(string id) {
            if (string.IsNullOrEmpty(id)) return null;
            PlantDefinition definition;
            definitionsById.TryGetValue(id, out definition);
            return definition;
        }

        public List<PlantasonSeedEntry> GetChestEntries() {
            List<PlantasonSeedEntry> entries = new List<PlantasonSeedEntry>();
            for (int i = 0; i < PlantDefinitions.Count; i++) {
                string id = PlantDefinitions[i].id;
                if (chestSeeds.ContainsKey(id) && chestSeeds[id] > 0)
                    entries.Add(new PlantasonSeedEntry { id = id, count = chestSeeds[id] });
            }

            return entries;
        }

        private int FindHotbarSlot(string id) {
            for (int i = 0; i < HotbarSize; i++)
                if (hotbar[i] == id)
                    return i;
            return -1;
        }

        private int FindEmptyHotbarSlot() {
            for (int i = 0; i < HotbarSize; i++)
                if (string.IsNullOrEmpty(hotbar[i]))
                    return i;
            return -1;
        }

        private void AddSeed(Dictionary<string, int> target, string id, int count) {
            if (target.ContainsKey(id)) target[id] += count;
            else target[id] = count;
        }

        private void RemoveSeed(Dictionary<string, int> target, string id, int count) {
            if (!target.ContainsKey(id)) return;
            target[id] -= count;
            if (target[id] <= 0) target.Remove(id);
        }
    }
}
