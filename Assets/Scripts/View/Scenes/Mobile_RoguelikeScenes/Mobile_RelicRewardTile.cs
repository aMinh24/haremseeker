using System;
using Game.Rougelike.Entities;
using Game.Rougelike.Subscenes;
using Game.Rougelike.UI;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Mobile.UI.Roguelike
{
    public class Mobile_RelicRewardTile : MonoBehaviour
    {
        [SerializeField] private Image _img;
        [SerializeField] private TextMeshProUGUI _name;
        [SerializeField] private TextMeshProUGUI _desc;

        [Header("Tag")] [SerializeField] private Transform _tagListTF;
        [SerializeField] private RarityTag _tag;

        [Header("Frame")] [SerializeField] private Image _frame;
        [SerializeField] private Sprite _frameDefault;
        [SerializeField] private Sprite _frameActive;

        public Action<Mobile_RelicRewardTile> OnSelected = null;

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

        public void Select()
        {
            Logger.Info("?");
            OnSelected?.Invoke(this);
        }

        private void Render()
        {
            StartCoroutine(Common.RenderRelic(_data.id, _img));
            _name.text = _data.LocaleDisplayData.name;
            _desc.text = _data.LocaleDisplayData.desc;
            // var tag = Instantiate(_tagTemplate, _tagListTF);
            // tag.gameObject.SetActive(true);
            _tag.SetRarity(_data.rarity);
        }
    }
}