using System;
using NaughtyAttributes;
using UnityEngine;
using UnityEngine.UI;

namespace Game.Rougelike.Modals
{
    public class RougelikeUnitCard : UnitCard
    {
        [SerializeField] private Image _avatarFrame;
        [SerializeField] private Color _disabledAvatarFrameColor;
        [SerializeField] private Image _selectedIndicator;
        
        [Header("HP Bar")] 
        [SerializeField] private Image _hpBar;
        [SerializeField] private Sprite _hpBarHigh;
        [SerializeField] private Sprite _hpBarMid;
        [SerializeField] private Sprite _hpBarLow;
        [SerializeField] private Material _disabledHpBarMaterial;
        [SerializeField] private Color _disabledHpBarColor;

        private float? _hpBarBaseHeight = null;

        public float HP
        {
            set
            {
                RenderHpBar(value);
            }
        }

        private void RenderHpBar(float percentage)
        {
            _hpBar.sprite = percentage switch
            {
                >= 0.7f => _hpBarHigh,
                >= 0.2f => _hpBarMid,
                _ => _hpBarLow
            };

            if (_hpBarBaseHeight == null)
            {
                _hpBarBaseHeight = (_hpBar.transform as RectTransform).sizeDelta.y;
            }

            (_hpBar.transform as RectTransform).sizeDelta = new Vector2(
                (_hpBar.transform as RectTransform).sizeDelta.x,
                _hpBarBaseHeight.Value * percentage);
        }

        [Header("[TESTING]")] [SerializeField] private float _percentage;

        [Button]
        private void SetPercentage()
        {
            HP = _percentage;
        }

        protected override void UpdateSelectStatus()
        {
            var isActive = _isSelected || CanSelect;
            base.UpdateSelectStatus();
            _avatarFrame.color = IsDisabled ? _disabledAvatarFrameColor : Color.white;
            _hpBar.material = isActive ? null : _disabledHpBarMaterial;
            _hpBar.color = isActive ? Color.white: _disabledHpBarColor ;

        }

        public override void SetFrame(bool isSelected = false, bool showFx = false)
        {
            _selectedIndicator?.gameObject.SetActive(isSelected);
            base.SetFrame(isSelected, showFx);
        }
    }
}