using System;
using Game.Rougelike.Entities;
using Game.Rougelike.UI;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Game.Rougelike.Subscenes
{
    public class RelicRewardTile : MonoBehaviour
    {
        [SerializeField] private Image _img;
        [SerializeField] private TextMeshProUGUI _name;
        [SerializeField] private TextMeshProUGUI _desc;

        [Header("Tags")] 
        [SerializeField] private Transform _tagListTF;
        [SerializeField] private RarityTag _tagTemplate;

        [Header("Frame")] [SerializeField] private Image _frame;
        [SerializeField] private Sprite _frameDefault;
        [SerializeField] private Sprite _frameActive;

        public event Action<RelicRewardTile> OnSelected = null;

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
            OnSelected?.Invoke(this);
        }

        private void Render()
        {
            StartCoroutine(Common.RenderRelic(_data.id, _img));
            _name.text = _data.LocaleDisplayData.name;
            _desc.text = _data.LocaleDisplayData.desc;
            var tag = Instantiate(_tagTemplate, _tagListTF);
            tag.gameObject.SetActive(true);
            tag.SetRarity(_data.rarity);
        }
        
    }
}