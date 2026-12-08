using Game;
using UnityEngine;

namespace World.Objects {
    [RequireComponent(typeof(SpriteRenderer))]
    public class PlantasonShrine : PlantasonInteractable {
        [Header("Shrine data")] [SerializeField]
        private string shrineId;

        [SerializeField] private BiomeType biome;
        [SerializeField] private int[] sequence = { 0, 1, 0 };
        [SerializeField] private Color solvedColor = new Color(0.55f, 0.85f, 0.65f);

        public string ShrineId {
            get { return shrineId; }
        }

        public BiomeType Biome {
            get { return biome; }
        }

        public int[] Sequence {
            get { return sequence; }
        }

        public bool IsSolved { get; private set; }

        public void Setup(PlantasonGame owner) {
            game = owner;
            GridCell = owner.World.WorldToCell(transform.position);
            IsSolved = owner.IsShrineSolved(shrineId);
            Prompt = IsSolved ? "Restored resonance stone" : "Resonance stone";
            UpdateVisual();
            owner.RegisterInteractable(this);
        }

        public override void Interact() {
            if (IsSolved) {
                game.SetMessage("This resonance stone is already awake.");
                return;
            }

            game.StartPuzzle(this);
        }

        public void MarkSolved() {
            IsSolved = true;
            Prompt = "Restored resonance stone";
            UpdateVisual();
        }

        private void UpdateVisual() {
            SpriteRenderer spriteRenderer = GetComponent<SpriteRenderer>();
            if (spriteRenderer != null && IsSolved) spriteRenderer.color = solvedColor;
        }
    }
}