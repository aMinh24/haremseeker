
using System.Linq;
using Spine.Unity;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class DetailInfoUnit : MonoBehaviour
{
    [SerializeField] private TextMeshProUGUI _name;
    [SerializeField] private TextMeshProUGUI _type;
    [SerializeField] private Image _typeImg;
    [SerializeField] private TextMeshProUGUI _atk;
    [SerializeField] private TextMeshProUGUI _spd;
    [SerializeField] private TextMeshProUGUI _hp;
    [SerializeField] private TextMeshProUGUI _rf;
    [SerializeField] private TextMeshProUGUI _attackType;
    [SerializeField] private Image[] _skillImgs;
    [SerializeField] private TextMeshProUGUI[] _skillTexts;
    [SerializeField] private TextMeshProUGUI[] _skillDescTexts;
    [SerializeField] private Image[] _frameTypeSkills;
    [SerializeField] private TextMeshProUGUI[] _textTypeSkills;
    [SerializeField] private ContentFitterRefresh[] _refreshs;
    [SerializeField] private Sprite _activeFrame;
    [SerializeField] private Sprite _passiveFrame;
    [SerializeField] private SkeletonGraphic _graphic;
    [SerializeField] private Scrollbar _scrollbar;

    private Color32 active_top = new Color32(255, 244, 196, 255);
    private Color32 active_bottom = new Color32(255, 145, 52, 255);
    private Color32 passive_top = new Color32(255, 255, 236, 255);
    private Color32 passive_bottom = new Color32(0, 102, 255, 255);
    public void SetUp(UnitInfo info, Sprite typeSprite)
    {
        _name.text = info.LocaleDisplayData.name;
        _typeImg.sprite = typeSprite;
        switch (info.element)
        {
            case ElementType.Fire:
                {
                    _type.text = LanguageKeys.CommonElementIgnis.Text();
                    break;
                }
            case ElementType.Earth:
                {
                    _type.text = LanguageKeys.CommonElementTera.Text();
                    break;
                }
            case ElementType.Wind:
                {
                    _type.text = LanguageKeys.CommonElementAer.Text();
                    break;
                }
            case ElementType.Water:
                {
                    _type.text = LanguageKeys.CommonElementAqua.Text();
                    break;
                }
        }
        _atk.text = "<color=#856A42>ATK</color>\t  " + info.atk;
        _spd.text = "<color=#856A42>SPD</color>\t  " + info.spd;
        _hp.text = "<color=#856A42>HP</color>\t  " + info.hp;
        _rf.text = "<color=#856A42>RF</color>\t  " + info.eql;
      _attackType.text = info.action switch{
            ActionType.BasicAtk => _attackType.text = LanguageKeys.Single.Text(),
            
         ActionType.Idle => _attackType.text = LanguageKeys.Idle.Text(),

             ActionType.Heal => _attackType.text = LanguageKeys.Heal.Text(),
            _ => _attackType.text = info.action.ToString()
        };
        StartCoroutine(Common.loadSkeleton(info.skeletonAssetUri, ((asset, data, dataAsset) =>
        {
            _graphic.skeletonDataAsset = dataAsset;
            _graphic.Initialize(true);
            var animName = "idle";
            _graphic.AnimationState.SetAnimation(0, animName, true);
        })));
        for (int i = 0; i < info.skills.Count; i++)
        {
            var runeId = info.skills[i];
            UnitSkill skill = Common.unitInfoData.unitSkills.Where(x => x.id == runeId).First();
            StartCoroutine(Common.RenderUnitSkill(skill, _skillImgs[i]));
            if (skill.active)
            {
                _frameTypeSkills[i].sprite = _activeFrame;
                _textTypeSkills[i].text = LanguageKeys.SkillActive.Text();
                _textTypeSkills[i].colorGradient = new VertexGradient(active_top, active_top, active_bottom, active_bottom);
            }
            else
            {
                _frameTypeSkills[i].sprite = _passiveFrame;
                _textTypeSkills[i].text = LanguageKeys.SkillPassive.Text();
                _textTypeSkills[i].colorGradient = new VertexGradient(passive_top, passive_top, passive_bottom, passive_bottom);
            }

            _skillTexts[i].text = GameSettingsController.Instance.gameSettings.langCode switch
            {
                "en" => skill.name,
                "es" => skill.nameEs,
                "fr" => skill.nameFr,
                "ru" => skill.nameRu,
                "vi" => skill.nameVi,
                "zh" => skill.nameZh,
                _ => skill.name
            };
            _skillDescTexts[i].text = skill.LocaleDisplayData.desc;
        }
        for(int i = 0 ; i < _refreshs.Length; i++){
              _refreshs[i].RefreshContentFitters();
        }
        _scrollbar.value = 1;
    }

    
}
