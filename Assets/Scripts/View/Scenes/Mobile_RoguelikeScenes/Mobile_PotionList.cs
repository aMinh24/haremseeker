using System;
using System.Collections.Generic;
using System.Linq;
using Game.Rougelike;
using Game.Rougelike.Entities;
using Game.Rougelike.UI;
using UnityEngine;

namespace Mobile.UI.Roguelike
{
    public class Mobile_PotionList : MonoBehaviour
    {
        [SerializeField] private Mobile_PotionSlot _slotTemplate;
        [SerializeField] private Transform _slotWrapperTf;
        private List<Mobile_PotionSlot> items = new List<Mobile_PotionSlot>();
        private ContentFitterRefresh _refresher;

        public Action<PotionData> CustomCallbackOnViewDetail
        {
            set
            {
                foreach (var potionSlot in items)
                {
                    potionSlot.CustomCallbackOnViewDetail = value;
                }
            }
        }


        private void Start()
        {
            _refresher = GetComponentInChildren<ContentFitterRefresh>();
            _slotWrapperTf ??= transform;
            RenderSlots();
            Common.gameConfig.Rougelike.OnPotionChanged += HandleOnPotionChanged;
        }

        private void HandleOnPotionChanged()
        {
            Logger.Info("Potion changed, re-rendering");
            RenderSlots();
        }

        private void OnDestroy()
        {
            Common.gameConfig.Rougelike.OnPotionChanged -= HandleOnPotionChanged;
        }

        private void RenderSlots()
        {
            var potionIds = Common.gameConfig.Rougelike.PlayerData?.ownedPotions ?? new List<string>();

            for (var i = 0;
                 i < (Common.gameConfig.Rougelike.PlayerData?.maxPotionSlotCount ??
                      GameConfig.Roguelike.MAX_POTION);
                 i++)
            {
                var slot = items.ElementAtOrDefault(i);
                if (slot == null)
                {
                    slot = Instantiate(_slotTemplate, _slotWrapperTf);
                    items.Add(slot);
                }

                slot.gameObject.SetActive(true);
                slot.Data = RougelikeController.GetPotionData(potionIds.ElementAtOrDefault(i));
            }

            _refresher?.RefreshContentFitters();
        }
    }
}