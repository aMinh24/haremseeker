using System;
using System.Collections.Generic;
using System.Linq;
using Game.Tablet.Modals.Components;
using NaughtyAttributes;
using UnityEngine;

public class Tablet_RoguelikeUnitSelector : MonoBehaviour
{
           [SerializeField] private GameObject _cardTpl;
         [SerializeField] private Transform _cardContainer;
         [SerializeField] private ElementalSpriteRenderer _elementalSpriteRenderer;

        private Action<UnitConfig, bool> _onCardChanged;
        public Action<UnitConfig, bool> OnCardChanged
        {
                set
                {
                        _onCardChanged = value;
                        _cards.ForEach(component => component.OnSelect = HandleOnCardSelect);
                }
        }
        private readonly List<Tablet_RoguelikeUnitCard> _cards = new List<Tablet_RoguelikeUnitCard>();
        
        [SerializeField, ReadOnly] private bool _canSelect = true;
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
        [SerializeField, ReadOnly] private List<Tablet_RoguelikeUnitCard> _disabledCards = new List<Tablet_RoguelikeUnitCard>();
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

        private void Awake()
        {
                if (_elementalSpriteRenderer == null)
                {
                        _elementalSpriteRenderer = this.GetComponentInChildren<ElementalSpriteRenderer>();
                }
        }
        
        public void Render(
                List<UnitConfig> selectedUnitConfigs = null,
                List<UnitConfig> selectableUnitConfigs = null,
                Dictionary<string, float> unitHps = null)
        {
                selectedUnitConfigs ??= new List<UnitConfig>();
                var  disabledUnitConfigs = new List<UnitConfig>();

                if (Application.isEditor && Common.gameConfig.AccountUnits?.Count < 1)
                {
                        // Get all units in game config if selectableUnitConfigs is null and in debug mode
                        selectableUnitConfigs ??= Common.gameConfig.Units;
                }
                else
                {
                        // Get all units in account if selectableUnitConfigs is null
                        selectableUnitConfigs ??= Common.gameConfig.AccountUnits;
                }

                if (unitHps == null)
                {
                        Logger.Error("Unit HPs is null");
                        return;
                }
                foreach (var (unitId, percentage) in unitHps)
                {
                        var unitConfig = selectableUnitConfigs?.FirstOrDefault(u => u.unitInfo.id == unitId);
                        if (unitConfig == null) continue;
                        if (percentage <= 0) disabledUnitConfigs.Add(unitConfig);
                }

                foreach (var unitConfig in selectableUnitConfigs ?? new List<UnitConfig>())
                {
                        var item = Instantiate(_cardTpl, _cardContainer);
                        item.SetActive(true);
                        var card = item.GetComponent<Tablet_RoguelikeUnitCard>();
                        card.ElementalRenderer = _elementalSpriteRenderer;
                        card.CanSelect = _canSelect;
                        card.IsDisabled = _isDisabled;
                        card.OnSelect = HandleOnCardSelect;
                        _cards.Add(card);

                        var isSelected = selectedUnitConfigs.Any(x => x.resource.Id == unitConfig.resource.Id);
                        card.Render(unitConfig, isSelected);
                        if (disabledUnitConfigs?.Any(u => u.unitInfo.id == unitConfig.unitInfo.id) ?? false)
                        {
                                card.IsDisabled = true;
                                card.CanSelect = false;
                                _disabledCards.Add(card);
                        }
                        card.HP = unitHps.GetValueOrDefault(unitConfig.unitInfo.id);
                }
        }

        public void HandleOnCardSelect(UnitConfig unitConfig, bool isSelected)
        {
                Logger.ConditionalInfo($"{unitConfig.unitInfo.id} ({unitConfig.resource?.Id}) selected", isTrue: isSelected);
                _onCardChanged?.Invoke(unitConfig, isSelected);
        }
        
        public void SelectUnits(List<UnitConfig> unitConfigs)
        {
                // _cards.ForEach(component => component.Render(null));
                // foreach (var config in unitConfigs)
                // {
                //         var selectedComponent =
                //                 _cards.FirstOrDefault(
                //                         item => item.UnitConfig.unitInfo.id == config.unitInfo.id);
                //         // Logger.Info("SelectUnits", $"{JsonUtility.ToJson(selectedComponent.unitConfig)}");
                //         if (selectedComponent == null) continue;
                //         selectedComponent.SetFrame(true);
                // }
                
                // Deselect all cards but the selected ones
                foreach (var card in _cards)
                {
                        if (unitConfigs.Any(x => x.unitInfo.id == card.UnitConfig.unitInfo.id))
                        {
                                card.SetFrame(true);
                        }
                        else
                        {
                                card.SetFrame(false);
                        }
                }
        }
}