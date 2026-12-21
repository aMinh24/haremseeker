using System;
using System.Collections.Generic;
using Game.Constants;
using Game.Rougelike.Entities;
using UnityEngine;
using UnityEngine.UI;

namespace Game.Rougelike.Subscenes
{
    public class RougelikeRelicRewardSubscene : MonoBehaviour
    {
        public event Action OnClaimed = null;

        [SerializeField] private Transform _listTF;
        [SerializeField] private RelicRewardTile _relicRewardTileTemplate;
        [SerializeField] private Button _btnClaim;
        [SerializeField] private GameObject _loader;

        private List<RelicRewardTile> tiles = new List<RelicRewardTile>();
        private RelicData _selectedRelic = null;
        
        public async void Claim()
        {
            if (_selectedRelic == null) return;

            _btnClaim.interactable = false;
            // claim rougelike reward relic
            await Common.gameConfig.Rougelike.ClaimRelic(_selectedRelic.id);
            OnClaimed?.Invoke();
            
            _btnClaim.interactable = true;
        }

        private void Awake()
        {
            _btnClaim.interactable = false;
        }

        private void Update()
        {
            _btnClaim.interactable = _selectedRelic != null;
        }

        private void HandleOnRelicSelected(RelicRewardTile selectedTile)
        {
            // select relic
            _selectedRelic = selectedTile.Data;
            foreach (var tile in tiles)
            {
                tile.IsActive = selectedTile == tile;
            }
        }

        public void ShowAvailableRelicRewards(List<RelicData> relics)
        {
            // Chọn 1 trong 3 Relic được generate ngẫu nhiên (không trùng với Relic mà người chơi đã sở hữu),
            // với điều kiện là độ hiếm của Relic là Common. 
            // render relics
            // Common 70%
            // Rare 25%
            // Epic 5%
            
          
            if (relics.Count < 1) {
                OnClaimed?.Invoke();
                return;
            }
            foreach (var r in relics)
            {
                var rewardTile = Instantiate(_relicRewardTileTemplate, _listTF);
                rewardTile.gameObject.SetActive(true);
                rewardTile.OnSelected += HandleOnRelicSelected;
                rewardTile.Data = r;
                
                tiles.Add(rewardTile);
            }
        }
    }
}