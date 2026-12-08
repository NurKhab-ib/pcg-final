using Game;
using UnityEngine;

namespace World.Objects {
    [RequireComponent(typeof(SpriteRenderer))]
    public class PlantasonAltar : PlantasonInteractable {
        public void Setup(PlantasonGame owner) {
            GridCell = owner.World.WorldToCell(transform.position);
            game = owner;
            Prompt = "Music altar";
            owner.RegisterInteractable(this);
        }

        public override void Interact() {
            game.UseAltar();
        }
    }
}