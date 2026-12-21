using System;
using Game.Rougelike.Entities;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace Game.Rougelike.Subscenes
{
    public class PurchasableRelic : PurchasableItem, IPointerEnterHandler, IPointerExitHandler
    {
        [SerializeField] private Image _img;
        [HideInInspector] public RelicData Data;
        public event Action<PurchasableRelic, bool> OnToggleHover = null;
        public Action<RelicData> OnViewDetail = null;

        

        public override void Render()
        {
            StartCoroutine(Common.RenderRelic(itemId, _img));
            base.Render();
        }

        public void OnPointerEnter(PointerEventData eventData)
        {
            OnToggleHover?.Invoke(this, true);
        }

        public void OnPointerExit(PointerEventData eventData)
        {
            OnToggleHover?.Invoke(this, false);
        }

        public void ViewDetail()
        {
            OnViewDetail?.Invoke(Data);
        }
    }
}