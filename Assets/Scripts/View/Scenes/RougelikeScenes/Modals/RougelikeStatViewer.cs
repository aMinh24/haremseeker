using System;
using System.Collections.Generic;
using System.Linq;
using Game.Rougelike.Entities;
using UnityEngine;

namespace Game.Rougelike.Modals
{
    public class RougelikeStatViewer : MonoBehaviour
    {
        [SerializeField] private StatRow _rowTemplate;
        [SerializeField] private Transform _statsListTF;
        [SerializeField] private Transform _unitStatsListTF;
        [SerializeField] private Transform _queueFxsListTF;
        [SerializeField] private Transform _relicsListTF;
        [SerializeField] private Transform _potionsListTF;
        [SerializeField] private Transform _trapListTF;

        [Header("Available items")] 
        [SerializeField]
        private Transform _availableRelicsTF;
        [SerializeField]
        private Transform _availablePotionsTF;
        [SerializeField]
        private Transform _availableTrapsTF;

        private void Start()
        {
            RenderStats();
            RenderUnitStats();
            RenderQueueFxs();
            RenderTraps();
            RenderRelics();
            RenderPotions();
        }

        private void RenderStats()
        {
            Render(new Dictionary<string, string>()
            {
                {"Total floor passed", Common.gameConfig.Rougelike.PlayerData.leaderboardData.totalFloorPassed.ToString()},
                {"Total path enlightened", Common.gameConfig.Rougelike.PlayerData.leaderboardData.totalPathEnlightened.ToString()},
                {"Total battle won", Common.gameConfig.Rougelike.PlayerData.leaderboardData.totalBattleWon.ToString()},
                {"Total boss defeated", Common.gameConfig.Rougelike.PlayerData.leaderboardData.totalBossDefeated.ToString()},
                {"Total enemies defeated", Common.gameConfig.Rougelike.PlayerData.leaderboardData.totalEnemiesDefeated.ToString()},
                {"Total rune owned", Common.gameConfig.Rougelike.PlayerData.leaderboardData.totalRuneOwned.ToString()},
                {"Total rune removed", Common.gameConfig.Rougelike.PlayerData.runeRemovedCount.ToString()},
                {"Total relic owned", Common.gameConfig.Rougelike.PlayerData.leaderboardData.totalRelicOwned.ToString()},
                {"Total potion owned", Common.gameConfig.Rougelike.PlayerData.leaderboardData.totalPotionOwned.ToString()},
                {"Total times make 100HP dmg", Common.gameConfig.Rougelike.PlayerData.leaderboardData.totalTimesMake100hpDamage.ToString()},
                {"Total obol earned", Common.gameConfig.Rougelike.PlayerData.leaderboardData.totalObolEarned.ToString()},
                {"Total obol spent", Common.gameConfig.Rougelike.PlayerData.leaderboardData.totalObolSpent.ToString()},
                {"Total times win boss without losing any unit", Common.gameConfig.Rougelike.PlayerData.leaderboardData.totalTimesWinBossWithoutLosingAnyUnit.ToString()},
            }, _statsListTF);
        }

        private async void RenderUnitStats()
        {
            var unitStats = await Common.gameConfig.Rougelike.GetUnitsInitInfo(false);
            var unitStatRows = new Dictionary<string, string>();
            foreach (var unitStatData in unitStats)
            {
                var hpPercentage = Common.gameConfig.Rougelike.PlayerData.unitHps.GetValueOrDefault(unitStatData.id);
                unitStatRows.Add(unitStatData.id, $"current = {hpPercentage * 100}% | multiplier = {unitStatData.maxHpMultipler}");
            }

            Render(unitStatRows, _unitStatsListTF);
        }

        private async void RenderQueueFxs()
        {
            var queueFxs = new Dictionary<string, string>();
            foreach (var ingameFxData in await Common.gameConfig.Rougelike.GetQueueStatusFxInitData(false))
            {
                queueFxs.ForceAdd($"{(string.IsNullOrEmpty(ingameFxData.affectedByItemId) ? "" : $"({ingameFxData.affectedByItemId})")} {ingameFxData.statusFx.ToString()} ({(ingameFxData.applyOnAlly ? "ally" : "enemy")})", $"turn = {ingameFxData.turn} | value = {ingameFxData.value}");
            }
            
            Render(queueFxs, _queueFxsListTF);
        }

        private void RenderTraps()
        {
            var traps = new Dictionary<string, string>();
            foreach (var trapData in Common.gameConfig.Rougelike.PlayerData.applyingTraps)
            {
                traps.Add(trapData, null);
            }
            Render(traps, _trapListTF);

        }

        private void RenderRelics()
        {
            var relics = new Dictionary<string, string>();
            foreach (var (relicId, data) in Common.gameConfig.Rougelike.PlayerData.applyingRelics)
            {
                var relic = Common.RougelikeItemsData.Relics.FirstOrDefault(r => r.id == relicId);
                if (relic == null) continue;
                relics.Add(relic.name, data.turnLeft.ToString() + " | " + data.multiplier.ToString());
            }
            Render(relics, _relicsListTF);
        }
        
        private void RenderPotions()
        {
            var potions = new Dictionary<string, string>();
            for (var i=0; i< Common.gameConfig.Rougelike.PlayerData.ownedPotions.Count; i++)
            {
                var potionId = Common.gameConfig.Rougelike.PlayerData.ownedPotions[i];
                var potion = Common.RougelikeItemsData.Potions.FirstOrDefault(r => r.id == potionId);
                if (potion == null) continue;
                potions.Add(potion.name + $" (Slot {i+1})", "");
            }
            foreach (var (potionId, data) in Common.gameConfig.Rougelike.PlayerData.applyingPotions)
            {
                var potion = Common.RougelikeItemsData.Potions.FirstOrDefault(r => r.id == potionId);
                if (potion == null) continue;
                potions.Add("(Using) " + potion.name, data.turnLeft.ToString() + " | " + data.multiplier.ToString());
            }
            Render(potions, _potionsListTF);
        }

        private void Render(Dictionary<string, string> rowData, Transform listTF)
        {
            foreach (var (key, value) in rowData)
            {
                var row = Instantiate(_rowTemplate, listTF);
                row.gameObject.SetActive(true);
                row.SetStat(key, value);
            }
        }

        public void HandleOnTabChanged(int tabIndex = 0)
        {
            var sectionByTabIndex = new Dictionary<int, Transform>()
            {
                {0, _availableRelicsTF },
                {1, _availablePotionsTF },
                {2, _availableTrapsTF},
                
            };

            if (sectionByTabIndex.ContainsKey(tabIndex)) return;
            
            foreach (var value in sectionByTabIndex.Values)
            {
                value.gameObject.SetActive(false);
            }
            sectionByTabIndex[tabIndex].gameObject.SetActive(true);
        }

        public string GetRarityColor(RelicRarity rarity) 
        {
            switch (rarity)
            {
                case RelicRarity.Rare:
                {
                    return "orange";
                }
                case RelicRarity.Epic:
                {
                    return "purple";
                }
                default:
                {
                    return "white";
                }
            }
        }
        
        public string GetRarityColor(PotionRarity rarity) 
        {
            switch (rarity)
            {
                case PotionRarity.Rare:
                {
                    return "orange";
                }
                case PotionRarity.Epic:
                {
                    return "purple";
                }
                default:
                {
                    return "white";
                }
            }
        }
        
        public void RenderAvailableRelics()
        {
            var rows = new Dictionary<string, string>();
            foreach (var data in Common.RougelikeItemsData.Relics.Where(r => r.tag == DataTag.Available))
            {
                rows.Add($"({data.id})" + data.name, $"<color={GetRarityColor(data.rarity)}>{data.rarity.ToString()}</color>");
            }
            Render(rows, _availableRelicsTF);
        }
        
        public void RenderAvailableTraps()
        {
            var rows = new Dictionary<string, string>();
            foreach (var data in Common.RougelikeItemsData.Traps.Where(r => r.tag == DataTag.Available))
            {
                rows.Add($"({data.id})" + data.name, "");
            }
            Render(rows, _availableTrapsTF);
        }
        
        public void RenderAvailablePotions()
        {
            var rows = new Dictionary<string, string>();
            foreach (var data in Common.RougelikeItemsData.Potions.Where(r => r.tag == DataTag.Available))
            {
                rows.Add($"({data.id})" + data.name, $"<color={GetRarityColor(data.rarity)}>{data.rarity.ToString()}</color>");
            }
            Render(rows, _availablePotionsTF);
        }

        public void Exit()
        {
            ModalController.Instance?.CloseModal();
        }
        
    }
}