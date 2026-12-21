using System;
using System.Collections.Generic;
using System.Linq;
using NaughtyAttributes;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.Serialization;
using UnityEngine.UI;

namespace Game
{
    public class AutoButton : MonoBehaviour
    {
        [SerializeField] private Button _btn;
        [SerializeField] private Image _imgIcon;
        [SerializeField] private Image _imgBg;
        [SerializeField] private Sprite _iconTrue;
        [SerializeField] private Sprite _iconFalse;
        [SerializeField] private Color _colorTrue;
        [SerializeField] private Color _colorFalse;

        public UnityEvent<bool> OnToggle;
        
        [Header("DEBUG ONLY")]
        [ReadOnly, SerializeField] private bool _state = false;

        public bool State
        {
            get => _state;
            set
            {
                _state = value;
                _imgIcon.sprite = _state ? _iconTrue : _iconFalse;
                _imgBg.color = _state ? _colorTrue : _colorFalse;
            }
        }

        [Header("[DEBUG]")] [SerializeField, ReadOnly]
        private int _maxSpeed = 2;

        [SerializeField, ReadOnly] private int _speed = 1;

        private void Awake()
        {
            
            if (_btn == null) _btn = GetComponent<Button>();
            _btn.onClick.AddListener(Toggle);
            
            State = false;
            if (_imgIcon == null) _imgIcon = GetComponentInChildren<Image>();
        }

        [Button]
        public void Toggle()
        {
            State = !State;
            OnToggle?.Invoke(_state);
        }
    }
}