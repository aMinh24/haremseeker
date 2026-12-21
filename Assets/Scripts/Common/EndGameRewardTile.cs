using System;
using NaughtyAttributes;
using TMPro;
using UnityEngine;
using UnityEngine.Serialization;
using UnityEngine.UI;

public class EndGameRewardTile : MonoBehaviour
{
        [SerializeField] private Image _icon;
        [SerializeField] private TextMeshProUGUI _quantityLabel;
        
        [SerializeField, ReadOnly] private int _quantity = 0;
        [SerializeField, ReadOnly] private string _id;


        public void SetReward(string id, int quantity = 0)
        {
                _quantity = quantity;
                _id = id;
                Render();
        }

        private void OnEnable()
        {
                Render();
        }
        
        private void Render()
        {
                if (string.IsNullOrEmpty(_id)) return;
                _quantityLabel.text = _quantity.ToString();
                _quantityLabel.gameObject.SetActive(_quantity > 0);
                _icon.gameObject.SetActive(true);
                StartCoroutine(Common.RenderResourceIcon(_id, _icon, (sprite) =>
                {
                        _icon.color = Color.white;
                }));
        }
}