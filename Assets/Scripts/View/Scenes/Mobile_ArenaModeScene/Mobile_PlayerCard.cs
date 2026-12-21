using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using NaughtyAttributes;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Mobile.UI
{
    public class Mobile_PlayerCard : MonoBehaviour
    { 
        [SerializeField] private Button _btnRemove;
        [SerializeField, ReadOnly] private bool _isHost = false;
        [SerializeField, ReadOnly] private bool _isReady = false;
        
        [Header("Avatar")]
        [SerializeField] private TextMeshProUGUI _username;
        [SerializeField] private ContentFitterRefresh _nameSizeRefresher;
        [SerializeField] private Image _iconReady;
        [SerializeField] private Sprite _spriteReady;
        [SerializeField] private Sprite _spriteNotReady;
        // [SerializeField] private Image _avatar;
        // [SerializeField] private Sprite _defaultAvatar;
        [SerializeField] private PlayerAvatarLevel _playerAvatar;

        [Header("Stat")]
        [SerializeField] private TextMeshProUGUI _winCount;
        [SerializeField] private TextMeshProUGUI _lossCount;
        [SerializeField] private TextMeshProUGUI _winStreakCount;

        [Header("Unit set")]
        [SerializeField] private List<UnitAvatar> _unitAvatars;
        [SerializeField] private List<TextMeshProUGUI> _unitStat;
        [SerializeField] private List<ContentFitterRefresh> _refresh;
        private Challenger _playerData = null;
        public bool HasPlayerData => _playerData != null;
        private const int UNIT_SET_COUNT = 3;

        public Action<string,UnitAvatar> OnTrySelectUnit = null;


        private bool _finish;
        private void Start()
        {
            _nameSizeRefresher.RefreshContentFitters();
        
        }
      
   
  private IEnumerator Delay(Action callback){
yield return new WaitForEndOfFrame();
    callback.Invoke();
  }
   private void OnEnable() {
    StartCoroutine(Delay(() => {
 foreach(var e in _refresh){
        e.RefreshContentFitters();
    }
    }));
   
   }

        private void Update()
        {
            // Setting ready icon by state
            if (!HasPlayerData) return;
            if (_isHost) return;
            if (!ArenaController.IsInCustomMatch) return;
            if (_isReady != Common.gameConfig.Arena.CurrentCustomMatch.HasAllPlayersReady)
            {
                _isReady = Common.gameConfig.Arena.CurrentCustomMatch.HasAllPlayersReady;
                _iconReady.sprite = _isReady ? _spriteReady : _spriteNotReady;
            }
        }

        public void SetData(Challenger challengerData, bool isHost = false, bool canRemove = false)
        {
            _isHost = isHost;
            if (challengerData == null)
            {
                ClearData();
                return;
            }
            _playerData = challengerData;
            StartCoroutine(Delay(() => {
            _username.text = challengerData.name;
            _nameSizeRefresher.RefreshContentFitters();
        }));
            if (_iconReady != null) _iconReady.gameObject.SetActive(!_isHost);
            if (_btnRemove != null){
            if(Common.gameConfig.PlayingMode != null)
            {
            _btnRemove.gameObject.SetActive(Common.gameConfig.PlayingMode == Game.GameMode.Host);
            } else{
            _btnRemove.gameObject.SetActive(canRemove);
            }
            }
            _winCount.text = challengerData.winCount.ToString();
            _lossCount.text = challengerData.lossCount.ToString();
            _winStreakCount.text = challengerData.streakCount.ToString();
            if(GameConfig.IsMe(challengerData.id)){
                _playerAvatar.level = Common.gameConfig?.Owner.wallet.level ?? 0;
            }else{
              _playerAvatar.level = challengerData.wallet?.level ?? 99;
            }
            _playerAvatar.playerAvatar.RenderAvatar(challengerData.avatarGame,challengerData.avatarFrame);
            RenderUnitSetImages(skulls: challengerData.arenaUnitSkull);

            _nameSizeRefresher.RefreshContentFitters();
           _finish = true;
        }
        public void RenderUnitSetImages(List<string> unitIds = null, List<string> skulls = null)
        {
           unitIds = unitIds ?? _playerData.arenaUnitIds;
    for (var i = 0; i < UNIT_SET_COUNT; i++)
    {
        var id = unitIds?.ElementAtOrDefault(i);
        _unitAvatars[i].unitId = id;
    }
            if(skulls != null){
                for(int i = 0 ; i < skulls.Count; i++)
                {
                    _unitStat[i].text = skulls[i];
                }
                    StartCoroutine(Delay(() => {
 foreach(var e in _refresh){
        e.RefreshContentFitters();
    }
    }));
            }
        }

        public void ClearData()
        {
            _finish = false;
            if (_iconReady != null) _iconReady.gameObject.SetActive(false);
            _username.text = "";
           

            // _avatar.sprite = _defaultAvatar;

            _winCount.text = "0";
            _lossCount.text = "0";
            _winStreakCount.text = "0";


            foreach (var avatar in _unitAvatars)
            {
                avatar.Reset();
            }
            _nameSizeRefresher.RefreshContentFitters();
        }

        public void TrySelectUnit(UnitAvatar unit)
        {
            if (_playerData == null) return;
            OnTrySelectUnit?.Invoke(_playerData.id, unit);
        }
    }
}