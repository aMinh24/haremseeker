using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class DebugMenu : MonoBehaviour
{
        [SerializeField] private Transform _menuTF;
        [SerializeField] private TextMeshProUGUI _toggler;
        [SerializeField] private bool _shown = false;
        [SerializeField] private string _defaultTogglerText = "Debug tools";

        private void Awake()
        {
                _menuTF.gameObject.SetActive(_shown);
                _toggler.text = _defaultTogglerText;
        }

        public void Toggle()
        {
                _shown = !_shown;
                _menuTF.gameObject.SetActive(_shown);
                _toggler.text = _shown ? "Close" : _defaultTogglerText;
        }
}