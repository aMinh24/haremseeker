using System;
using Game.Rougelike.Entities;
using Game.Rougelike.Modals;
using Game.Rougelike.UI;
using Mobile.UI.Roguelike.Modals;
using NaughtyAttributes;
using UnityEngine;
using UnityEngine.UI;

namespace Mobile.UI.Roguelike
{
    public class Mobile_PotionSlot : MonoBehaviour
    {
        [SerializeField] private Image _icon;
        [SerializeField, ReadOnly] private PotionData _data;

        [Header("Others")] [SerializeField] private Sprite _defaultIcon;
        public Action<PotionData> CustomCallbackOnViewDetail = null;
        [SerializeField] private GameObject _detailModalTemplate;

        public PotionData Data
        {
            get => _data;
            set
            {
                _data = value;
                Render();
            }
        }

        public void ViewDetail()
        {
            if (_data == null) return;

            if (CustomCallbackOnViewDetail != null)
            {
                CustomCallbackOnViewDetail?.Invoke(_data);
                return;
            }

            ModalController.Instance?.OpenModal(_detailModalTemplate,
                onBeforeModalSpawn: modal => { modal.GetComponent<Mobile_RoguelikePotionDetailModal>().Data = _data; });
        }

        private void Render()
        {
            //render empty potion
            _icon.gameObject.SetActive(_data != null);

            if (_data == null) return;

            // render potion data
            StartCoroutine(Common.RenderPotion(_data.id, _icon));
        }

        public void Remove()
        {
            ModalController.Instance?.ShowConfirm(LanguageKeys.RoguelikeDialogLeaveWarningTitle.Text(), LanguageKeys.RougelikeRemovePotion.Text(),
                okText: LanguageKeys.CommonRemoveBtn.Text(),
                cancelText: LanguageKeys.CommonCancelBtn.Text(),
                onOk: async () =>
                {
                    // remove potion
                    await Common.gameConfig.Rougelike.RemovePotion(_data.id);
                }, shouldCloseAfterOk: true);
        }
    }
}