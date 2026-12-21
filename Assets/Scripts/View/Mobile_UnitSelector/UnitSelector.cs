using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using AYellowpaper.SerializedCollections;
using DG.Tweening;
using NaughtyAttributes;
using Unity.VisualScripting;
using UnityEngine;
using UnityEngine.Serialization;
using UnityEngine.UI;

namespace Mobile.UI
{
    [Serializable] 
    public class ImageStatus
    {
        public Image _interface;
        public Sprite _selected;
        public Sprite _notSelect;
    }
    public class UnitSelector : MonoBehaviour
    {
        [SerializeField] private SerializedDictionary<ElementType, ImageStatus> _buttonFilter = new SerializedDictionary<ElementType, ImageStatus>();
        [SerializeField] private ScrollRect _scroll;
        [SerializeField] private bool _noReverseSelected;
        [SerializeField] private UnitTile _tileTemplate;
        [SerializeField] private Transform _tileContainerTf;
        [SerializeField] private GameObject _overlay;
        [SerializeField] private RectTransform _menuRtf;
        [SerializeField] private float _animateDurationInMs = 0.5f;
        
        [Header("Debug only!!!")]
        [SerializeField, ReadOnly] public bool CanSelect = true;
        [SerializeField, ReadOnly] private bool _isAnimating = false;
        [SerializeField, ReadOnly] private bool _isOpeningMenu = false;
        [SerializeField] private int _maxUnitSelect = 3;
        [FormerlySerializedAs("_originalX")] [SerializeField, ReadOnly] private float _xOrigin;
        
        private readonly List<UnitTile> _tiles = new();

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
            List<UnitConfig> selectableUnitConfigs = null)
        {
            if (Common.gameConfig.AccountUnits?.Count < 1 && Application.isEditor)
            {
                selectableUnitConfigs ??= Common.gameConfig.Units;
            }else selectableUnitConfigs ??= Common.gameConfig.AccountUnits;
            selectedUnitConfigs ??= new List<UnitConfig>();

            /*
            selectableUnitConfigs ??= new List<UnitConfig>();
            selectableUnitConfigs.Add(Common.gameConfig.Units.First(u => u.unitInfo.id == "U-70"));
            selectableUnitConfigs.Add(Common.gameConfig.Units.First(u => u.unitInfo.id == "U-71"));
            selectableUnitConfigs.Add(Common.gameConfig.Units.First(u => u.unitInfo.id == "U-72"));
            
            selectableUnitConfigs.Add(Common.gameConfig.Units.First(u => u.unitInfo.id == "U-73"));
            
            selectableUnitConfigs.Add(Common.gameConfig.Units.First(u => u.unitInfo.id == "U-74"));
            selectableUnitConfigs.Add(Common.gameConfig.Units.First(u => u.unitInfo.id == "U-75"));
            selectableUnitConfigs.Add(Common.gameConfig.Units.First(u => u.unitInfo.id == "U-77"));
            selectableUnitConfigs.Add(Common.gameConfig.Units.First(u => u.unitInfo.id == "U-78"));
            selectableUnitConfigs.Add(Common.gameConfig.Units.First(u => u.unitInfo.id == "U-79"));
            selectableUnitConfigs.Add(Common.gameConfig.Units.First(u => u.unitInfo.id == "U-80"));
            selectableUnitConfigs.Add(Common.gameConfig.Units.First(u => u.unitInfo.id == "U-81"));
            selectableUnitConfigs.Add(Common.gameConfig.Units.First(u => u.unitInfo.id == "U-82"));
            selectableUnitConfigs.Add(Common.gameConfig.Units.First(u => u.unitInfo.id == "U-83"));
            selectableUnitConfigs.Add(Common.gameConfig.Units.First(u => u.unitInfo.id == "U-84"));
            selectableUnitConfigs.Add(Common.gameConfig.Units.First(u => u.unitInfo.id == "U-87"));
                
            
            selectableUnitConfigs.Add(Common.gameConfig.Units.First(u => u.unitInfo.id == "U-76"));
            selectableUnitConfigs.Add(Common.gameConfig.Units.First(u => u.unitInfo.id == "U-86"));
            selectableUnitConfigs.Add(Common.gameConfig.Units.First(u => u.unitInfo.id == "U-89"));
            selectableUnitConfigs.Add(Common.gameConfig.Units.First(u => u.unitInfo.id == "U-90"));
            selectableUnitConfigs.Add(Common.gameConfig.Units.First(u => u.unitInfo.id == "U-91"));*/
            
            foreach (var unitConfig in selectableUnitConfigs )
            {
                var tile = Instantiate(_tileTemplate, _tileContainerTf);
                tile.gameObject.SetActive(true);
                tile.OnSelect = HandleOnUnitSelected;
                _tiles.Add(tile);

                var isSelected = selectedUnitConfigs.Any(x => x.resource?.Id == unitConfig.resource?.Id);
                tile.Render(unitConfig);
                tile.IsSelected = isSelected;
            }
        }

        public void FilterUnit(int index)
        {
            _scroll.velocity = Vector2.zero;
            _scroll.verticalNormalizedPosition = 1;
            ElementType type = (ElementType)index;
            _buttonFilter[type]._interface.sprite =  _buttonFilter[type]._selected;
            foreach(var e in _buttonFilter)
            {
                if(e.Key == type) continue;
                e.Value._interface.sprite = e.Value._notSelect;
            }
            if(type == ElementType.None)
            {
                   foreach(var e in _tiles)
                    {
                        e.gameObject.SetActive(true);
                         if(e.IsSelected)
                         {
                            e.transform.SetAsFirstSibling();
                         }
                    }
            }
            else
            {
                 foreach(var e in _tiles)
                    {
                        if(e.Data.unitInfo.element == type)
                        {
                         e.gameObject.SetActive(true);
                         if(e.IsSelected)
                         {
                            e.transform.SetAsFirstSibling();
                         }
                        }
                        else
                        {
                            e.gameObject.SetActive(false);
                        }
                    }
            }
        }

        [Button]
        public void OpenMenu()
        {
            if (_isOpeningMenu) return;
            _isOpeningMenu = true;
            StartCoroutine(Animate(0, () => _overlay.SetActive(true)));
            DisableSelect();
            FilterUnit(0);
        }

        [Button]
        public void CloseMenu()
        {
            if (!_isOpeningMenu) return;
            _isOpeningMenu = false;
            StartCoroutine(Animate(_xOrigin, () => _overlay.SetActive(false)));
            if(!_noReverseSelected)
            {
            ReverseSelectUnit();
            }
        }

        public void ReverseSelectUnit(){
    if(_tiles.Where( e => e.IsSelected).Count() < 3)
            {
                foreach(var e in _tiles){
                    if(Common.gameConfig.Arena.PlayerData.arenaUnitIds.Contains(e.Data.unitInfo.id) && !e.IsSelected){
                        e.Select();
                    }
                }
            }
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
        
        public void HandleOnUnitSelected(UnitTile tile, bool isSelected)
        {
            Logger.ConditionalInfo($"Is {tile.Data.unitInfo.id} ({tile.Data.resource?.Id}) selected?", isTrue: CanSelect && isSelected);
            if(!isSelected) EnableSelect();
            if (!CanSelect && isSelected) {
                return;
            }
            _onSelectedUnitChanged?.Invoke(tile.Data, isSelected);
            tile.ShowBlack(false);
        }
        public void EnableSelect()
        {
            foreach(var e in _tiles)
                {
                   e.ShowBlack(false);
                }
        }
        public void DisableSelect(){
            if(_tiles.Where( e => e.IsSelected).Count() < _maxUnitSelect){
                EnableSelect();
            }
            else{
                foreach(var e in _tiles)
                {
                   if(e.IsSelected) continue;
                   e.ShowBlack(true);
                }
            }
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
                selectedTile.IsSelected = true;
            }
        }
    }
}