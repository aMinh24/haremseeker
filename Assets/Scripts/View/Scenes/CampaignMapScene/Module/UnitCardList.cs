using System;
using System.Collections.Generic;
using System.Linq;
using NaughtyAttributes;
using UnityEngine;

public class UnitCardList : MonoBehaviour
{
        [SerializeField] private GameObject UnitCardPrefab;

        private Action<UnitConfig, bool> _onCardChanged;
        public Action<UnitConfig, bool> OnCardChanged
        {
                set
                {
                        _onCardChanged = value;
                        _cards.ForEach(component => component.OnSelect = HandleOnCardSelect);
                }
        }
        private readonly List<UnitCard> _cards = new List<UnitCard>();
        [SerializeField, ReadOnly] private bool _canSelect = true;
        /// <summary>
        /// Prevent selecting if selecting cards is enough
        /// </summary>
        public bool CanSelect
        {
                get => _canSelect;
                set
                {
                        // Logger.ConditionalInfo("Arena list select mode", isTrue: value);
                        _canSelect = value;
                        _cards.FindDifference(
                                        _disabledCards,
                                        (c1, c2) => c1.UnitConfig.unitInfo.id == c2.UnitConfig.unitInfo.id)
                                .ForEach(component => component.CanSelect = value);
                }
        }

        [SerializeField, ReadOnly] private bool _isDisabled = false;
        [SerializeField, ReadOnly] private List<UnitCard> _disabledCards = new List<UnitCard>();
        /// <summary>
        /// Prevent select/deselect cards (for inactive cards)
        /// </summary>
        public bool IsDisabled
        {
                get => _isDisabled;
                set
                {
                        Logger.ConditionalInfo("Arena list disabled", isTrue: value);
                        _isDisabled = value;
                        _cards.FindDifference(
                                        _disabledCards, 
                                        (c1, c2) => c1.UnitConfig.unitInfo.id == c2.UnitConfig.unitInfo.id )
                                .ForEach(component => component.IsDisabled = value);
                }
        }
        [SerializeField, ReadOnly] public bool _isLocked = true;
        /// <summary>
        /// Prevent select/deselect cards (for active cards)
        /// </summary>
        public bool IsLocked {
                get => _isLocked;
                set {
                        Logger.ConditionalInfo("Arena list locked", isTrue: value);
                        _isLocked = value;
                        _cards.ForEach(component => component.IsLocked = value);

                }
        }
        public void RenderUnits(
                List<UnitConfig> selectedUnitConfigs = null, 
                List<UnitConfig> selectableUnitConfigs = null,
                List<UnitConfig> disabledUnitConfigs = null)
        {
                if (Application.isEditor && Common.gameConfig.AccountUnits?.Count < 1)
                {
                        selectableUnitConfigs ??= Common.gameConfig.Units;
                }else selectableUnitConfigs ??= Common.gameConfig.AccountUnits;
                selectedUnitConfigs ??= new List<UnitConfig>();
                
                foreach (var unitConfig in selectableUnitConfigs ?? new List<UnitConfig>())
                {
                        var item = Instantiate(UnitCardPrefab, transform);
                        var card = item.GetComponent<UnitCard>();
                        card.CanSelect = _canSelect;
                        card.IsDisabled = _isDisabled;
                        card.OnSelect = HandleOnCardSelect;
                        _cards.Add(card);

                        var isSelected = selectedUnitConfigs.Any(x => x.resource.Id == unitConfig.resource.Id);
                        item.SetActive(true);
                        card.Render(unitConfig, isSelected);
                        if (disabledUnitConfigs?.Any(u => u.unitInfo.id == unitConfig.unitInfo.id) ?? false)
                        {
                                card.IsDisabled = true;
                                card.CanSelect = false;
                                _disabledCards.Add(card);
                        }
                }
        }

        public void HandleOnCardSelect(UnitConfig unitConfig, bool isSelected)
        {
                Logger.ConditionalInfo($"{unitConfig.unitInfo.id} ({unitConfig.resource.Id}) selected", isTrue: isSelected);
                _onCardChanged?.Invoke(unitConfig, isSelected);
        }
        
        public void SelectUnits(List<UnitConfig> unitConfigs)
        {
                _cards.ForEach(component => component.Render(null));
                foreach (var config in unitConfigs)
                {
                        var selectedComponent =
                                _cards.FirstOrDefault(
                                        item => item.UnitConfig.unitInfo.id == config.unitInfo.id);
                        // Logger.Info("SelectUnits", $"{JsonUtility.ToJson(selectedComponent.unitConfig)}");
                        if (selectedComponent == null) continue;
                        selectedComponent.SetFrame(true);
                }
        }
}