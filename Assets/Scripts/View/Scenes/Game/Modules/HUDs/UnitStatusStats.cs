using System;
using TMPro;
using UnityEngine;

namespace Game
{
    public class UnitStatusStats : MonoBehaviour
    {
        [SerializeField] private Canvas _canvas;
        [SerializeField] private TextMeshProUGUI _turnCounter;
        [SerializeField] private TextMeshProUGUI _valueCounter;

        private void Start()
        {
            _canvas.gameObject.SetActive(true);
            _canvas.overrideSorting = true;
            _canvas.sortingLayerName = "HID";
        }

        public void RefreshStats(int turn = -1, int value = -1)
        {
            _turnCounter.gameObject.SetActive(turn != 0);
            _valueCounter.gameObject.SetActive(value != 0);
            _turnCounter.text = turn == -1 ? "\u221e" : turn.ToString();
            _valueCounter.text = value == -1 ? "\u221e" : value.ToString();
        }
    }
}