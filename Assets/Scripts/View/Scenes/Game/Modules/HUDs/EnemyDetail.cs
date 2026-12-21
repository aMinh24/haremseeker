using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using Game;
using Spine.Unity;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

namespace Game
{
public class EnemyDetail : MonoBehaviour,IDetail
{
    public Image imgElement;
    public TextMeshProUGUI textAtk;
    public TextMeshProUGUI textHp;
    public TextMeshProUGUI textSpd;
    public TextMeshProUGUI textEql;
    public TextMeshProUGUI textAttackMode;
    public TextMeshProUGUI textName;
    public GameObject detailBox;
    
    public List<Sprite> elementSprites;
    [SerializeField] private GameObject skeletonUnitPrefab;
    [SerializeField] private Transform unitTrans;
    
    private SkeletonGraphic skeletonUnit;
    private GameObject unitObj;

    private string animName = null;
    
    public GameObject detailGO;
    public GameObject statusFX;
    public GameObject hpbar;
    public GameObject hpbarBlock;
    public TextMeshProUGUI levelText;
    public TextMeshProUGUI hpBarText;

    public TextMeshProUGUI noteText;
    private bool isHide = false;

    private AnimateHelper animateHelper;
    private Vector3 topPosition, bottomPosition;

    private Dictionary<UnitStatusFXs, GameObject> statusData;
    private List<UnitStatusFXs> sortedStatus;
    
    private BattleUnit _unit;
    public BattleUnit unit
    {
        get { return _unit; }
        set
        {
             if (_unit == value) return;
                _unit = value;

                var data = value.LiveData();
                
                textName.text = value.UnitConfig.unitInfo.LocaleDisplayData.name;
                levelText.text = value.UnitConfig.star.ToString();

                textAtk.text = data.OriginalATK.ToString();
                if (data.OriginalATK < data.ATK)
                    textAtk.text += " <color=#00ff6d>+" + (data.ATK - data.OriginalATK) + "</color>";
                else if (data.OriginalATK > data.ATK)
                    textAtk.text += " <color=#ff001e>" + (data.ATK - data.OriginalATK) + "</color>";

                textHp.text = data.OriginalHP.ToString();
                if (data.OriginalHP < data.MaxHP)
                    textHp.text += " <color=#00ff6d>+" + (data.MaxHP - data.OriginalHP) + "</color>";
                else if (data.OriginalHP > data.MaxHP)
                    textHp.text += " <color=#ff001e>" + (data.MaxHP - data.OriginalHP) + "</color>";

                textSpd.text = data.OriginalSPD.ToString();
                if (data.OriginalSPD < data.SPD)
                    textSpd.text += " <color=#00ff6d>+" + (data.SPD - data.OriginalSPD) + "</color>";
                else if (data.OriginalSPD > data.SPD)
                    textSpd.text += " <color=#ff001e>" + (data.SPD - data.OriginalSPD) + "</color>";

                textEql.text = value.EQL.ToString();

                
                textAttackMode.text = unit.UnitConfig.unitInfo.action switch
                {
                    ActionType.BasicAtk => LanguageKeys.Single.Text(),
                    ActionType.Idle => LanguageKeys.Idle.Text(),
                    ActionType.Protector => LanguageKeys.CommonAttackModeProtector.Text(),
                    ActionType.CounterAttack => LanguageKeys.CommonAttackModeCounter.Text(),
                    ActionType.Heal => LanguageKeys.Heal.Text(),
                    ActionType.Special => LanguageKeys.CommonAttackModeSpecial.Text(),
                    _ => textAttackMode.text
                };
                
                
                hpBarText.text = data.LiveHP.ToString() + " / " + data.MaxHP.ToString();


                unitObj = Instantiate(skeletonUnitPrefab, new Vector3(0f, 0f, 0f), Quaternion.identity);
                unitObj.transform.SetParent(unitTrans);
                unitObj.transform.localScale = new Vector3((value.isEnemy ? 1 : -1) * 1.5f, 1.5f);
                if (unitObj.TryGetComponent(out RectTransform unitObjRect))
                {
                    unitObjRect.sizeDelta = Vector2.zero;
                }

                
                if (unit.UnitConfig.unitInfo.id == "M-12")
                {
                    unitObj.transform.localScale = new Vector3((value.isEnemy ? 1 : -1) * 1.2f, 1.2f);
                }

                var unitRT = unitObj.GetComponent<RectTransform>();
                unitRT.anchoredPosition = new Vector2(-10f, -119f);

                skeletonUnit = unitObj.GetComponent<SkeletonGraphic>();


                StartCoroutine(Common.loadSkeleton(value.UnitConfig.unitInfo.skeletonAssetUri, skeletonLoaded));

                setHP(data);
                setStatus(unit.ApplyingStatusFxs.Keys.ToList());

                if (Common.gameConfig.Debug) noteText.text = data.note;
        }
    }


    private void Update()
    {
        if (animateHelper == null) return;
        if (animateHelper.update())
        {
            Common.setObjOpacity(detailBox, isHide ? 1.0f - animateHelper.percent : animateHelper.percent);
            detailGO.transform.position = animateHelper.valuePosition;
        }
        else
        {
            Common.setObjOpacity(detailBox, isHide ? 0 : 1.0f);
            detailGO.transform.position = isHide ? bottomPosition : topPosition;
            animateHelper = null;
            if (isHide) Destroy(gameObject);
        }
    }

    #region setData

    public void setHP(UnitLiveData data)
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
        hpbar.transform.localPosition = new Vector3(-281.5f * (1.0f - hpPercent), 0);
        hpbarBlock.transform.localPosition = new Vector3(-281.5f * (1.0f - blockPercent), 0);
    }
    public void setStatus(List<UnitStatusFXs> status)
    {
        foreach (var item in status)
        {
            addStatus(item, true, false);
        }

        refreshStatusPosition();
    }
    private void skeletonLoaded(String asset, String data, SkeletonDataAsset skeletonDataAsset)
        {
            skeletonUnit.skeletonDataAsset = skeletonDataAsset;

            var animName = "idle";
            var animations = skeletonDataAsset.GetSkeletonData(false).Animations.ToList();
            foreach (var item in animations)
            {
                if (item.Name.ToLower().Contains("idle"))
                {
                    animName = item.Name;
                    break;
                }
            }

            skeletonUnit.AnimationState.SetAnimation(0, animName, true);
            if (unit.IsDead) skeletonUnit.AnimationState.SetEmptyAnimation(0, 0);
            
            imgElement.sprite = elementSprites[(int)unit.UnitConfig.unitInfo.element - 1];
        }
    private void loadedImage(string image, string data, Sprite sprite)
    {
        var statusInt = int.Parse(data);
        var status = (UnitStatusFXs)statusInt;
        var obj = statusData[status];
        obj.transform.localScale = new Vector3(1.0f, 1.0f, 1.0f);
        obj.SetActive(true);
        obj.GetComponent<Image>().sprite = sprite;
    }
    #endregion

    #region support
    public void addStatus(UnitStatusFXs status, bool isAdd, bool autoRefresh = true)
    {
        if (statusData == null)
        {
            statusData = new Dictionary<UnitStatusFXs, GameObject>();
            sortedStatus = new List<UnitStatusFXs>();
        }

        if (!isAdd)
        {
            if (!statusData.ContainsKey(status)) return;
            var obj1 = statusData[status];
            sortedStatus.Remove(status);
            statusData.Remove(status);
            obj1.SetActive(false);
            Destroy(obj1);
            refreshStatusPosition();
            return;
        }

        if (statusData.ContainsKey(status)) return;

        var statusRs = Common.unitInfoData.status.Where(x => x.type == status).ToList();

        if (statusRs.Count == 0) return;

        var statusObj = statusRs.First();



        var obj = Common.duplicateObject(statusFX);
        obj.transform.SetParent(statusFX.transform.parent);


        statusData.Add(status, obj);
        if (statusObj.buff) sortedStatus.Insert(0, status);
        else sortedStatus.Add(status);

        var icon = "Startus FX/" + statusObj.id + ".png";

        StartCoroutine(Common.loadSprite(icon, ((int)status) + "", loadedImage));

        if (autoRefresh) refreshStatusPosition();
    }
    
    public void refreshStatusPosition()
    {
        if (statusData == null)
        {
            statusData = new Dictionary<UnitStatusFXs, GameObject>();
            sortedStatus = new List<UnitStatusFXs>();
        }

        var counter = sortedStatus.Count;
        var isOdd = counter % 2 != 0;

        var spacing = 41f;
        var list = new List<float>();

        if (isOdd) list.Add(0);

        for (var x = 0; x < (isOdd ? (counter - 1) / 2 : counter / 2); x++)
        {
            if (isOdd)
            {
                list.Add(spacing * (x + 1));
                list.Add(-spacing * (x + 1));
            }
            else
            {
                list.Add(20.5f + (spacing * x));
                list.Add(-(20.5f + (spacing * x)));
            }
        }

        list.Sort();

        for (var i = 0; i < list.Count; i++)
        {
            statusData[sortedStatus[i]].transform.localPosition =
                new Vector3(list[i], statusFX.transform.localPosition.y);
        }
    }
    public void Show(BattleUnit unit, Vector3 unitPosition)
    {
        isHide = false;
        Common.setObjOpacity(detailBox, 0);
        this.unit = unit;

        var isAtRightSide = _unit.CurrentCell.location.X > 0;

        topPosition = Camera.main.WorldToScreenPoint(unitPosition + new Vector3(isAtRightSide ? -3.2f : 3.2f, 0));
        topPosition = new Vector3(topPosition.x, detailGO.transform.position.y + 50f);

        bottomPosition = new Vector3(topPosition.x + (isAtRightSide ? 1 : -1) * 25.0f, topPosition.y);
        animateHelper = new AnimateHelper(0.5f, bottomPosition, topPosition, AnimateHelperType.Position,
            AnimateHelperCurveType.EasyOut);
    }
    public void Close()
    {
        unit.CurrentCell.State = BattleCellState.Normal;
        dispose();
        Destroy(this.gameObject);
    }
    public void dispose()
    {
        isHide = true;
        animateHelper = new AnimateHelper(0.5f, topPosition, bottomPosition, AnimateHelperType.Position,
            AnimateHelperCurveType.EasyOut);
    }
   
    #endregion
}
}