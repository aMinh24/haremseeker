using System;
using System.Threading.Tasks;
using Game.Rougelike.Entities;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace View.Scenes.Mobile_RoguelikeScenes.Subscenes
{
    public class Mobile_ShopPotionDetailModal : MonoBehaviour
    {
        [SerializeField] private Image _icon;
        [SerializeField] private TextMeshProUGUI _name;
        [SerializeField] private TextMeshProUGUI _desc;
        
        public Func<PotionData, Task<bool>> PurchaseFunc = null;
        private PotionData _data;
        public PotionData Data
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
            StartCoroutine(Common.RenderPotion(_data.id, _icon));
            _name.text = _data.LocaleDisplayData.name;
            _desc.text = _data.LocaleDisplayData.desc;
        }
        
        public void Exit()
        {
            ModalController.Instance?.CloseModal();
        }
    }
}