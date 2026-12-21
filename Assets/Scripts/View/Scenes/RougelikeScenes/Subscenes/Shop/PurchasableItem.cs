using System;
using TMPro;
using UnityEngine;
using UnityEngine.Events;

namespace Game.Rougelike.Subscenes
{
    public class PurchasableItem : MonoBehaviour
    {
        [SerializeField] private TextMeshProUGUI _price;
        [SerializeField] private TextMeshProUGUI _originalPrice;
        [SerializeField] private GameObject _priceTag;
        
        [Header("Colors")] 
        [SerializeField] private TMP_ColorGradient _invalidColor;
        [SerializeField] private TMP_ColorGradient _defaultColor;

        public event Action<string> OnSelected;
        protected string itemId;
        private Throttle _throttle = new(1);
        protected int price;
        public int Price => price;

        public bool IsDisabled
        {
            set
            {
                _priceTag.SetActive(!value);
            }
        }

        public string ItemId
        {
            get => itemId;
            set
            {
                itemId = value;
                Render();
            }
        }

        public void SetPrice(int price, int originalPrice)
        {
            var shouldShowOriginalPrice = RougelikeController.IsInDebugMode && price != originalPrice;
            this.price = price;
            _price.text = this.price.ToString();
            _originalPrice.text = originalPrice.ToString();
            _originalPrice.gameObject.SetActive(shouldShowOriginalPrice);

            _price.colorGradientPreset = Common.gameConfig.Rougelike.HasEnoughObol(this.price)
                ? _defaultColor
                : _invalidColor;
        }

        public virtual void Render()
        {
        }

        public virtual void Select()
        {
            _throttle.Run(() => { OnSelected?.Invoke(itemId); });
        }
    }
}