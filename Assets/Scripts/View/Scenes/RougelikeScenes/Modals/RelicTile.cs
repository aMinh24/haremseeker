using System;
using Game.Rougelike.Entities;
using TMPro;
using Unity.VisualScripting;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace Game.Rougelike.Modals
{
    public class RelicTile : MonoBehaviour
    {
        [Header("Frame")] [SerializeField] private Image _frame;
        [SerializeField] private Sprite _defaultFrame;
        [SerializeField] private Sprite _activeFrame;
        
        [Header("Icon")]
        [SerializeField] private Image _relicImg;
        [SerializeField] private Sprite _defaultImg;
        
        [SerializeField] private TextMeshProUGUI _relicName;

        private RelicData _data;
        public event Action<RelicData> OnSelect = null;
        public bool IsActive
        {
            set
            {
                _frame.sprite = value ? _activeFrame : _defaultFrame;
            }
        }

        public RelicData Data
        {
            get => _data;
            set
            {
                _data = value;
                Render();
            }
        }

        private void Render()
        {
            _relicName.text = _data.LocaleDisplayData.name;
            // render relic img;
            StartCoroutine(Common.RenderRelic(_data.id, _relicImg));
        }

        public void Select()
        {
            OnSelect?.Invoke(_data);
        }
    }
}