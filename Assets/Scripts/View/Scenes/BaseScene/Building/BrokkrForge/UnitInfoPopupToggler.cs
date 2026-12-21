using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using TMPro;
using UnityEngine.EventSystems;

namespace Game.Modals.BrokkrForge
{
    public class UnitInfoPopupToggler : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler
    {
        public GameObject popup;
        public TextMeshProUGUI unitName;

        private bool _initCanvas = true;
        
        private void SetCanvas()
        {
            if (!_initCanvas) return;
            
            var popupCanvas = popup.AddComponent<Canvas>();
            popupCanvas.overrideSorting = true;
            popupCanvas.sortingLayerName = "Modals";
            popupCanvas.sortingOrder = 5;
                
            _initCanvas = false;
        }
        
        public void OnPointerEnter(PointerEventData eventData)
        {
            popup.SetActive(true);
            SetCanvas();
        }
    
        public void OnPointerExit(PointerEventData eventData)
        {
            popup.SetActive(false);
        }
    
        public void SetUnitInfo(UnitInfo unitInfo)
        {
            unitName.text = unitInfo.LocaleDisplayData.name;
        }
    }

}