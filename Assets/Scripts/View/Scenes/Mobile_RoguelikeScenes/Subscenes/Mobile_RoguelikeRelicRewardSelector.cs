using System;
using System.Collections.Generic;
using Game.Rougelike.Entities;
using Game.Rougelike.Subscenes;
using UnityEngine;
using UnityEngine.UI;

namespace Mobile.UI.Roguelike.Subscenes
{
    public class Mobile_RoguelikeRelicRewardSelector : MonoBehaviour
    {
        public  Action OnClaimed = null;

        [SerializeField] private Transform _listTF;
        [SerializeField] private Mobile_RelicRewardTile _relicRewardTileTemplate;
        [SerializeField] private Button _btnClaim;
        [SerializeField] private GameObject _loader;

        private List<Mobile_RelicRewardTile> tiles = new List<Mobile_RelicRewardTile>();
        private RelicData _selectedRelic = null;
        private bool _isClaiming = false;

        private Throttle _throttle = new(1);

        public void Claim()
        {
            _throttle.Run(async () =>
            {
                if (_isClaiming || _selectedRelic == null) return;
                _isClaiming = true;

                if (_btnClaim != null) _btnClaim.interactable = false;
                // claim rougelike reward relic
                if (Common.gameConfig?.Rougelike != null)
                {
                    await Common.gameConfig.Rougelike.ClaimRelic(_selectedRelic.id);
                }
                OnClaimed?.Invoke();

                _isClaiming = false;
                if (_btnClaim != null) _btnClaim.interactable = true;
            });
        }

        private void Awake()
        {
            _btnClaim.interactable = false;
        }

        private void Update()
        {
            _btnClaim.interactable = _selectedRelic != null;
        }

        private void HandleOnRelicSelected(Mobile_RelicRewardTile selectedTile)
        {
            Logger.Info("Relic selected", selectedTile.Data.id);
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


            if (relics.Count < 1)
            {
                OnClaimed?.Invoke();
                return;
            }

            foreach (var r in relics)
            {
                var rewardTile = Instantiate(_relicRewardTileTemplate, _listTF);
                rewardTile.gameObject.SetActive(true);
                Logger.Info("????");
                rewardTile.OnSelected = HandleOnRelicSelected;
                rewardTile.Data = r;

                tiles.Add(rewardTile);
            }
        }
    }
}