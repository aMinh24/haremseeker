using System;
using System.Linq;
using System.Threading.Tasks;
using Game.Rougelike.UI;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Game.Rougelike.Modals
{
    public class RougelikeTreasureModal : MonoBehaviour
    {
        private string _itemId;

        public string ItemId
        {
            get => _itemId;
            set
            {
                _itemId = value;
                Render();
            }
        }
        private bool _isProcessing = false;
        public event Action OnClaimed = null;

        [Header("Relic info")] [SerializeField]
        private TextMeshProUGUI _relicName;
        [SerializeField] private TextMeshProUGUI _desc;
        [SerializeField] private Image _img;
        [SerializeField] private Transform _tagListTF;
        [SerializeField] private RarityTag _tagTemplate;

        public async void Claim()
        {
            if (_isProcessing) return;
            _isProcessing = true;
            if (!await Common.gameConfig.Rougelike.ClaimRelic(_itemId))
            {
                ModalController.Instance?.ShowAlert("Error", "Get treasure failed!");
                _isProcessing = false;
                return;
            }
            OnClaimed?.Invoke();
            ModalController.Instance?.CloseModal(this.gameObject);
        }

        public void Discard()
        {
            OnClaimed?.Invoke();
            ModalController.Instance?.CloseModal(this.gameObject);
        }

        private void Render()
        {
            StartCoroutine(Common.RenderRelic(_itemId, _img));
            var relic = Common.RougelikeItemsData.Relics.First(r => r.id == _itemId);
            var tag = Instantiate(_tagTemplate, _tagListTF);
            tag.gameObject.SetActive(true);
            tag.SetRarity(relic.rarity);
            
            _relicName.text = relic.LocaleDisplayData.name;
            _desc.text = relic.LocaleDisplayData.desc;
        }
    }
}