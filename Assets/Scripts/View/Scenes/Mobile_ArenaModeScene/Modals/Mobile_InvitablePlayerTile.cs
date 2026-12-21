using System;
using NaughtyAttributes;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Mobile.UI.Modals
{
    public class Mobile_InvitablePlayerTile : MonoBehaviour
    {
        // [SerializeField] private Image _avatar;
        [SerializeField] private TextMeshProUGUI _playerName;
        [SerializeField] private PlayerAvatar _playerAvatar;
        
        [Header("Status")] [SerializeField] private Image _iconStatus;
        [SerializeField] private TextMeshProUGUI _playerStatus;
        [SerializeField] private Sprite _iconStatusOffline;
        [SerializeField] private Sprite _iconStatusOnline;
        
        
        public Action<Challenger> OnSelect = null;


        public bool ShouldShownStatus
        {
            set
            {
                _iconStatus.gameObject.SetActive(value);
                _playerStatus.gameObject.SetActive(value);
            }
        }
        public string Status
        {
            set
            {
                _playerStatus.text = value;
            }
        }

        public bool IsOnline
        {
            set
            {
                _iconStatus.sprite = value ? _iconStatusOnline : _iconStatusOffline;
            }
        }
        
        private Challenger _data;
        public Challenger Data
        {
            get => _data;
            set
            {
                _data = value;
                Render();
            }
        }

        public void Render()
        {
            // StartCoroutine(
            //     Common.RenderAvatarByIndex(_data.avatarGame, _avatar)
            // );
            _playerAvatar.RenderAvatar(_data.avatarGame,_data.avatarFrame);
            _playerName.text = _data.name;
        }

        public void Select()
        {
            OnSelect?.Invoke(_data);
        }
    }
}