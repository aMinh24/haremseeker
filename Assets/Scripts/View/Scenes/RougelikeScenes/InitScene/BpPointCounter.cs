using System;
using TMPro;
using UnityEngine;

namespace Game.Rougelike.UI
{
    public class BpPointCounter : MonoBehaviour
    {
        [SerializeField] private TextMeshProUGUI _counter;

        private void Start()
        {
            // TODO (@Tung): Get bp point
            _counter.text = 0.ToString();
        }
    }
}