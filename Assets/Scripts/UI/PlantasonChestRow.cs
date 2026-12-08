using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace UI {
    public class PlantasonChestRow : MonoBehaviour {
        [SerializeField] private TMP_Text label;
        [SerializeField] private Button oneButton;
        [SerializeField] private Button allButton;

        public void Bind(Action<bool> onMove) {
            oneButton.onClick.AddListener(() => onMove(false));
            allButton.onClick.AddListener(() => onMove(true));
        }

        public void Show(string text, bool canMove) {
            label.text = text;
            oneButton.gameObject.SetActive(canMove);
            allButton.gameObject.SetActive(canMove);
        }
    }
}