using Game;
using UnityEngine;
using World.Gen;

namespace World.Objects {
    [RequireComponent(typeof(SpriteRenderer))]
    public class PlantasonPlant : PlantasonInteractable {
        public PlantDefinition Definition { get; private set; }
        public bool IsWild { get; private set; }
        public string PersistentId { get; private set; }

        public void Setup(
            PlantasonGame owner,
            PlantDefinition definition,
            bool isWild,
            string persistentId,
            Vector2Int cell,
            bool register) {
            Definition = definition;
            IsWild = isWild;
            PersistentId = persistentId;
            GridCell = cell;
            game = owner;
            Prompt = definition.displayName;

            SpriteRenderer plantRenderer = GetComponent<SpriteRenderer>();
            bool hasArtSprite = definition.sprite != null;
            plantRenderer.sprite = hasArtSprite ? definition.sprite : SpriteFactory.ForCategory(definition.category);
            plantRenderer.color = hasArtSprite ? Color.white : definition.color;
            plantRenderer.sortingOrder = 20 - cell.y * 10;
            transform.position = new Vector3(cell.x, cell.y, -0.1f);
            transform.localScale = Vector3.one;
            float targetHeight = GetTargetHeight(definition, cell, isWild);
            float spriteHeight = plantRenderer.sprite != null ? plantRenderer.sprite.bounds.size.y : 1f;
            float parentScaleY = transform.parent != null ? transform.parent.lossyScale.y : 1f;
            float size = spriteHeight > 0f ? targetHeight / (spriteHeight * parentScaleY) : targetHeight;
            transform.localScale = new Vector3(size, size, 1f);

            SpriteFactory.AddShadow(plantRenderer, 0.9f);

            game.RegisterPlantAt(cell);

            if (register) game.RegisterInteractable(this);
        }

        public override void Interact() {
            if (!IsWild) {
                game.SetMessage(Definition.displayName + " is part of your garden.");
                return;
            }

            game.CollectPlant(this);
        }

        public void RemoveFromWorld() {
            if (game != null) {
                game.UnregisterInteractable(this);
                game.UnregisterPlantAt(GridCell);
            }

            Destroy(gameObject);
        }

        private const float PlantScale = 2.2f;

        private float GetTargetHeight(PlantDefinition definition, Vector2Int cell, bool isWild) {
            float baseHeight;
            switch (definition.rarity) {
                case PlantRarity.Uncommon: baseHeight = 0.79f; break;
                case PlantRarity.Rare: baseHeight = 0.87f; break;
                case PlantRarity.Unique: baseHeight = 0.93f; break;
                default: baseHeight = 0.72f; break;
            }

            uint hash = 2166136261u;
            unchecked {
                for (int i = 0; i < definition.id.Length; i++) hash = (hash ^ definition.id[i]) * 16777619u;
                hash = (hash ^ (uint)cell.x) * 16777619u;
                hash = (hash ^ (uint)cell.y) * 16777619u;
            }

            float variation = (hash & 0x00ffffffu) / 16777215f;
            float sizeVariation = Mathf.Lerp(0.84f, 1.16f, variation);

            return baseHeight * sizeVariation * (isWild ? 1f : 1.04f) * PlantScale;
        }
    }
}