using System;
using Game.Rougelike.Entities;
using Game.Rougelike.Subscenes;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Mobile.UI.Roguelike
{
    public class Mobile_RelicBonusTile : MonoBehaviour
    {
        [SerializeField] private Image _img;
        [SerializeField] private TextMeshProUGUI _name;
        [SerializeField] private TextMeshProUGUI _desc;

        [Header("Frame")] [SerializeField] private Image _frame;
        [SerializeField] private Sprite _frameDefault;
        [SerializeField] private Sprite _frameActive;

        public  Action<Mobile_RelicBonusTile> OnSelected = null;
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