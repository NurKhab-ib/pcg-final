using Game;
using UnityEngine;

namespace World.Objects {
    [RequireComponent(typeof(SpriteRenderer))]
    public class PlantasonChest : PlantasonInteractable {
        public void Setup(PlantasonGame owner) {
            game = owner;
            GridCell = owner.World.WorldToCell(transform.position);
            Prompt = "Seed chest";
            owner.RegisterInteractable(this);
        }

        public override void Interact() {
            game.EnterChestMode();
        }
    }
}