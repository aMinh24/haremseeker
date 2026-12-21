using System;
using Game.Rougelike.Modals;
using Game.Rougelike.Subscenes;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Mobile.UI.Roguelike
{
    public class Mobile_RuneRewardTile : MonoBehaviour
    {
        [SerializeField] private RuneTile _card;
        [SerializeField] private ContentFitterRefresh _refresher;

        [Header("Shard 1")] [SerializeField] private Image _shard1Img;
        [SerializeField] private TextMeshProUGUI _shard1Name;
        [SerializeField] private TextMeshProUGUI _shard1Desc;
        [SerializeField] private RuneSkullCounter _shard1SkullCounter;

        [Header("Shard 2")] [SerializeField] private Image _shard2Img;
        [SerializeField] private TextMeshProUGUI _shard2Name;
        [SerializeField] private TextMeshProUGUI _shard2Desc;
        [SerializeField] private RuneSkullCounter _shard2SkullCounter;

        [Header("Frame")] [SerializeField] private Image _frame;
        [SerializeField] private Sprite _frameDefault;
        [SerializeField] private Sprite _frameActive;


        public  Action<Mobile_RuneRewardTile> OnSelected;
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

        public bool IsActive
        {
            set
            {
                _frame.sprite = value
                    ? _frameActive
                    : _frameDefault;
            }
        }

        private void Awake()
        {
        }

        private void Render()
        {
            _card.Data = _data;
            StartCoroutine(Common.RenderRuneAvatar(_data.unitShard.icon, _shard1Img));
            StartCoroutine(Common.RenderRuneAvatar(_data.terrainShard.icon, _shard2Img));
            _shard1Name.text = _data.unitShard.LocaleDisplayData.name;
            _shard2Name.text = _data.terrainShard.LocaleDisplayData.name;
            _shard1Desc.text = _data.unitShard.LocaleDisplayData.desc;
            _shard2Desc.text = _data.terrainShard.LocaleDisplayData.desc;
            _shard1SkullCounter.Count = _data.unitShard.star;
            _shard2SkullCounter.Count = _data.terrainShard.star;
            _refresher.RefreshContentFitters();
            
        }

        public void Select()
        {
            OnSelected?.Invoke(this);
        }
    }
}