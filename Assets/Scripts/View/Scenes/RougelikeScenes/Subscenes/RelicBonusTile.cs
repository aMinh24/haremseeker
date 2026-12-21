using System;
using Game.Rougelike.Entities;
using Newtonsoft.Json;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Game.Rougelike.Subscenes
{
    public class RelicBonusTile : MonoBehaviour
    {
        [SerializeField] private Image _img;
        [SerializeField] private TextMeshProUGUI _name;
        [SerializeField] private TextMeshProUGUI _desc;
        
        [Header("Frame")] [SerializeField] private Image _frame;
        [SerializeField] private Sprite _frameDefault;
        [SerializeField] private Sprite _frameActive;
        
        public event Action<RelicBonusTile> OnSelected = null;
        private RelicData _data;
        public RelicData Data
        {
            get => _data;
            set
            {
                _data = value;
                Render();
            }
        }
        public bool IsActive
        {
            set
            {
                _frame.sprite = value
                    ? _frameActive
                    : _frameDefault;
            }
        }
        
        private void Render()
        {
            StartCoroutine(Common.RenderRelic(_data.id, _img));
            _name.text = _data.LocaleDisplayData.name;
        }

        public void SetDesc(string text)
        {
            _desc.text = text;
        }
        
        public void Select()
        {
            OnSelected?.Invoke(this);
        }
    }
}