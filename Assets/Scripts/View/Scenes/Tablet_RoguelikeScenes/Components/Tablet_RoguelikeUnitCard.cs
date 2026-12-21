using System;
using System.Collections;
using NaughtyAttributes;
using TMPro;
using Unity.VisualScripting;
using UnityEngine;
using UnityEngine.UI;

public class Tablet_RoguelikeUnitCard : MonoBehaviour
{
         [SerializeField] private new TextMeshProUGUI _name;
        [SerializeField] private Image _avatar;
        [SerializeField] private TextMeshProUGUI _counter;
        [SerializeField] private Image _frame;

        [SerializeField] private GameObject _selectedOverlay;
        [SerializeField] private GameObject _deadOverlay;
        
        public Action<UnitConfig, bool> OnSelect = null;
        [SerializeField, ReadOnly] public ElementalSpriteRenderer ElementalRenderer;
        
        [Header("HP Bar")] 
        [SerializeField] private Image _hpBar;
        [SerializeField] private Sprite _hpBarHigh;
        [SerializeField] private Sprite _hpBarMid;
        [SerializeField] private Sprite _hpBarLow;
        [SerializeField] private Material _disabledHpBarMaterial;
        [SerializeField] private Color _disabledHpBarColor;


        [SerializeField, ReadOnly] private bool _canSelect = false;
        public bool CanSelect
        {
            get => _canSelect;
            set
            {
                _canSelect = value;
                UpdateSelectStatus(_canSelect);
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
                UpdateSelectStatus(!_isDisabled);
            }
        }

        [SerializeField, ReadOnly] public bool IsLocked = false;

        [Header("FX")] public GameObject ClickFx;

        [SerializeField] private float inactiveOpacity = 0.25f;
        
        private float? _hpBarBaseHeight = null;
        [SerializeField, ReadOnly] private float _hpPercentage = 0;
        public float HP
        {
            get => _hpPercentage;
            set
            {
                _hpPercentage = value;
                RenderHpBar();
            }
        }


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
                // _deadOverlay.SetActive(true);
            }
        }

        protected virtual void UpdateSelectStatus(bool status)
        {
            var isActive = _isSelected || status;
            _avatar.color 
                = _name.color 
                    = _frame.color 
                        // = _iconSkull.color 
                            // = _elemental.color 
                                = new Color(255, 255, 255, isActive ? 1f : inactiveOpacity);
            _counter.color = new Color(_counter.color.r, _counter.color.g, _counter.color.b,
                isActive ? 1f : inactiveOpacity);
            _hpBar.color = !isActive ? _disabledHpBarColor : Color.white;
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
        
        [Button]
        public void SetHighHp()
        {
            HP = 1f;
        }
        
        [Button]
        public void SetMidHp()
        {
            HP = 0.5f;
        }
        
        [Button]
        public void SetLowHp()
        {
            HP = 0.1f;
        }
}