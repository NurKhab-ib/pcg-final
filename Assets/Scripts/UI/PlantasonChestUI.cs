using System.Collections.Generic;
using Game;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using World;

namespace UI {
    public class PlantasonChestUI : MonoBehaviour {
        [SerializeField] private PlantasonGame game;
        [SerializeField] private GameObject panel;
        [SerializeField] private PlantasonChestRow[] hotbarRows;
        [SerializeField] private PlantasonChestRow[] chestRows;
        [SerializeField] private TMP_Text emptyText;
        [SerializeField] private Button storeAllButton;
        [SerializeField] private Button takeAllButton;
        [SerializeField] private Button closeButton;

        private string[] chestIds;

        private void Awake() {
            chestIds = new string[chestRows.Length];

            for (int i = 0; i < hotbarRows.Length; i++) {
                int slot = i; // a copy for the lambda
                hotbarRows[i].Bind(all => game.StoreSlot(slot, all));
            }

            for (int i = 0; i < chestRows.Length; i++) {
                int row = i;
                chestRows[i].Bind(all => game.TakeFromChest(chestIds[row], all));
            }

            storeAllButton.onClick.AddListener(() => game.StoreEverything());
            takeAllButton.onClick.AddListener(() => game.TakeEverything());
            closeButton.onClick.AddListener(() => game.ExitChestMode());
            panel.SetActive(false);
        }

        private void Update() {
            if (panel.activeSelf != game.ChestMode) panel.SetActive(game.ChestMode);
            if (!game.ChestMode) return;

            RefreshHotbar();
            RefreshChest();
        }

        private void RefreshHotbar() {
            for (int i = 0; i < hotbarRows.Length && i < PlantasonGame.HotbarSize; i++) {
                string id = game.GetHotbarPlantId(i);
                PlantDefinition definition = game.GetDefinition(id);
                string text = definition == null
                    ? (i + 1) + ". -"
                    : (i + 1) + ". " + definition.displayName + " x" + game.GetSeedCount(id);
                hotbarRows[i].Show(text, definition != null);
            }
        }

        private void RefreshChest() {
            List<PlantasonSeedEntry> entries = game.GetChestEntries();
            emptyText.gameObject.SetActive(entries.Count == 0);

            for (int i = 0; i < chestRows.Length; i++) {
                bool used = i < entries.Count;
                chestRows[i].gameObject.SetActive(used);
                if (!used) continue;

                chestIds[i] = entries[i].id;
                chestRows[i].Show(game.GetDefinition(entries[i].id).displayName + " x" + entries[i].count, true);
            }
        }
    }
}