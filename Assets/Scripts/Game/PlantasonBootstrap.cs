using System;
using System.Collections.Generic;
using Music;
using UI;
using UnityEngine;
using World;
using World.Gen;
using World.Objects;
using Random = System.Random;

namespace Game {
    public class PlantasonBootstrap : MonoBehaviour {
        [Header("Scene systems")] [SerializeField]
        private PlantasonGame game;

        [SerializeField] private MusicSequencer music;
        [SerializeField] private PlantasonPlayer player;
        [SerializeField] private PlantasonUI ui;
        [SerializeField] private PlantasonWorldRenderer worldRenderer;
        [SerializeField] private PlantasonCameraFollow cameraFollow;

        [Header("Scene objects")] [SerializeField]
        private PlantasonChest seedChest;

        [SerializeField] private PlantasonAltar ancientAltar;
        [SerializeField] private PlantasonShrine[] shrines;
        [SerializeField] private PlantasonPlant plantPrefab;
        [SerializeField] private Transform generatedPlantsRoot;
        [SerializeField] private Sprite[] plantSprites = new Sprite[17];

        [Header("World settings")] [SerializeField]
        private bool useFixedSeed;

        [SerializeField] private int fixedSeed = 716203;

        private AnnealingResult annealingResult;

        private void Start() {
            Application.targetFrameRate = 60;
            if (!ValidateSceneReferences()) return;

            int seed = useFixedSeed ? fixedSeed : UnityEngine.Random.Range(10000, 99999999);
            WorldGrid world = PlantasonWorldGenerator.Generate(seed);
            PlaceKeyObjects(world);
            worldRenderer.DrawWorld(world, seed);

            List<PlantDefinition> definitions = PlantasonCatalog.Create();
            ApplyPlantSprites(definitions);
            music.Setup();
            game.Setup(world, definitions, music, plantPrefab, generatedPlantsRoot, seed, worldRenderer);

            player.Setup(game, new Vector2(2f, world.Height / 2f));
            seedChest.Setup(game);
            ancientAltar.Setup(game);
            for (int i = 0; i < shrines.Length; i++) {
                if (shrines[i] != null) shrines[i].Setup(game);
            }

            SpawnWildPlants(world, definitions, seed);
            cameraFollow.SetTarget(player.transform);
            ui.Setup(game);

            string saText = annealingResult == null
                ? "SA: no rare plants"
                : "SA score: " + annealingResult.startScore.ToString("F1") + " -> " +
                  annealingResult.bestScore.ToString("F1") + " / " + annealingResult.iterations + " steps";
            game.SetDebugSummary("Seed: " + seed + "\n" + saText + "\nTile map: " + world.Width + " x " + world.Height +
                                 "\nPlants in catalog: " + definitions.Count);
        }

        private bool ValidateSceneReferences() {
            bool valid = true;
            if (game == null) {
                Debug.LogError("Plantason: assign PlantasonGame in the Bootstrap Inspector.");
                valid = false;
            }

            if (music == null) {
                Debug.LogError("Plantason: assign MusicSequencer in the Bootstrap Inspector.");
                valid = false;
            }

            if (player == null) {
                Debug.LogError("Plantason: assign Player in the Bootstrap Inspector.");
                valid = false;
            }

            if (ui == null) {
                Debug.LogError("Plantason: assign PlantasonUI in the Bootstrap Inspector.");
                valid = false;
            }

            if (worldRenderer == null) {
                Debug.LogError("Plantason: assign PlantasonWorldRenderer in the Bootstrap Inspector.");
                valid = false;
            }

            if (cameraFollow == null) {
                Debug.LogError("Plantason: assign PlantasonCameraFollow in the Bootstrap Inspector.");
                valid = false;
            }

            if (seedChest == null) {
                Debug.LogError("Plantason: assign the Seed Chest in the Bootstrap Inspector.");
                valid = false;
            }

            if (ancientAltar == null) {
                Debug.LogError("Plantason: assign the Ancient Altar in the Bootstrap Inspector.");
                valid = false;
            }

            if (plantPrefab == null) {
                Debug.LogError("Plantason: assign the Plant prefab in the Bootstrap Inspector.");
                valid = false;
            }

            if (generatedPlantsRoot == null) {
                Debug.LogError("Plantason: assign the GeneratedPlants transform in the Bootstrap Inspector.");
                valid = false;
            }

            if (shrines == null || shrines.Length != 3) {
                Debug.LogError("Plantason: assign exactly three Resonance Shrines.");
                valid = false;
            }
            else {
                for (int i = 0; i < shrines.Length; i++) {
                    if (shrines[i] == null) {
                        Debug.LogError("Plantason: assign all three Resonance Shrines in the Bootstrap Inspector.");
                        valid = false;
                    }
                }
            }

            return valid;
        }


        private void ApplyPlantSprites(List<PlantDefinition> definitions) {
            if (plantSprites == null) return;
            int count = Mathf.Min(definitions.Count, plantSprites.Length);
            for (int i = 0; i < count; i++) {
                if (plantSprites[i] != null) definitions[i].sprite = plantSprites[i];
            }
        }

        private void SpawnWildPlants(WorldGrid world, List<PlantDefinition> definitions, int seed) {
            Random random = new Random(seed + 117);
            List<RarePlantRequest> rareRequests = new List<RarePlantRequest>();
            Dictionary<string, List<Vector2Int>> candidatesById = new Dictionary<string, List<Vector2Int>>();
            HashSet<Vector2Int> reservedCells = GetReservedCells(world);

            for (int i = 0; i < definitions.Count; i++) {
                PlantDefinition definition = definitions[i];
                List<Vector2Int> candidates = FindCandidates(world, definition);
                if (candidates.Count == 0) candidates = FindFallbackCandidates(world, definition);
                candidates.RemoveAll(cell => reservedCells.Contains(cell));
                if (candidates.Count == 0) {
                    Debug.LogWarning("Plantason: no spawn cells for " + definition.displayName + ".");
                    continue;
                }

                candidatesById[definition.id] = candidates;
                if (definition.rarity == PlantRarity.Rare || definition.rarity == PlantRarity.Unique)
                    rareRequests.Add(new RarePlantRequest { definition = definition, candidates = candidates });
            }

            Vector2Int start = new Vector2Int(2, world.Height / 2);
            annealingResult = SimulatedAnnealing.Optimize(rareRequests, start, world.GardenCenter, seed + 313, 2600);
            HashSet<Vector2Int> usedCells = new HashSet<Vector2Int>(reservedCells);

            for (int i = 0; i < definitions.Count; i++) {
                PlantDefinition definition = definitions[i];
                List<Vector2Int> candidates;
                if (!candidatesById.TryGetValue(definition.id, out candidates) || candidates.Count == 0) continue;

                int count = GetSpawnCount(definition.rarity);
                int rareIndex = FindRareIndex(rareRequests, definition.id);
                for (int plantIndex = 0; plantIndex < count; plantIndex++) {
                    string key = definition.id + "_" + plantIndex;
                    if (game.CollectedWildIds.Contains(key)) continue;

                    Vector2Int cell;
                    if (rareIndex >= 0 && plantIndex == 0 && annealingResult.positions.Length > rareIndex)
                        cell = annealingResult.positions[rareIndex];
                    else
                        cell = PickFreeCell(candidates, usedCells, random);

                    if (usedCells.Contains(cell)) cell = PickFreeCell(candidates, usedCells, random);
                    usedCells.Add(cell);

                    PlantasonPlant plant = Instantiate(plantPrefab, generatedPlantsRoot);
                    plant.name = "Wild Plant - " + definition.displayName;
                    plant.Setup(game, definition, true, key, cell, true);
                }
            }
        }


        private HashSet<Vector2Int> GetReservedCells(WorldGrid world) {
            HashSet<Vector2Int> reserved = new HashSet<Vector2Int>();
            ReserveArea(reserved, new Vector2Int(2, world.Height / 2), 2);
            ReserveArea(reserved, world.WorldToCell(seedChest.transform.position), 1);
            ReserveArea(reserved, world.WorldToCell(ancientAltar.transform.position), 1);
            for (int i = 0; i < shrines.Length; i++) {
                if (shrines[i] != null) ReserveArea(reserved, world.WorldToCell(shrines[i].transform.position), 1);
            }

            return reserved;
        }

        private void PlaceKeyObjects(WorldGrid world) {
            HashSet<Vector2Int> reserved = new HashSet<Vector2Int>();
            ReserveArea(reserved, new Vector2Int(2, world.Height / 2), 2);
            for (int i = 0; i < shrines.Length; i++)
                if (shrines[i] != null)
                    ReserveArea(reserved, world.WorldToCell(shrines[i].transform.position), 1);

            Vector2Int? altarCell = FindNearestPlacementCell(
                world,
                world.WorldToCell(ancientAltar.transform.position),
                reserved,
                cell => cell.walkable && !cell.isWater && cell.biome == BiomeType.AncientGarden &&
                        cell.terrain == TerrainType.StoneFloor);

            if (!altarCell.HasValue)
                altarCell = FindNearestPlacementCell(world, world.GardenCenter, reserved, IsDryOutdoorCell);

            if (altarCell.HasValue) {
                SetObjectCell(ancientAltar.transform, altarCell.Value);
                ReserveArea(reserved, altarCell.Value, 1);
            }
            else Debug.LogWarning("Plantason: no suitable dry cell found for the music altar.");

            NormalizeObjectSprite(ancientAltar.transform, 1.16f);

            Vector2Int? chestCell = FindNearestPlacementCell(
                world,
                world.WorldToCell(seedChest.transform.position),
                reserved,
                cell => IsDryOutdoorCell(cell) && cell.biome != BiomeType.AncientGarden);

            if (chestCell.HasValue) {
                SetObjectCell(seedChest.transform, chestCell.Value);
                ReserveArea(reserved, chestCell.Value, 1);
            }
            else Debug.LogWarning("Plantason: no suitable dry cell found for the seed chest.");

            NormalizeObjectSprite(seedChest.transform, 1.02f);
        }

        private void NormalizeObjectSprite(Transform target, float targetHeight) {
            SpriteRenderer spriteRenderer = target.GetComponent<SpriteRenderer>();
            if (spriteRenderer == null || spriteRenderer.sprite == null || spriteRenderer.bounds.size.y <= 0f) return;
            spriteRenderer.color = Color.white;
            float factor = targetHeight / spriteRenderer.bounds.size.y;
            Vector3 scale = target.localScale;
            scale.x *= factor;
            scale.y *= factor;
            target.localScale = scale;
        }

        private Vector2Int? FindNearestPlacementCell(WorldGrid world, Vector2Int desired, HashSet<Vector2Int> reserved,
            Predicate<CellData> isSuitable) {
            Vector2Int? best = null;
            int bestDistance = int.MaxValue;
            for (int x = 1; x < world.Width - 1; x++)
            for (int y = 1; y < world.Height - 1; y++) {
                Vector2Int candidate = new Vector2Int(x, y);
                CellData cell = world.GetCell(x, y);
                if (reserved.Contains(candidate) || !isSuitable(cell)) continue;

                int dx = x - desired.x;
                int dy = y - desired.y;
                int distance = dx * dx + dy * dy;
                if (distance >= bestDistance) continue;
                best = candidate;
                bestDistance = distance;
            }

            return best;
        }

        private bool IsDryOutdoorCell(CellData cell) {
            return cell != null && cell.walkable && !cell.isWater && !cell.isGarden &&
                   cell.terrain != TerrainType.Wall && cell.terrain != TerrainType.GardenSoil &&
                   cell.terrain != TerrainType.ShallowWater;
        }

        private void SetObjectCell(Transform target, Vector2Int cell) {
            Vector3 position = target.position;
            target.position = new Vector3(cell.x, cell.y, position.z);
        }

        private void ReserveArea(HashSet<Vector2Int> reserved, Vector2Int center, int radius) {
            for (int x = -radius; x <= radius; x++)
            for (int y = -radius; y <= radius; y++)
                reserved.Add(new Vector2Int(center.x + x, center.y + y));
        }

        private List<Vector2Int> FindCandidates(WorldGrid world, PlantDefinition definition) {
            List<Vector2Int> candidates = new List<Vector2Int>();
            for (int x = 2; x < world.Width - 2; x++)
            for (int y = 2; y < world.Height - 2; y++) {
                Vector2Int cell = new Vector2Int(x, y);
                if (definition.CanSpawnAt(world, cell)) candidates.Add(cell);
            }

            return candidates;
        }

        private List<Vector2Int> FindFallbackCandidates(WorldGrid world, PlantDefinition definition) {
            List<Vector2Int> candidates = new List<Vector2Int>();
            for (int x = 2; x < world.Width - 2; x++)
            for (int y = 2; y < world.Height - 2; y++) {
                CellData cell = world.GetCell(x, y);
                if (cell == null || !cell.walkable || cell.isGarden || cell.isWater) continue;
                if (definition.ContainsBiome(cell.biome)) candidates.Add(new Vector2Int(x, y));
            }

            return candidates;
        }

        private int GetSpawnCount(PlantRarity rarity) {
            if (rarity == PlantRarity.Common) return 3;
            if (rarity == PlantRarity.Uncommon) return 2;
            return 1;
        }

        private int FindRareIndex(List<RarePlantRequest> requests, string id) {
            for (int i = 0; i < requests.Count; i++)
                if (requests[i].definition.id == id)
                    return i;
            return -1;
        }

        private Vector2Int PickFreeCell(List<Vector2Int> candidates, HashSet<Vector2Int> used, Random random) {
            for (int i = 0; i < 80; i++) {
                Vector2Int cell = candidates[random.Next(candidates.Count)];
                if (!used.Contains(cell)) return cell;
            }

            return candidates[random.Next(candidates.Count)];
        }
    }
}