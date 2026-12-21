using System;
using LeTai;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Game
{
    public class UnitDetailRune : MonoBehaviour
    {

        public TextMeshProUGUI textName;
        public TextMeshProUGUI textDesc;
        public Image imgRune;
        public Image defaultSkillSprite;
        public Image currentSkillSprite;
        public Image imgTypeSkill;
        [Header("Background")] public Image bgImg;
        /*public Sprite bgPassive;
	public Sprite bgActive;*/

        public Sprite frameSun;
        public Sprite frameStart;
        public Sprite frameSunMoon;

        public Sprite frameActive;
        public Sprite framePassive;
      
        private UnitSkill _unitRune;
        [Header("UI Skill")]
        public TMP_Text textSkill;
        Color32 active_top = new Color32(255, 244, 196, 255);
        Color32 active_bottom = new Color32(255, 145, 52, 255);
        Color32 passive_top = new Color32(255, 255, 236, 255);
        Color32 passive_bottom = new Color32(0, 102, 255, 255);
        [HideInInspector]
        public UnitSkill unitRune
        {
            get => _unitRune;
            set
            {
                _unitRune = value;
                gameObject.SetActive(true);
                RenderSkill(_unitRune);

            }
        }

        private void RenderSkill(UnitSkill skill)
        {
            currentSkillSprite.gameObject.SetActive(_unitRune != null);
            defaultSkillSprite.gameObject.SetActive(_unitRune == null);
            if (_unitRune == null) return;

            textName.text = skill.LocaleDisplayData.name;
            textDesc.text = skill.LocaleDisplayData.desc;
            textDesc.GetComponent<RectTransform>().sizeDelta = new(textDesc.GetComponent<RectTransform>().sizeDelta.x, textDesc.preferredHeight);
            if (skill.active)
            {
                imgTypeSkill.sprite = frameActive;
                textSkill.text = LanguageKeys.SkillActive.Text();
               
                textSkill.colorGradient= new VertexGradient(active_top, active_top, active_bottom, active_bottom);
            }
            else
            {
                imgTypeSkill.sprite = framePassive;
                textSkill.text = LanguageKeys.SkillPassive.Text();
                
                textSkill.colorGradient = new VertexGradient(passive_top, passive_top, passive_bottom, passive_bottom);

            }
            
            if (skill.slot == 1) bgImg.sprite = frameStart;
            if (skill.slot == 2) bgImg.sprite = frameSunMoon;
            if (skill.slot == 3) bgImg.sprite = frameSun;
        

            StartCoroutine(Common.RenderUnitSkill(skill, imgRune));
        }
    }
}
