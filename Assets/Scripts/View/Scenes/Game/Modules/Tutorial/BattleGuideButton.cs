using System;
using TMPro;
using UnityEngine;

namespace Game
{
    public class BattleGuideButton : MonoBehaviour
    {
        [SerializeField] private TextMeshProUGUI textLbl;
        [SerializeField] private GameObject disableBg;
        private Action clickAction;

        public void SetText(string text, Action callback = null, bool isEnabled = true)
        {
            textLbl.text = text;
            clickAction = callback;
            SetEnabled(!isEnabled);
        }

        public void SetEnabled(bool isEnabled)
        {
            disableBg.SetActive(isEnabled);
        }

        public void ButtonAction()
        {
            print("click");
            if (disableBg.activeSelf) return;
            SoundManager.Instance.PlaySfx(SfxClips.Click);
            clickAction?.Invoke();
        }
    }
}