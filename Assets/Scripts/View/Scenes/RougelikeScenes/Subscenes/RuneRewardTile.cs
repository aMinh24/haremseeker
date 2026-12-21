using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Game.Rougelike.Subscenes
{
    public class RuneRewardTile : MonoBehaviour
    {
        [SerializeField] private DraggableItem _card;

        [Header("Shard 1")] 
        [SerializeField] private Image _shard1Img;
        [SerializeField] private TextMeshProUGUI _shard1Name;
        [SerializeField] private RuneSkullCounter _shard1SkullCounter;
        
        [Header("Shard 2")] 
        [SerializeField] private Image _shard2Img;
        [SerializeField] private TextMeshProUGUI _shard2Name;
        [SerializeField] private RuneSkullCounter _shard2SkullCounter;
        
        [Header("Frame")] [SerializeField] private Image _frame;
        [SerializeField] private Sprite _frameDefault;
        [SerializeField] private Sprite _frameActive;


        public event Action<RuneRewardTile> OnSelected;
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
            _card.CanDrag = false;
        }

        private void Render()
        {
            _card.cardConfig = new CardConfig(_data);
            StartCoroutine(Common.RenderRuneAvatar(_data.unitShard.icon, _shard1Img));
            StartCoroutine(Common.RenderRuneAvatar(_data.terrainShard.icon, _shard2Img));
            _shard1Name.text = _data.unitShard.name;
            _shard2Name.text = _data.terrainShard.name;
            _shard1SkullCounter.Count = _data.unitShard.star;
            _shard2SkullCounter.Count = _data.terrainShard.star;
        }

        public void Select()
        {
            OnSelected?.Invoke(this);
        }
    }
}