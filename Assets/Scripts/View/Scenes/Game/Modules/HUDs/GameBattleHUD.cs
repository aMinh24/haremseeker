using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using DG.Tweening;
using Newtonsoft.Json;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Game
{
    public class GameBattleUnitData
    {
        public UnitInfo unit;
        public int currentHp;
        public int maxHp;
        public float percentHpLeft;
    }

    public class GameBattleHUD : MonoBehaviour
    {
        public TextMeshProUGUI leftHp;
        public TextMeshProUGUI rightHp;
        public Image leftAvatar;
        public Image rightAvatar;
        public Image leftHpBarRTF;
        public Image rightHpBarRTF;

        public GameObject leftInfo;
        public GameObject rightInfo;

        public void InitBattle(GameBattleUnitData p1 = null, GameBattleUnitData p2 = null)
        {
            leftInfo.SetActive(p1 != null);
            rightInfo.SetActive(p2 != null);
            if (p1 != null)
            {
              
                var hpLeft = p1.percentHpLeft;
                leftHp.text = p1.currentHp + "/" + p1.maxHp;
                /*leftHpBarRTF.anchoredPosition =
                    new Vector2(Math.Abs(Math.Clamp(1 - hpLeft, 0, 1) * leftHpBarRTF.sizeDelta.x) * -1, 0);*/
                leftHpBarRTF.fillAmount =  hpLeft;
                Logger.Info("UpdateHP Bar p1", $"hpLeft:{hpLeft}/leftHpBarRTF.fillAmount:{leftHpBarRTF.fillAmount}");
                
                StartCoroutine(Common.RenderUnitAvatar(p1.unit.id, null,
                    sprite => { leftAvatar.sprite = sprite; }));
            }

            if (p2 != null)
            {
           
                rightHp.text = p2.currentHp + "/" + p2.maxHp;
                var hpLeft = p2.percentHpLeft;
                /*rightHpBarRTF.anchoredPosition =
                    new Vector2(Math.Abs(Math.Clamp(1 - hpLeft, 0, 1) * rightHpBarRTF.sizeDelta.x) * -1, 0);*/
                rightHpBarRTF.fillAmount = hpLeft;
                Logger.Info("UpdateHP Bar p2", $"hpLeft:{hpLeft}/rightHpBarRTF.fillAmount:{rightHpBarRTF.fillAmount}");
                StartCoroutine(Common.RenderUnitAvatar(p2.unit.id, null,
                    sprite => { rightAvatar.sprite = sprite; }));
            }
        }
        
        public IEnumerator UpdateHpBar(bool isLeftUnitAttack, GameBattleUnitData updatedData, float delay = 0)
        {
            // Chọn Image của thanh máu tương ứng
            var hpBar = isLeftUnitAttack ? rightHpBarRTF : leftHpBarRTF;
            var hpText = isLeftUnitAttack ? rightHp : leftHp;

            // Cập nhật text hiển thị số lượng máu
            hpText.text = $"{Math.Max(updatedData.currentHp, 0).ToString()}/{updatedData.maxHp}";

            // Tính phần trăm máu còn lại
            var percentHpLeft = (float)Math.Min(updatedData.currentHp, updatedData.maxHp) / (float) updatedData.maxHp;
            Logger.Info("UpdateHP Bar", $"percentHpLeft from {hpBar.fillAmount} to {percentHpLeft}/Delay:{delay}");
            // Tween cho fillAmount của Image, tạo hiệu ứng smooth
            var tween = DOTween.To(() => hpBar.fillAmount, x => hpBar.fillAmount = x, percentHpLeft, delay);
            yield return tween.WaitForCompletion();
        }

    }
}