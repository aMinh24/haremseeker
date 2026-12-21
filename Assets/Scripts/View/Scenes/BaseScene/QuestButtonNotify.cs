using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;

public class QuestButtonNotify : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler, IPointerClickHandler
{
    // public Image ButtonImg;
    public Sprite defaultBG;
    public Sprite notifyBG;
    public Sprite hoverBG;

    public GameObject FlareFx;
    public GameObject ExclamationIcon;
    
    private bool _needNotify = false;
    private bool _isHovered = false;
    
    public Image image;

    public GameFeature gameFeature;
    
    private enum ButtonState
    {
        Default,
        Hovered,
        HasNotify
    }

    public bool needNotify {
        get => _needNotify && gameFeature!.IsUnlocked();
        set
        {
            _needNotify = value;
            
            SetState(gameFeature!.IsUnlocked() && value ? ButtonState.HasNotify : ButtonState.Default);
        }
    }

    private ButtonState _state;

    private void SetState(ButtonState state)
    {
        _state = state;
        
        switch (state)
        {
            case ButtonState.Default:
                image.sprite = defaultBG;

                _SetNotifyFx(false);

                break;
            case ButtonState.Hovered:
                image.sprite = hoverBG;
                
                break;
            case ButtonState.HasNotify:
                image.sprite = notifyBG;
                
                _SetNotifyFx(true);

                break;
        }
    }

    private void _SetNotifyFx(bool isActive)
    {
        if (
            FlareFx.activeSelf != isActive
        )
        {
            FlareFx.SetActive(isActive);
        }

        if (
            ExclamationIcon.activeSelf != isActive
        )
        {
            ExclamationIcon.SetActive(isActive);
        }
    }

    private void Awake()
    {
        TryGetComponent(out gameFeature);
        
        DeviceScale();
    }
    
    private void DeviceScale()
    {
        var fxScale = new Vector3(0f,0f,0f);

        if (
            Common.IsTablet
        )
        {
            fxScale = new Vector3(0.4f,0.4f,0.4f);
        }
        else
        {
            fxScale = new Vector3(0.7f,0.7f,0.7f);
        }

        foreach (Transform child in FlareFx.transform)
        {
            child.localScale = fxScale;
        }
    }
    
    public void OnPointerEnter(PointerEventData eventData)
    {
        MouseMgr.Instance.setCursor(MouseCursorType.Hand);
        
        // if (_state.Equals(ButtonState.HasNotify)) return;
        SetState(ButtonState.Hovered);
    }
    
    public void OnPointerExit(PointerEventData eventData)
    {
        MouseMgr.Instance.setCursor(MouseCursorType.Arrow);
        
        // if (_state.Equals(ButtonState.HasNotify)) return;
        if (needNotify)
        {
            SetState(ButtonState.HasNotify);
            return;
        }
        SetState(ButtonState.Default);
    }
    
    public void OnPointerClick(PointerEventData eventData)
    {
        SoundManager.Instance.PlaySfx(SfxClips.Click);
        if (gameObject == null)
        {
            SetState(ButtonState.Default);
        }
    }
    
}
