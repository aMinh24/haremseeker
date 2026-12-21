using System;
using System.Collections.Generic;
using System.Linq;
using Game.Constants;
using Game.Rougelike.Constants;
using Game.Rougelike.Entities;
using Game.Rougelike.Subscenes;
using Newtonsoft.Json;
using UnityEngine;
using UnityEngine.UI;

namespace Mobile.UI.Roguelike.Subscenes
{
    public class Mobile_RoguelikeRuneRewardSelector : MonoBehaviour
    {
        enum BonusRewardType
        {
            Heal
        }

        public Action OnClaimed = null;

        [SerializeField] private Transform _listTF;
        [SerializeField] private Mobile_RuneRewardTile _runeRewardTileTemplate;
        [SerializeField] private Mobile_RelicBonusTile _relicBonusTileTemplate;
        [SerializeField] private Button _btnClaim;
        [SerializeField] private GameObject _loader;

        private List<Mobile_RuneRewardTile> tiles = new List<Mobile_RuneRewardTile>();
        private List<Mobile_RelicBonusTile> bonusTiles = new List<Mobile_RelicBonusTile>();
        private CardInfo _selectedRune = null;
        private BonusRewardType? _actionType = null;
        private object _actionData = null;
        private bool _isClaiming = false;

        private Throttle _throttle = new(1);

        public void Claim()
        {
            _throttle.Run( async () =>
            {
                if (_isClaiming) return;
                Logger.Info("Selected rune", JsonConvert.SerializeObject(_selectedRune));
                Logger.Info("Selected action type", _actionType.ToString());
                
                if (_selectedRune == null && _actionType == null) return;
                _isClaiming = true;

                if (_btnClaim != null) _btnClaim.interactable = false;
                if (Common.gameConfig?.Rougelike != null)
                {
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
                }

                Logger.Info("2");
                OnClaimed?.Invoke();
                _isClaiming = false;
                if (_btnClaim != null) _btnClaim.interactable = true;
            });
        }

        private void HandleOnRuneSelected(Mobile_RuneRewardTile selectedTile)
        {
            Logger.Info("Rune selected", selectedTile.Data.id);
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

        private void HandleOnBonusActionSelected(Mobile_RelicBonusTile selectedTile, BonusRewardType? type)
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
                rewardTile.OnSelected = HandleOnRuneSelected;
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
                healingBonusTile.OnSelected = (selectedTile) =>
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