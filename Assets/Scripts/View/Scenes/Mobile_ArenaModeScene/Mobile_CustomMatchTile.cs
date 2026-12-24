using System;
using System.Collections.Generic;
using System.Linq;
using NaughtyAttributes;
using Newtonsoft.Json;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using HaremSeeker.Contracts;

namespace Mobile.UI
{
    public class Mobile_CustomMatchTile : MonoBehaviour
    {
        [SerializeField] private TextMeshProUGUI _name;
        [SerializeField] private TextMeshProUGUI _playerCount;
         [SerializeField] private TextMeshProUGUI _hostName;
        [SerializeField] private List<UnitAvatar> _unitAvatars;
        [SerializeField, ReadOnly] private bool _canSelect = true;
        [SerializeField, ReadOnly] private bool _isActive = true;
        [SerializeField, ReadOnly] private Button _btn;

        [Header("UI")] [SerializeField] private Image _bg;
        [SerializeField] private Sprite _bgActive;
        [SerializeField] private Sprite _bgDefault;
        [SerializeField] private GameObject _iconLocker;

        private RpcMatch _data;
        private Match _matchData;
        public Match MatchData => _matchData;
        public RpcMatch Data
        {
            get => _data;
            set
            {
                if (value == null) return;
                _data = value;
                Logger.Info(JsonConvert.SerializeObject(_data));
                Render();
            }
        }

        public Action<Match> OnSelect;
        private readonly Throttle _throttle = new(1);
        
        private void Awake()
        {
            _btn = GetComponentInChildren<Button>();
            _btn.interactable = _canSelect;
            Color color = _bg.color;
            color.a = transform.GetSiblingIndex() % 2 == 0 ? 0 : 1;
            _bg.color = color;
        }

        public bool CanSelect
        {
            get => _canSelect;
            set
            {
                _canSelect = value;
                if (_btn != null) _btn.interactable = _canSelect;
            }
        }
        
        public bool IsActive {
            get => _isActive;
            set {
                _isActive = value;
                ToggleTile();
            }
        }
        
        private void ToggleTile()
        {
            _bg.sprite = _isActive ? _bgActive : _bgDefault;
        }
        
        public void Select()
        {
            if (!CanSelect) return;
            _throttle.Run(() =>
            {
                OnSelect?.Invoke(_matchData); 
            });
        }

        public void Render()
        {
            _matchData = new Match(_data);
            _iconLocker.SetActive(_matchData.hasPassword);
            _name.text = LanguageKeys.ArenaMatchName.Text(new string[]{_matchData.matchName.Replace("'s match","")});
            _playerCount.text = _matchData.size.ToString();
            _hostName.text = _matchData.host.name;
            // Prevent my old match
            if (GameConfig.IsMe(_matchData.host.id))
            {
                CanSelect = false;
            }
            for (var i = 0; i < _matchData.host.arenaUnitIds.Count; i++)
            {
                var avatar = _unitAvatars.ElementAtOrDefault(i);
                if (avatar == null) break;
                avatar.unitId = _matchData.host.arenaUnitIds[i];
            }

            // startBattleBtn.onClick.AddListener(() =>
            // {
            //     if (arenaMatch.hasPassword)
            //     {
            //         ModalController.Instance.OpenModal(
            //             PasswordEnterModal,
            //             modal =>
            //             {
            //                 modal.GetComponent<JoinCustomMatchPasswordModalController>().onSubmit = (password) =>
            //                 {
            //                     return OnChallengePlayer?.Invoke(arenaMatch.matchId, arenaMatch.host, password);
            //                 };
            //             }
            //         );
            //     }
            //     else
            //     {
            //         OnChallengePlayer(arenaMatch.matchId, arenaMatch.host, null);
            //     }
            // });
        }
    }
}