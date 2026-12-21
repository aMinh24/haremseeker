using System;
using NaughtyAttributes;
using UnityEngine;
using UnityEngine.UI;

namespace Game
{
    public class PauseButton : MonoBehaviour
    {
        [SerializeField] private Sprite _spritePause;
        [SerializeField] private Sprite _spriteResume;
        [SerializeField] private Image _imgIcon;

        [Header("[DEBUG]")] [SerializeField, ReadOnly]
        private bool _paused = false;

        public Action<bool> OnChange = null;

        public bool Paused
        {
            get => _paused;
            set
            {
                _paused = value;
                // Render icon
                _imgIcon.sprite = _paused ? _spriteResume : _spritePause;
            }
        }

        private void Awake()
        {
            if (_imgIcon == null) _imgIcon = GetComponentInChildren<Image>();
        }

        [Button]
        public void Toggle()
        {
            Paused = !Paused;
            OnChange?.Invoke(_paused);
        }
    }
}