using System;
using NaughtyAttributes;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Game.Rougelike.Modals
{
    public class SelectionButton : MonoBehaviour
    {
        [SerializeField] private Button _btn;
        [SerializeField] private TextMeshProUGUI _title;
        [SerializeField] private TextMeshProUGUI _subtitle;

        [Button]
        private void SetRandomPrice()
        {
            SetText("Demo text", Common.random.Next(100, 10000).ToString());
        }

        public Action OnClick = null;
        
        public bool Interactable
        {
            set
            {
                _btn.interactable = value;
            }
        }

        private void Awake()
        {
            _btn = GetComponentInChildren<Button>();
        }

        public void SetText(string title = null, string subtitle = null, bool shouldHideNull = true)
        {
            if (title != null) _title.text = title;
            if (subtitle != null) _subtitle.text = subtitle;
            _title.gameObject.SetActive(title != null || !shouldHideNull);
            _subtitle.gameObject.SetActive(subtitle != null || !shouldHideNull);
        }

        public void Action()
        {
            OnClick?.Invoke();
        }
    }
}