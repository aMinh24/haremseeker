using System;
using System.Collections;
using NaughtyAttributes;
using TMPro;
using Unity.VisualScripting;
using UnityEngine;
using UnityEngine.UI;

namespace Game.Tablet.Modals.Components
{
    public class Tablet_UnitCard : MonoBehaviour
    {
        [SerializeField] private new TextMeshProUGUI _name;
        [SerializeField] private Image _avatar;
        [SerializeField] private TextMeshProUGUI _counter;
        [SerializeField] private Image _frame;

        [SerializeField] private GameObject _selectedOverlay;
        
        public Action<UnitConfig, bool> OnSelect = null;
        [SerializeField, ReadOnly] public ElementalSpriteRenderer ElementalRenderer;


        [SerializeField, ReadOnly] private bool _canSelect = false;
        public bool CanSelect
        {
            get => _canSelect;
            set
            {
                _canSelect = value;
                UpdateSelectStatus();
            }
        }

        [SerializeField, ReadOnly] private bool _isDisabled = false;
        public bool IsDisabled
        {
            get => _isDisabled;
            set
            {
                _isDisabled = value;
                _button.interactable = !_isDisabled;
            }
        }

        [SerializeField, ReadOnly] public bool IsLocked = false;

        [Header("FX")] public GameObject ClickFx;

        [SerializeField] private float inactiveOpacity = 0.25f;


        public UnitConfig UnitConfig { get; private set; }
        private bool _isSelected = false;
        private Button _button;


        private void Awake()
        {
            _button = GetComponentInChildren<Button>();
            if (_button == null) _button = this.AddComponent<Button>();
            _button.onClick.RemoveAllListeners();
            _button.onClick.AddListener(Select);
            SetFrame();
        }

        protected virtual void UpdateSelectStatus()
        {
            var isActive = _isSelected || _canSelect;
            _avatar.color 
                = _name.color 
                    = _frame.color 
                        // = _iconSkull.color 
                            // = _elemental.color 
                                = new Color(255, 255, 255, isActive ? 1f : inactiveOpacity);
            _counter.color = new Color(_counter.color.r, _counter.color.g, _counter.color.b,
                isActive ? 1f : inactiveOpacity);
        }

        public void Render(UnitConfig config, bool isSelected = false)
        {
            if (config != null)
            {
                UnitConfig = config;
            }

            if (UnitConfig == null) return;
            _name.text = UnitConfig.unitInfo.LocaleDisplayData.name;
            _counter.text = UnitConfig.cardLoaded.ToString();
            SetFrame(isSelected);
            StartCoroutine(Common.RenderUnitAvatar(UnitConfig.unitInfo.id, _avatar));
            ElementalRenderer.RenderElemental( _frame, UnitConfig.unitInfo.element);
        }

        public virtual void SetFrame(bool isSelected = false, bool showFx = false)
        {
            _isSelected = isSelected;
            _selectedOverlay.SetActive(_isSelected);
            // if (_isSelected && showFx) StartCoroutine(SpawnFx());
            // _frame.sprite = isSelected ? _frameActive : _frameDefault;
        }

        private IEnumerator SpawnFx()
        {
            var fx = Instantiate(ClickFx, this.transform);
            fx.SetActive(true);
            yield return new WaitForSeconds(1f);
            Destroy(fx, 0.25f);
        }

        public void Select()
        {
            if (IsLocked) return;
            if (!CanSelect && !_isSelected) return;

            SetFrame(!_isSelected, true);
            OnSelect?.Invoke(UnitConfig, _isSelected);
        }

        [Button]
        public void SpawnSelectFx()
        {
            StartCoroutine(SpawnFx());
        }
    }
}