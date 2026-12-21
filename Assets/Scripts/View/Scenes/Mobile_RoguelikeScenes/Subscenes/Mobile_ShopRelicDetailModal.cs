using System;
using System.Threading.Tasks;
using Game.Rougelike.Entities;
using Game.Rougelike.UI;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace View.Scenes.Mobile_RoguelikeScenes.Subscenes
{
    public class Mobile_ShopRelicDetailModal : MonoBehaviour
    {
        [SerializeField] private Image _icon;
        [SerializeField] private TextMeshProUGUI _name;
        [SerializeField] private TextMeshProUGUI _desc;
        [SerializeField] private RarityTag _tag;

        public Func<RelicData, Task<bool>> PurchaseFunc = null;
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

        public void Render()
        {
            StartCoroutine(Common.RenderRelic(_data.id, _icon));
            _name.text = _data.LocaleDisplayData.name;
            _tag.SetRarity(_data.rarity);
            _desc.text = _data.LocaleDisplayData.desc;
        }
        
        public void Exit()
        {
            ModalController.Instance?.CloseModal();
        }
    }
}