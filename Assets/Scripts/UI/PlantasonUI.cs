using Game;
using TMPro;
using UnityEngine;
using World;

namespace UI {
    public class PlantasonUI : MonoBehaviour {
        [Header("Main HUD")] [SerializeField] private TMP_Text titleText;
        [SerializeField] private TMP_Text biomeText;
        [SerializeField] private TMP_Text objectiveText;
        [SerializeField] private TMP_Text resonanceText;
        [SerializeField] private GameObject interactionPanel;
        [SerializeField] private TMP_Text interactionText;
        [SerializeField] private TMP_Text messageText;
        [SerializeField] private GameObject messagePanel;

        [Header("Hotbar")] [SerializeField] private PlantasonHotbarSlotView[] hotbarSlots;

        [Header("Debug")] [SerializeField] private GameObject debugPanel;
        [SerializeField] private TMP_Text debugText;

        private PlantasonGame game;

        public void Setup(PlantasonGame owner) {
            game = owner;
            if (titleText != null) titleText.text = "PLANTASON";
            if (hotbarSlots != null) {
                for (int i = 0; i < hotbarSlots.Length && i < PlantasonGame.HotbarSize; i++)
                    if (hotbarSlots[i] != null)
                        hotbarSlots[i].Bind(game, i);
            }

            RefreshHotbar();
            RefreshState();
        }

        private void Update() {
            if (game == null || game.Player == null) return;
            RefreshState();
            RefreshHotbar();
        }

        private void RefreshState() {
            if (biomeText != null) biomeText.text = game.GetBiomeName(game.Player.transform.position);
            if (objectiveText != null) objectiveText.text = game.GetObjective();
            if (resonanceText != null) resonanceText.text = game.ResonanceShards + " / 3";

            PlantasonInteractable nearest = game.GetNearestInteractable(game.Player.transform.position);
            bool showPrompt = nearest != null && !game.ChestMode;
            if (interactionPanel != null) interactionPanel.SetActive(showPrompt);
            if (interactionText != null) interactionText.text = showPrompt ? "[ E ] " + nearest.Prompt : string.Empty;

            bool showMessage = game.MessageTime > 0f && !string.IsNullOrEmpty(game.Message);
            if (messagePanel != null) messagePanel.SetActive(showMessage);
            if (messageText != null) messageText.text = game.Message;

            if (debugPanel != null) debugPanel.SetActive(game.DebugView);
            if (debugText != null) debugText.text = game.DebugSummary;
        }

        private void RefreshHotbar() {
            if (game == null || hotbarSlots == null) return;
            for (int i = 0; i < hotbarSlots.Length && i < PlantasonGame.HotbarSize; i++) {
                if (hotbarSlots[i] == null) continue;
                string id = game.GetHotbarPlantId(i);
                PlantDefinition definition = game.GetPlantDefinition(id);
                hotbarSlots[i].SetSlot(i, definition, game.GetSeedCount(id), i == game.SelectedHotbarSlot);
            }
        }
    }
}