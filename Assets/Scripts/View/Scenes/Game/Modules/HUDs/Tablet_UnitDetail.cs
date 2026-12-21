using System;
using System.Collections.Generic;
using System.Linq;
using DG.Tweening;
using NaughtyAttributes;
using Spine.Unity;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Game.Tablet.Scenes.GameScene
{
    public class Tablet_UnitDetail : MonoBehaviour
    {
        public Game01 GameController;
        [SerializeField] private Image _iconElement;
        [SerializeField] private ElementalSpriteRenderer _elementalSpriteRenderer;

        [Header("Unit Info")] [SerializeField] private SkeletonGraphic _sk;
        [SerializeField] private RectTransform _hpBarRtf;
        [SerializeField] private TextMeshProUGUI _atk;
        [SerializeField] private TextMeshProUGUI _hp;
        [SerializeField] private TextMeshProUGUI _spd;
        [SerializeField] private TextMeshProUGUI _eql;
        [SerializeField] private TextMeshProUGUI _attackMode;
        [SerializeField] private TextMeshProUGUI _name;
        [SerializeField] private TextMeshProUGUI _level;
        [SerializeField] TextMeshProUGUI hpBarText;
        [Header("Skill detail")] [SerializeField]
        private Image _skillTitleBg;
        [SerializeField] private Sprite _skillActiveBg;
        [SerializeField] private Sprite _skillPassiveBg;
        [SerializeField] private TextMeshProUGUI _skillTitle;
        [SerializeField] private TextMeshProUGUI _skillDesc;
        
        [Header("Unit skill list")]
        [SerializeField] private Transform _skillListContainer;
        [SerializeField] private Tablet_UnitSkillTile _skillTileTpl;
        private List<Tablet_UnitSkillTile> _skillTiles = new List<Tablet_UnitSkillTile>();
        
        private BattleUnit _unit;

        
        public void Render(BattleUnit unit)
        {
            unit.CurrentCell.State = BattleCellState.Normal;
            RenderUnitStat(unit);
            RenderUnitSpine(unit.UnitConfig.unitInfo.skeletonAssetUri);
            RenderSkills(unit.UnitConfig.unitInfo.skills.Select(i =>
            {
                return Common.unitInfoData.unitSkills.First(i2 => i2.id == i);
            }).ToList());
            _unit = unit;
        }
        
        private void RenderUnitSpine(string skeletonAssetUri)
        {
            StartCoroutine(Common.loadSkeleton(skeletonAssetUri, ((asset, data, dataAsset) =>
            {
                _sk.skeletonDataAsset = dataAsset;

                var animName = "idle";
                var animations = dataAsset.GetSkeletonData(false).Animations.ToList();
                foreach (var item in animations)
                {
                    if (item.Name.ToLower().Contains("idle"))
                    {
                        animName = item.Name;
                        break;
                    }
                }
                _sk.AnimationState.SetAnimation(0, animName, true);

            })));
        }

        private void Awake()
        {
            if (_elementalSpriteRenderer == null)
            {
                _elementalSpriteRenderer = this.GetComponentInChildren<ElementalSpriteRenderer>();
            }
        }

        private void UpdateHpBar(UnitLiveData data)
        {
            var blockPercent = (float)data.LiveBLK / (float)data.MaxHP;
            var hpPercent = data.PercentHP;

            if (hpPercent + blockPercent > 1.0f)
            {
                hpPercent = 1.0f - blockPercent;
                blockPercent = 1.0f;
            }
            else
            {
                blockPercent = hpPercent + blockPercent;
            }

            _hpBarRtf.DOAnchorPosX(_hpBarRtf.sizeDelta.x * hpPercent, 0.5f);

            // hpbar.transform.localPosition = new Vector3(-281.5f * (1.0f - hpPercent), 0);
            // hpbarBlock.transform.localPosition = new Vector3(-281.5f * (1.0f - blockPercent), 0);
        }
        
        private void RenderUnitStat(BattleUnit unit)
        {
            var data = unit.LiveData();
            _elementalSpriteRenderer.RenderElemental(_iconElement, unit.UnitConfig.unitInfo.element);
            _name.text = unit.UnitConfig.unitInfo.LocaleDisplayData.name;
            _level.text = unit.UnitConfig.star.ToString();
            _atk.text = data.OriginalATK.ToString();
            UpdateHpBar(data);
            
            if (data.OriginalATK < data.ATK)
                _atk.text += " <color=#00ff6d>+" + (data.ATK - data.OriginalATK) + "</color>";
            else if (data.OriginalATK > data.ATK)
                _atk.text += " <color=#ff001e>" + (data.ATK - data.OriginalATK) + "</color>";

            _hp.text = data.OriginalHP.ToString();
            if (data.OriginalHP < data.MaxHP)
                _hp.text += " <color=#00ff6d>+" + (data.MaxHP - data.OriginalHP) + "</color>";
            else if (data.OriginalHP > data.MaxHP)
                _hp.text += " <color=#ff001e>" + (data.MaxHP - data.OriginalHP) + "</color>";

            _spd.text = data.OriginalSPD.ToString();
            if (data.OriginalSPD < data.SPD)
                _spd.text += " <color=#00ff6d>+" + (data.SPD - data.OriginalSPD) + "</color>";
            else if (data.OriginalSPD > data.SPD)
                _spd.text += " <color=#ff001e>" + (data.SPD - data.OriginalSPD) + "</color>";

            hpBarText.text = data.LiveHP.ToString() + " / " + data.MaxHP.ToString();
            _eql.text = unit.EQL.ToString();
        }
        
        private void ViewSkillDetail(UnitSkill skill)
        {
            Logger.Info("View skill detail: " + skill.name);
            // Show skill detail
            _skillTitle.text = skill.LocaleDisplayData.name;
            _skillDesc.text = skill.LocaleDisplayData.desc;
            _skillTitleBg.sprite = skill.active ? _skillActiveBg : _skillPassiveBg;
            _skillTitleBg.color = Color.white;
        }
        
        private void RenderSkills(List<UnitSkill> skills)
        {
            // Render tiles if not enough
            if (_skillTiles.Count < skills.Count)
            {
                for (var i = _skillTiles.Count; i < skills.Count; i++)
                {
                    var tile = Instantiate(_skillTileTpl, _skillListContainer);
                    tile.gameObject.SetActive(true);
                    tile.Set(skills[i]);
                    tile.OnSelect = ViewSkillDetail;
                    _skillTiles.Add(tile);
                }
            }
            // Hide tiles if too many
            else if (_skillTiles.Count > skills.Count)
            {
                for (var i = _skillTiles.Count - 1; i >= skills.Count; i--)
                {
                    _skillTiles[i].gameObject.SetActive(false);
                }
            }
            
            // Always view first skill detail
            ViewSkillDetail(skills[0]);
        }

        public void Close()
        {
            GameController.ResetGameState();
            if (_unit != null)
            {
                _unit.CurrentCell.State = BattleCellState.Normal;
            }
            ModalController.Instance?.CloseModal(this.gameObject);
        }
    }
}