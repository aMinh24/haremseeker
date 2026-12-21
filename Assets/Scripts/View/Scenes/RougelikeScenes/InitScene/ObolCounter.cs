using System;
using TMPro;
using UnityEngine;

namespace Game.Rougelike.UI
{
    public class ObolCounter : MonoBehaviour
    {
        [SerializeField] private TextMeshProUGUI _counter;

        private void Start()
        {
            // Get obol
            _counter.text = (Common.gameConfig.Rougelike.PlayerData?.obol ?? 0).ToString();
            Common.gameConfig.Rougelike.OnResourceChanged += HandleOnObolChanged;
        }

        private void HandleOnObolChanged()
        {
            _counter.text = Common.gameConfig.Rougelike.PlayerData.obol.ToString();
        }

        private void OnDestroy()
        {
            Common.gameConfig.Rougelike.OnResourceChanged -= HandleOnObolChanged;

        }
    }
}