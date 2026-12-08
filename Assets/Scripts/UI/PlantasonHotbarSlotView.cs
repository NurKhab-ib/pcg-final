using Game;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using World;
using World.Gen;

namespace UI {
    public class PlantasonHotbarSlotView : MonoBehaviour {
        [SerializeField] private Image icon;
        [SerializeField] private Image selectionFrame;
        [SerializeField] private TMP_Text nameLabel;
        [SerializeField] private TMP_Text countLabel;
        [SerializeField] private GameObject emptyMark;

        private PlantasonGame game;
        private int slotIndex;

        public void Bind(PlantasonGame owner, int index) {
            game = owner;
            slotIndex = index;
        }

        private void SelectSlot() {
            if (game != null) game.SelectHotbarSlot(slotIndex);
        }

        public void SetSlot(int slot, PlantDefinition definition, int count, bool selected) {
            if (selectionFrame) {
                selectionFrame.enabled = selected;
            }

            bool hasPlant = definition != null;

            if (emptyMark) {
                emptyMark.SetActive(!hasPlant);
            }

            if (nameLabel) {
                nameLabel.text = hasPlant && selected ? definition.displayName : string.Empty;
            }

            if (countLabel) {
                countLabel.text = hasPlant ? "" + count : string.Empty;
            }

            if (icon) {
                icon.preserveAspect = true;
                icon.enabled = hasPlant;
                icon.sprite = hasPlant
                    ? (definition.sprite != null ? definition.sprite : SpriteFactory.ForCategory(definition.category))
                    : null;
                // icon.color = hasPlant ? definition.color : Color.white;
                icon.color = hasPlant && !definition.sprite ? definition.color : Color.white;
            }

            if (nameLabel) {
                nameLabel.alpha = hasPlant && count <= 0 ? 0.45f : 1f;
            }
        }
    }
}