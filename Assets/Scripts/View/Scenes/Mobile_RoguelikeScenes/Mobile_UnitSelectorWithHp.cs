using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using DG.Tweening;
using NaughtyAttributes;
using Newtonsoft.Json;
using UnityEngine;
using UnityEngine.Serialization;

namespace Mobile.UI.Roguelike
{
    public class Mobile_UnitSelectorWithHp : MonoBehaviour
    {
        [SerializeField] private Mobile_RoguelikeUnitTile _tileTemplate;
        [SerializeField] private Transform _tileContainerTf;
        [SerializeField] private GameObject _overlay;
        [SerializeField] private RectTransform _menuRtf;
        [SerializeField] private float _animateDurationInMs = 0.5f;

        [Header("Debug only!!!")] [SerializeField, ReadOnly]
        public bool CanSelect = true;

        [SerializeField, ReadOnly] private bool _isAnimating = false;
        [SerializeField, ReadOnly] private bool _isOpeningMenu = false;

        [FormerlySerializedAs("_originalX")] [SerializeField, ReadOnly]
        private float _xOrigin;

        private readonly List<Mobile_RoguelikeUnitTile> _tiles = new();

        private Action<UnitConfig, bool> _onSelectedUnitChanged;

        public Action<UnitConfig, bool> OnSelectedUnitChanged
        {
            set
            {
                _onSelectedUnitChanged = value;
                _tiles.ForEach(component => component.OnSelect = HandleOnUnitSelected);
            }
        }

        private void Awake()
        {
            _overlay.SetActive(false);
            _isAnimating = false;
            _isOpeningMenu = false;
            _xOrigin = _menuRtf.anchoredPosition.x;

        }

        public void Render(
            List<UnitConfig> selectedUnitConfigs = null,
            List<UnitConfig> selectableUnitConfigs = null,
            Dictionary<string, float> unitHps = null)
        {
            Logger.Info(JsonConvert.SerializeObject(unitHps));
            if (Common.gameConfig.AccountUnits?.Count < 1 && Application.isEditor)
            {
                selectableUnitConfigs ??= Common.gameConfig.Units;
            }
            else selectableUnitConfigs ??= Common.gameConfig.AccountUnits;

            selectedUnitConfigs ??= new List<UnitConfig>();
            var disabledUnitConfigs = new List<UnitConfig>();
            foreach (var (unitId, percentage) in unitHps)
            {
                var unitConfig = selectableUnitConfigs?.FirstOrDefault(u => u.unitInfo.id == unitId);
                if (unitConfig == null) continue;
                if (percentage <= 0) disabledUnitConfigs.Add(unitConfig);
            }

            foreach (var unitConfig in selectableUnitConfigs ?? new List<UnitConfig>())
            {
                var tile = Instantiate(_tileTemplate, _tileContainerTf);
                tile.gameObject.SetActive(true);
                tile.OnSelect = HandleOnUnitSelected;
                _tiles.Add(tile);

                var isSelected = selectedUnitConfigs.Any(x => x.resource.Id == unitConfig.resource.Id);
                tile.Render(unitConfig);
                tile.IsSelected = isSelected;
                tile.HP = unitHps.GetValueOrDefault(unitConfig.unitInfo.id);
            }
        }

        [Button]
        public void OpenMenu()
        {
            if (_isOpeningMenu) return;
            _isOpeningMenu = true;
            StartCoroutine(Animate(0, () => _overlay.SetActive(true)));
        }

        [Button]
        public void CloseMenu()
        {
            if (!_isOpeningMenu) return;
            _isOpeningMenu = false;
            StartCoroutine(Animate(_xOrigin, () => _overlay.SetActive(false)));
        }

        private IEnumerator Animate(float xEnd, Action onComplete = null)
        {
            if (_isAnimating) yield break;
            _isAnimating = true;

            var tween = _menuRtf.DOAnchorPosX(xEnd, _animateDurationInMs)
                .SetEase(Ease.OutQuad);

            yield return tween.WaitForCompletion();
            onComplete?.Invoke();
            _isAnimating = false;
        }

        public void HandleOnUnitSelected(Mobile_RoguelikeUnitTile tile, bool isSelected)
        {
            Logger.ConditionalInfo($"Is {tile.Data.unitInfo.id} ({tile.Data.resource?.Id}) selected?",
                isTrue: CanSelect && isSelected);
            if (!CanSelect && isSelected) return;
            if (tile.HP <= 0) return;
            _onSelectedUnitChanged?.Invoke(tile.Data, isSelected);
        }

        public void SelectUnits(List<UnitConfig> unitConfigs)
        {
            _tiles.ForEach(tile => tile.IsSelected = false);
            foreach (var config in unitConfigs)
            {
                var selectedTile =
                    _tiles.FirstOrDefault(
                        item => item.Data.unitInfo.id == config.unitInfo.id);
                // Logger.Info("SelectUnits", $"{JsonUtility.ToJson(selectedComponent.unitConfig)}");
                if (selectedTile == null) continue;
                if (selectedTile.HP <= 0) continue;
                selectedTile.IsSelected = true;
            }
        }
        
        public void SelectUnits(List<string> unitIds)
        {
            _tiles.ForEach(tile => tile.IsSelected = false);
            foreach (var id in unitIds)
            {
                var selectedTile =
                    _tiles.FirstOrDefault(
                        item => item.Data.unitInfo.id == id);
                // Logger.Info("SelectUnits", $"{JsonUtility.ToJson(selectedComponent.unitConfig)}");
                if (selectedTile == null) continue;
                if (selectedTile.HP <= 0) continue;
                selectedTile.IsSelected = true;
            }
        }
    }
}