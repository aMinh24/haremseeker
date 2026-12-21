using System;
using Game.Rougelike.Entities;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace Game.Rougelike.Subscenes
{
    public class PurchasablePotion : PurchasableItem, IPointerEnterHandler, IPointerExitHandler
    {
        [SerializeField] private Image _img;
        [HideInInspector] public PotionData Data;
        public event Action<PurchasablePotion, bool> OnToggleHover = null;  
        public Action<PotionData> OnViewDetail = null;



        public override void Render()
        {
            StartCoroutine(Common.RenderPotion(itemId, _img));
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