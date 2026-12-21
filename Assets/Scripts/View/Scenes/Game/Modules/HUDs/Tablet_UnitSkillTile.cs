using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Game.Tablet.Scenes.GameScene
{
    public class Tablet_UnitSkillTile : MonoBehaviour
    {
        [SerializeField] private Image _icon;
        [SerializeField] private Button _btn;
        
        [Header("Label")]
        [SerializeField] private Image _label;

        [SerializeField] private Sprite _labelActive;
        [SerializeField] private Sprite _labelPassive;
        
        [Header("Frame")]
        [SerializeField] private Image _frame;

        [SerializeField] private Sprite _frameSkill1;
        [SerializeField] private Sprite _frameSkill2;
        [SerializeField] private Sprite _frameSkill3;

        private UnitSkill _skill;
        public Action<UnitSkill> OnSelect = null;
        [Header("UI Skill")]
        public TMP_Text textSkill;
        Color32 active_top = new Color32(255, 244, 196, 255);
        Color32 active_bottom = new Color32(255, 145, 52, 255);
        Color32 passive_top = new Color32(255, 255, 236, 255);
        Color32 passive_bottom = new Color32(0, 102, 255, 255);
        private void Awake()
        {
            _btn = GetComponentInChildren<Button>();
            if (_btn == null)
            {
                // Add button component if it's not found
                _btn = gameObject.AddComponent<Button>();
            }
            _btn.onClick.AddListener(() =>
            {
                OnSelect?.Invoke(_skill);
            });
        }

        public void Set(UnitSkill skill)
        {
            _skill = skill;
            StartCoroutine(Common.RenderUnitSkill(_skill.icon, _icon, sprite =>
            {
                _icon.color = Color.white;
            }));
     
            if (_skill.active)
            {
                _label.sprite = _labelActive;
                textSkill.text = LanguageKeys.SkillActive.Text();
                textSkill.colorGradient= new VertexGradient(active_top, active_top, active_bottom, active_bottom);

            }
            else
            {
                _label.sprite = _labelPassive;
                textSkill.text = LanguageKeys.SkillPassive.Text();
                
                textSkill.colorGradient = new VertexGradient(passive_top, passive_top, passive_bottom, passive_bottom);
            }
            
            _label.color = Color.white;
            switch (_skill.slot)
            {
                case 1:
                    _frame.sprite = _frameSkill1;
                    break;
                case 2:
                    _frame.sprite = _frameSkill2;
                    break;
                case 3:
                    _frame.sprite = _frameSkill3;
                    break;
            }

            _frame.color = Color.white;
        }
    }
}