using System;
using NaughtyAttributes;
using UnityEngine;
using UnityEngine.Serialization;
using UnityEngine.UI;

namespace Mobile.UI
{
    public class Mobile_TabItem : MonoBehaviour
    {
        public Action<Mobile_TabItem> OnSelected = null;
        
        [Header("Frames")] 
        [SerializeField] private Image _frame;        
        [SerializeField] private Sprite _defaultFrame;
        [SerializeField] private Sprite _activeFrame;
        
        [Header("Icon")] 
        [SerializeField] private Image _iconHolder;
        [SerializeField] private Sprite _defaultIconHolder;
        [SerializeField] private Sprite _activeIconHolder;
        [SerializeField] private Image _iconImage;
        [SerializeField] private Sprite _defaultIcon;
        [SerializeField] private Sprite _activeIcon;

        [Header("Read only!!")]
        [SerializeField, ReadOnly] private bool _isSelected = false;
        private void Awake()
        {
            _frame = GetComponentInChildren<Image>();
        }
        public void Select()
        {
            OnSelected?.Invoke(this);
        }

        public void SetActive(bool isActive)
        {
            _isSelected = isActive;
            if (_frame != null && _activeFrame !=null && _defaultFrame!=null)
            {
                _frame.sprite = isActive ? _activeFrame : _defaultFrame;
            }
            if (_iconHolder != null && _defaultIconHolder != null && _activeIconHolder != null)
            {
                _iconHolder.sprite = isActive ? _activeIconHolder : _defaultIconHolder;
            }
            if (_iconImage != null && _defaultIcon != null && _activeIcon != null)
            {
                _iconImage.sprite = isActive ? _activeIcon : _defaultIcon;
            }
        }
    }
}