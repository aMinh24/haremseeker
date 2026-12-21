using System;
using NaughtyAttributes;
using TMPro;
using UnityEngine;
using UnityEngine.Serialization;
using UnityEngine.UI;

namespace Mobile.UI
{
    public class UnitTile : MonoBehaviour
    {
        [SerializeField] private Image _avatar;
        [SerializeField] private TextMeshProUGUI _eqlStat;
        [SerializeField] private ContentFitterRefresh _refreshStat;
        [SerializeField] private ElementalSpriteRenderer _elementalSpriteRenderer;
        [SerializeField] private Image _elemental;
        [SerializeField] private GameObject _selectedOverlay;
        [SerializeField] private GameObject _black;

        [SerializeField] private Image _background;
        [SerializeField] private Sprite _selectedBackground;
        [SerializeField] private Sprite _notselectBackground;


        public Action<UnitTile, bool> OnSelect = null;

        [Header("Debug only!!!")] [SerializeField, ReadOnly]
        private bool _isSelected = false;

        public bool IsSelected
        {
            get => _isSelected;
            set
            {
                _isSelected = value;
               // _selectedOverlay.SetActive(_isSelected);
                if (_background != null)
                    _background.sprite = _isSelected ? _selectedBackground : _notselectBackground;
            }
        }
        public void ShowBlack(bool isShow)
        {
            if (_black != null) _black.SetActive(isShow);
            if (_background == null) return;
            if (!isShow && IsSelected)
            {
                _background.sprite = _selectedBackground;
            }
            else
            {
                _background.sprite = _notselectBackground;
            }
        }

        public UnitConfig Data { get; private set; }

        public void Render(UnitConfig data)
        {
            if (data != null)
            {
                Data = data;
            }

            if (Data == null) return;
            if (_eqlStat != null) _eqlStat.text = Data.cardLoaded.ToString();
            if (_refreshStat != null) _refreshStat.RefreshContentFitters();
            if (Data.unitInfo != null)
            {
                if (_avatar != null) StartCoroutine(Common.RenderUnitAvatar(Data.unitInfo.id, _avatar));
                if (_elementalSpriteRenderer != null && _elemental != null)
                    _elementalSpriteRenderer.RenderElemental(_elemental, Data.unitInfo.element);
            }
        }

        [Button]
        public void Select()
        {
            OnSelect?.Invoke(this, !_isSelected);
        } 
    }
}