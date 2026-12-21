using System;
using NaughtyAttributes;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Mobile.UI.Roguelike
{
    public class Mobile_RoguelikeUnitTile : MonoBehaviour
    {
        [SerializeField] private Image _avatar;
        [SerializeField] private TextMeshProUGUI _eqlStat;
        [SerializeField] private ElementalSpriteRenderer _elementalSpriteRenderer;
        [SerializeField] private Image _elemental;
        [SerializeField] private GameObject _selectedOverlay;
        [SerializeField] private GameObject _deadOverlay;
        
        [Header("HP Bar")] 
        [SerializeField] private Image _hpBar;
        [SerializeField] private Sprite _hpBarHigh;
        [SerializeField] private Sprite _hpBarMid;
        [SerializeField] private Sprite _hpBarLow;
        [SerializeField] private Material _disabledHpBarMaterial;
        [SerializeField] private Color _disabledHpBarColor;

        [Header("Debug only!!!")]
        public Action<Mobile_RoguelikeUnitTile, bool> OnSelect = null;
        [Header("[TESTING]")] [SerializeField] private float _percentage;
        [SerializeField, ReadOnly] private bool _isSelected = false;
        
        [Button]
        private void SetPercentage()
        {
            HP = _percentage;
        }


        public bool IsSelected
        {
            get => _isSelected;
            set
            {
                _isSelected = value;
                _selectedOverlay.SetActive(_isSelected);
            }
        }

        public UnitConfig Data { get; private set; }
        
       
        private float? _hpBarBaseHeight = null;
        private float _hpPercentage = 0;
        public float HP
        {
            get => _hpPercentage;
            set
            {
                _hpPercentage = value;
                RenderHpBar();
            }
        }

        private void Awake()
        {
            // _deadOverlay.SetActive(false);
        }

        private void RenderHpBar()
        {
            _hpBar.sprite = _hpPercentage switch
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
                _hpBarBaseHeight.Value * _hpPercentage);

            if (_hpPercentage <= 0)
            {
                _deadOverlay.SetActive(true);
            }
        }

        public void Render(UnitConfig data)
        {
            if (data != null)
            {
                Data = data;
            }

            if (Data == null) return;
            _eqlStat.text = Data.cardLoaded.ToString();
            StartCoroutine(Common.RenderUnitAvatar(Data.unitInfo.id, _avatar));
            _elementalSpriteRenderer.RenderElemental(_elemental, Data.unitInfo.element);
        }

        [Button]
        public void Select()
        {
            OnSelect?.Invoke(this, !_isSelected);
        }
    }
}