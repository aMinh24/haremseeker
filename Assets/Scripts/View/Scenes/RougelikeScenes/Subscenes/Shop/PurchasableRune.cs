using System;
using Game.Rougelike.Modals;
using UnityEngine;
using UnityEngine.UI;

namespace Game.Rougelike.Subscenes
{
    public class PurchasableRune : PurchasableItem
    {
        [SerializeField] private RuneTile _card;
        [HideInInspector] public CardInfo Data;
        public Action<CardInfo> OnViewDetail = null;



        public override void Render()
        {
            _card.Data = Data;
            base.Render();
        }
        
        public void ViewDetail()
        {
            OnViewDetail?.Invoke(Data);
        }
    }
}