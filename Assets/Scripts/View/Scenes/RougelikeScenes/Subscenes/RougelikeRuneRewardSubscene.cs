using System;
using System.Collections.Generic;
using System.Linq;
using Game.Constants;
using Game.Rougelike.Constants;
using Game.Rougelike.Entities;
using JetBrains.Annotations;
using Newtonsoft.Json;
using Unity.VisualScripting;
using UnityEngine;
using UnityEngine.UI;

namespace Game.Rougelike.Subscenes
{
    public class RougelikeRuneRewardSubscene : MonoBehaviour
    {
        enum BonusRewardType
        {
            Heal
        }

        public event Action OnClaimed = null;

        [SerializeField] private Transform _listTF;
        [SerializeField] private RuneRewardTile _runeRewardTileTemplate;
        [SerializeField] private RelicBonusTile _relicBonusTileTemplate;
        [SerializeField] private Button _btnClaim;
        [SerializeField] private GameObject _loader;

        private List<RuneRewardTile> tiles = new List<RuneRewardTile>();
        private List<RelicBonusTile> bonusTiles = new List<RelicBonusTile>();
        private CardInfo _selectedRune = null;
        private BonusRewardType? _actionType = null;
        private object _actionData = null;

        public async void Claim()
        {
            if (_selectedRune == null && _actionType == null) return;

            _btnClaim.interactable = false;
            if (_selectedRune != null)
            {
                // claim rougelike reward rune
                await Common.gameConfig.Rougelike.ClaimRune(_selectedRune.id);
            }
            else if (_actionType != null)
            {
                Logger.Info(JsonConvert.SerializeObject(_actionData));
                switch (_actionType)
                {
                    case BonusRewardType.Heal:
                    {
                        Common.gameConfig.Rougelike.HealAll(_actionData?.ToFloat() ?? 0, ActionItemType.Relic);
                        break;
                    }
                }
                await Common.gameConfig.Rougelike.SavePlayerData();
            }

            OnClaimed?.Invoke();
            _btnClaim.interactable = true;
        }

        private void HandleOnRuneSelected(RuneRewardTile selectedTile)
        {
            _actionType = null;
            // select rune
            _selectedRune = selectedTile.Data;
            foreach (var tile in bonusTiles)
            {
                tile.IsActive = false;
            }

            foreach (var tile in tiles)
            {
                tile.IsActive = selectedTile == tile;
            }
        }

        private void HandleOnBonusActionSelected(RelicBonusTile selectedTile, BonusRewardType? type)
        {
            _actionType = type;
            _selectedRune = null;
            foreach (var tile in tiles)
            {
                tile.IsActive = false;
            }
            foreach (var tile in bonusTiles)
            {
                tile.IsActive = selectedTile == tile;
            }

            Logger.Info("Special action tile selected!" , _actionType.ToString());
        }

        private void Awake()
        {
            _btnClaim.interactable = false;
        }

        private void Update()
        {
            _btnClaim.interactable = _selectedRune != null || _actionType != null;
        }

        public async void ShowAvailableRuneRewards(List<CardInfo> runes)
        {
            
            if (runes.Count < 1)
            {
                OnClaimed?.Invoke();
                return;
            }

            foreach (var r in runes)
            {
                var rewardTile = Instantiate(_runeRewardTileTemplate, _listTF);
                rewardTile.gameObject.SetActive(true);
                rewardTile.OnSelected += HandleOnRuneSelected;
                rewardTile.Data = r;
                tiles.Add(rewardTile);
            }

            var relic = Common.RougelikeItemsData.Relics.First(
                r => r.id == RougelikeRelics.PhilosophersStaff);
            var rr52 = await Common.gameConfig.Rougelike.ProcessRelic(relic,
                UsageType.OnTrigger);
            if (rr52.result)
            {
                var healingBonusTile = Instantiate(_relicBonusTileTemplate, _listTF);
                healingBonusTile.gameObject.SetActive(true);
                healingBonusTile.OnSelected += (selectedTile) =>
                {
                    _actionData = rr52.data;
                    HandleOnBonusActionSelected(selectedTile, BonusRewardType.Heal);
                };
                healingBonusTile.Data = relic;
                healingBonusTile.SetDesc("Recover all units HP.");
                bonusTiles.Add(healingBonusTile);
            }
        }
    }
}