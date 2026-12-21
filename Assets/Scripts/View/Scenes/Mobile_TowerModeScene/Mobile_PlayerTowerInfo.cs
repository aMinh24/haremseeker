using System;
using System.Collections.Generic;
using System.Linq;
using NaughtyAttributes;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Mobile.UI
{
    public class Mobile_PlayerTowerInfo : MonoBehaviour
    {
            [SerializeField] private TextMeshProUGUI _name;
            [SerializeField] private TextMeshProUGUI _rank;
            [SerializeField] private List<UnitAvatar> _unitAvatars;
            [SerializeField, ReadOnly] private bool _canSelect = true;
            [SerializeField, ReadOnly] private Button _btn;
            [SerializeField] private Button fightBtn;
            [Header("UI")] 
            [SerializeField] private Image _bg;
            [SerializeField] private Sprite _bgActive;
            [SerializeField] private Sprite _bgDefault;
            [SerializeField, ReadOnly] public bool ShouldShowBg;

            public bool IsMyTile;


            [SerializeField] private Image _flagLongTemplate;
            [SerializeField] private Image _flagShortTemplate;
            [SerializeField] private List<Sprite> _longFlag = new List<Sprite>();
            [SerializeField] private List<Sprite> _shortFlag=new List<Sprite>();
            
            
            public Action<PlayerTowerModeData> OnSelectForBattle;
            private PlayerTowerModeData _playerInfo;
            private bool _isActive = false;
            private readonly Throttle _throttle = new(1);

            private void Awake()
            {
                _btn = GetComponentInChildren<Button>();
                if (_btn != null) _btn.interactable = _canSelect;
            }

            public bool CanSelect
            {
                get => _canSelect;
                set
                {
                    _canSelect = value;
                    if (_btn != null) _btn.interactable = false;
                }
            }
        
            public bool IsActive {
                get => _isActive;
                set {
                    _isActive = value;
                    ToggleTile();
                }
            }
        
            public PlayerTowerModeData PlayerInfo
            {
                get => _playerInfo;
                set
                {
                    _playerInfo = value;
                    Render();
                    // Render player current info
                    if (!IsMyTile) ToggleTile(); 
                  
                }
            }
        
            private void ToggleTile()
            {
                if (_isActive)
                {
                    _bg.color = Color.white;
                }
                else
                {
                    var color = Color.white;
                    if (!ShouldShowBg) color.a = 0;
                    _bg.color = color;
                }
              //  _bg.sprite = _isActive ? _bgActive : _bgDefault;
            }

            public void toggleButtonFight(bool value)
            {
                if (!value && fightBtn != null)
                {
                    fightBtn.interactable = false;
                }
            }
            private void Render()
            {
                if (_playerInfo == null) return;
                if (_name != null && GameConfig.IsMe(_playerInfo.id))
                {
                    this._name.color = Color.white;
                }

                ValidateFlagUI(_playerInfo.rank);
                if (_name != null) this._name.text = _playerInfo.name;
                if (_rank != null) this._rank.text = _playerInfo.rank.ToString();
                RefreshSelectedUnits();
            }
            public void Select()
            {
                if (!CanSelect) return;
                _throttle.Run(() =>
                {
                    OnSelectForBattle?.Invoke(_playerInfo); 
                });
            }
            
            private void RefreshSelectedUnits()
            {
                if (_playerInfo == null || _unitAvatars == null) return;
                var count = Game.TowerMode.TowerController.GetAvatarUnitCount(_playerInfo);
                for (var index = 0; index < count; index++)
                {
                    var avatar = _unitAvatars.ElementAtOrDefault(index);
                    if (avatar == null) continue;
                    var catalogId = Game.TowerMode.TowerController.ResolveCatalogUnitId(_playerInfo, index);
                    if (!string.IsNullOrEmpty(catalogId))
                    {
                        avatar.unitId = catalogId;
                    }
                    else
                    {
                        avatar.Reset();
                    }
                }

                for (var index = count; index < GameConfig.MAX_UNIT_SELECTION; index++)
                {
                    var avatar = _unitAvatars.ElementAtOrDefault(index);
                    if (avatar == null) continue;
                    avatar.Reset();
                }
            }

            private void ValidateFlagUI(int rank)
            {
                int index = rank switch
                {
                    1 => 0,
                    2 => 1,
                    >= 3 and <= 5 => 2,
                    >= 6 and <= 10 => 3,
                    >= 11 and <= 20 => 4,
                    >= 21 and <= 50 => 5,
                    >= 51 => 6,
                    _ => 6, // Default case
                };

                if (_flagLongTemplate != null && _longFlag != null && _longFlag.Count > 0)
                {
                    _flagLongTemplate.sprite = _longFlag[Math.Clamp(index, 0, _longFlag.Count - 1)];
                }
                if (_flagShortTemplate != null && _shortFlag != null && _shortFlag.Count > 0)
                {
                    _flagShortTemplate.sprite = _shortFlag[Math.Clamp(index, 0, _shortFlag.Count - 1)];
                }
            }
    }
}