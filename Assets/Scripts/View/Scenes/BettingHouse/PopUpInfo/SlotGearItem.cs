using System;
using System.Collections;
using System.Collections.Generic;
using Game.Modals.BrokkrForge;
using UnityEngine;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using Unity.VisualScripting;
using UnityEngine;
using UnityEngine.UI;
using NaughtyAttributes;
using UnityEngine.EventSystems;

public class SlotGearItem : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler
{
    public HeroDesk.HeroDeskGetGearValidateDelegate GetGearValidateDelegate;

    public Image icon;
    public Image wrapperBg;
    public List<Sprite> gearFrameList = new List<Sprite>() { };

    public string id;
    
    private bool _isHovering;
    private Coroutine _hoverWatcher;
    
    public Action<SlotGearItem> OnGearHoveringIn = null;
    public Action<SlotGearItem> OnGearHoveringOut = null;
    
    public void SetData(string gearId, int level)
    {
        id = gearId;
        StartCoroutine(Common.RenderGear(gearId, icon));
        wrapperBg.sprite = gearFrameList[level];
    }
    
    public void OnPointerEnter(PointerEventData eventData)
    {
        print("OnPointerEnter");

        if (_isHovering) return;
        if (_hoverWatcher != null) StopCoroutine(_hoverWatcher);
        _hoverWatcher = StartCoroutine(IE_HoverIn());
    }

    private IEnumerator IE_HoverIn()
    {
        _isHovering = true;
        yield return new WaitForSeconds(0.2f);
        if (!_isHovering) yield break;
        OnGearHoveringIn?.Invoke(this);
    }

    public void OnPointerExit(PointerEventData eventData)
    {
        _isHovering = false;
        OnGearHoveringOut?.Invoke(this);
            
    }
 
}
