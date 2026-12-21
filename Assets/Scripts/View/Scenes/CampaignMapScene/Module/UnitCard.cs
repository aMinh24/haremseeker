using System;
using System.Collections;
using NaughtyAttributes;
using TMPro;
using UnityEngine;
using UnityEngine.Serialization;
using UnityEngine.UI;

public class UnitCard : MonoBehaviour
{
    [SerializeField] private new TextMeshProUGUI name;
    [SerializeField] private Image avatar;
    [SerializeField] private Image elemental;
    [SerializeField] private Image skullIcon;
    [SerializeField] private TextMeshProUGUI counter;
    [Header("Frames")][SerializeField] private Image frame;
    public Sprite activeFrame;
    public Sprite defaultFrame;
    public Action<UnitConfig, bool> OnSelect = null;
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
            if (_button == null) {
                _button = GetComponent<Button>();
            }
            _button.interactable = !_isDisabled;
        }
    }
    [SerializeField, ReadOnly] public bool IsLocked = false;

    [Header("FX")]
    public GameObject ClickFx;

    [SerializeField] private float inactiveOpacity = 0.25f;

    private ElementalSpriteRenderer _elementalRenderer;

    public UnitConfig UnitConfig { get; private set; }
    protected bool _isSelected = false;
    private Button _button;


    private void Awake()
    {
        _elementalRenderer = GetComponent<ElementalSpriteRenderer>();
        SetFrame();
    }

    protected virtual void UpdateSelectStatus()
    {
        var isActive = _isSelected || _canSelect;
        avatar.color = name.color = frame.color = skullIcon.color = elemental.color = new Color(255, 255, 255, isActive ? 1f : inactiveOpacity);
        counter.color = new Color(counter.color.r, counter.color.g, counter.color.b, isActive ? 1f : inactiveOpacity);
    }

    public void Render(UnitConfig config, bool isSelected = false)
    {
        if (config != null) 
        {
            UnitConfig = config;
        }

        if (UnitConfig == null) return;
        this.name.text = UnitConfig.unitInfo.LocaleDisplayData.name;
        this.counter.text = UnitConfig.cardLoaded.ToString();
        SetFrame(isSelected);
        StartCoroutine(Common.RenderUnitAvatar(UnitConfig.unitInfo.id, avatar));
                                  _elementalRenderer.RenderElemental(elemental, UnitConfig.unitInfo.element); 
    }

    public virtual void SetFrame(bool isSelected = false, bool showFx = false)
    {
        _isSelected = isSelected;
        if (_isSelected && showFx) StartCoroutine(SpawnFx());
        frame.sprite = isSelected ? activeFrame : defaultFrame;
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
        print("POSITION: "+ transform.position);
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