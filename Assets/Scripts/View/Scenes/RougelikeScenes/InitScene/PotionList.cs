using System;
using System.Collections.Generic;
using System.Linq;
using Game.Constants;
using Game.Rougelike.Entities;
using NaughtyAttributes;
using Newtonsoft.Json;
using UnityEngine;

namespace Game.Rougelike.UI
{
    public class PotionList : MonoBehaviour
    {
        [SerializeField] private PotionSlot _slotTemplate;
        [SerializeField] private Transform _slotWrapperTf;
        private List<PotionSlot> _slots = new List<PotionSlot>();
        private ContentFitterRefresh _refresher;

        public Action<PotionData> CustomCallbackOnViewDetail
        {
            set
            {
                foreach (var potionSlot in _slots)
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
            var potionIds = Common.gameConfig.Rougelike.PlayerData?.ownedPotions ??  new List<string>();
            
            for (var i = 0; i < (Common.gameConfig.Rougelike.PlayerData?.maxPotionSlotCount ??
                                 GameConfig.Roguelike.MAX_POTION); i++)
            {
                var slot = _slots.ElementAtOrDefault(i);
                if (slot == null)
                {
                    slot = Instantiate(_slotTemplate, _slotWrapperTf);
                    _slots.Add(slot);
                }
                slot.gameObject.SetActive(true);
                slot.Data = RougelikeController.GetPotionData(potionIds.ElementAtOrDefault(i));
            }
            _refresher?.RefreshContentFitters();
        }
    }

}