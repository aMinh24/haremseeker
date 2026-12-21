using System;
using System.Threading.Tasks;
using Game.Rougelike.Subscenes;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace View.Scenes.Mobile_RoguelikeScenes.Subscenes
{
    public class Mobile_ShopRuneDetailModal : MonoBehaviour
    {
        [Header("Unit shard")]
        [SerializeField] private Image _icon1;
        [SerializeField] private RuneSkullCounter _skullCounter1;
        [SerializeField] private TextMeshProUGUI _name1;
        [SerializeField] private TextMeshProUGUI _desc1;
        [Header("Terrain shard")]
        [SerializeField] private Image _icon2;
        [SerializeField] private RuneSkullCounter _skullCounter2;
        [SerializeField] private TextMeshProUGUI _name2;
        [SerializeField] private TextMeshProUGUI _desc2;
        
        public Func<CardInfo, Task<bool>> PurchaseFunc = null;
        private CardInfo _data;
        public CardInfo Data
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
            StartCoroutine(Common.RenderRuneAvatar(_data.unitShard.icon, _icon1, (sprite) =>
            {
                _icon1.color = Color.white;
            }));
            StartCoroutine(Common.RenderRuneAvatar(_data.terrainShard.icon, _icon2, (sprite) => {
                _icon2.color = Color.white;
            }));
            _skullCounter1.Count = _data.unitShard.star;
            _skullCounter2.Count = _data.terrainShard.star;
            _name1.text = _data.unitShard.LocaleDisplayData.name;
            _name2.text = _data.terrainShard.LocaleDisplayData.name;
            _desc1.text = _data.unitShard.LocaleDisplayData.desc;
            _desc2.text = _data.terrainShard.LocaleDisplayData.desc;
        }


        public void Exit()
        {
            ModalController.Instance?.CloseModal();
        }
    }
}