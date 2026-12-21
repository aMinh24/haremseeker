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
                if (GameConfig.IsMe(_playerInfo.id))
                {
                    this._name.color = Color.white;
                }

                ValidateFlagUI(_playerInfo.rank);
                this._name.text = _playerInfo.name;
                this._rank.text = _playerInfo.rank.ToString();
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
                if (_playerInfo.unitIds == null) return;
                for (var index = 0; index < _playerInfo.unitIds.Count; index++)
                {
                    var avatar = _unitAvatars.ElementAtOrDefault(index);
                    if (avatar == null) continue;
                    avatar.unitId = _playerInfo.unitIds.ElementAt(index);
                }

                for (var index = _playerInfo.unitIds.Count; index < GameConfig.MAX_UNIT_SELECTION; index++)
                {
                    var avatar = _unitAvatars.ElementAtOrDefault(index);
                    if (avatar == null) continue;
                    avatar.Reset();
                }
            }

            private void ValidateFlagUI(int rank)
            {
                try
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

                    // Gán sprite tương ứng cho cả long flag và short flag
                    _flagLongTemplate.sprite = _longFlag[index];
                    _flagShortTemplate.sprite = _shortFlag[index];
                }
                catch (Exception e)
                {
                    _flagLongTemplate.sprite = _longFlag[6];
                    _flagShortTemplate.sprite = _shortFlag[6];
                    UnityEngine.Debug.LogException(e);
                }
            }
    }
}