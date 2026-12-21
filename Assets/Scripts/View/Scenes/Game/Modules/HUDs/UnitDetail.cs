using System;
using System.Collections.Generic;
using System.Linq;
using Spine.Unity;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Game
{
    public interface IDetail
    {
        BattleUnit unit { get; set; }
        void Show(BattleUnit unit, Vector3 unitPosition);
        void Close();
    }

    public class UnitDetail : MonoBehaviour,IDetail
    {
        public Image imgElement;
        public GameObject arrow;
        public RectTransform detailRT;
        public TextMeshProUGUI textAtk;
        public TextMeshProUGUI textHp;
        public TextMeshProUGUI textSpd;
        public TextMeshProUGUI textEql;
        public TextMeshProUGUI textAttackMode;
        public TextMeshProUGUI textName;
        public GameObject detailBox;

    

        public List<UnitDetailRune> runes;
        // public VerticalLayoutGroup runesLayoutGroup;
        // public TMP_Text enemyDescText;
        // public RectTransform runeListBottomPadding;
        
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


        private BattleUnit _unit;

        public BattleUnit unit
        {
            get { return _unit; }
            set
            {
                if (_unit == value) return;
                _unit = value;

                displayNext(value);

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

                var unitRT = unitObj.GetComponent<RectTransform>();
                unitRT.anchoredPosition = new Vector2(-10f, -119f);

                skeletonUnit = unitObj.GetComponent<SkeletonGraphic>();


                StartCoroutine(Common.loadSkeleton(value.UnitConfig.unitInfo.skeletonAssetUri, skeletonLoaded));

                setHP(data);
                setStatus(unit.ApplyingStatusFxs.Keys.ToList());

                if (Common.gameConfig.Debug) noteText.text = data.note;
            }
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

            if (unit.isEnemy)
            {
                /*runes.ForEach(item =>
                {
                    item.gameObject.SetActive(false);
                    // item.unitRune = null;
                    // Get enemy json description
                });
                enemyDescText.gameObject.SetActive(true);
                var enemyDescConfig = Common.EnemyDescriptions.enemy.FirstOrDefault(u => u.id == unit.UnitConfig.unitInfo.id);
                enemyDescText.text = enemyDescConfig?.behaviorEng;*/
            }
            else
            {
                for (var i = 0; i < unit.UnitConfig.unitInfo.skills.Count; i++)
                {
                    var runeId = unit.UnitConfig.unitInfo.skills[i];
                    var unitRune = Common.unitInfoData.unitSkills.First(x => x.id == runeId);

                    var index = 0;
                    switch (unitRune.slot - 1)
                    {
                        case ((int)SkillType.Star):
                            index = 0;
                            break;
                        case ((int)SkillType.Moon):
                            index = 1;
                            break;
                        case ((int)SkillType.Sun):
                            index = 2;
                            break;
                    }

                    var runeItem = runes[index];
                    runeItem.unitRune = unitRune;
                }


            }

            /*// Set scroll distance so It will stop at the end of the last item
            {
                var totalChildInLayout = runesLayoutGroup.transform.childCount - 1; // skip the bottom padding
                var lastChildRectTransform = (runesLayoutGroup.transform.GetChild(totalChildInLayout - 1)) as RectTransform;

                runeListBottomPadding.sizeDelta = new(runeListBottomPadding.sizeDelta.x,
                    runes[^1].textDesc.rectTransform.sizeDelta.y + Mathf.Abs(runes[^1].textDesc.rectTransform.anchoredPosition.y)
                    - lastChildRectTransform.sizeDelta.y - runesLayoutGroup.spacing
                    );
            }*/

            imgElement.sprite = elementSprites[(int)unit.UnitConfig.unitInfo.element - 1];
        }

        private bool isHide = false;

        private AnimateHelper animateHelper;
        private Vector3 topPosition, bottomPosition;

        private Dictionary<UnitStatusFXs, GameObject> statusData;
        private List<UnitStatusFXs> sortedStatus;
        private IDetail _detailImplementation;

        //=====================

        private void Start()
        {
            // statusData = new Dictionary<UnitStatusFXs, GameObject>();
            // sortedStatus = new List<UnitStatusFXs>();
        }


        public void Show(BattleUnit unit, Vector3 unitPosition)
        {
            isHide = false;
            Common.setObjOpacity(detailBox, 0);
            this.unit = unit;

            var isAtRightSide = _unit.CurrentCell.location.X > 0;

            topPosition = Camera.main.WorldToScreenPoint(unitPosition + new Vector3(isAtRightSide ? -5f : 3.4f, 0));
            topPosition = new Vector3(topPosition.x, detailGO.transform.position.y + 50f);

            bottomPosition = new Vector3(topPosition.x + (isAtRightSide ? 1 : -1) * 20f, topPosition.y);
            animateHelper = new AnimateHelper(0.5f, bottomPosition, topPosition, AnimateHelperType.Position,
                AnimateHelperCurveType.EasyOut);
        }

        public void Close()
        {
            unit.CurrentCell.State = BattleCellState.Normal;
            dispose();
            Destroy(this.gameObject);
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

        //====================


       
        public void dispose()
        {
            isHide = true;
            animateHelper = new AnimateHelper(0.5f, topPosition, bottomPosition, AnimateHelperType.Position,
                AnimateHelperCurveType.EasyOut);
        }


        private void displayNext(BattleUnit obj)
        {
            var pvalue = (obj.isEnemy ? -1 : 1);

            var arrowRT = arrow.GetComponent<RectTransform>();
            var y = (obj.transform.position.y * 100f) - 40f;

            var arrowX = (pvalue * (detailRT.rect.width / 2.0f) * -1.0f) - (pvalue * 4.0f);
            arrowRT.anchoredPosition = new Vector2(arrowX, y);


            var scale = arrow.transform.localScale;
            scale.x = pvalue * -1.0f;
            arrow.transform.localScale = scale;
        }

        //percent = percentBlock + percentHP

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

        private void loadedImage(string image, string data, Sprite sprite)
        {
            var statusInt = int.Parse(data);
            var status = (UnitStatusFXs)statusInt;
            var obj = statusData[status];
            obj.transform.localScale = new Vector3(1.0f, 1.0f, 1.0f);
            obj.SetActive(true);
            obj.GetComponent<Image>().sprite = sprite;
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

        public void clearStatus()
        {
            foreach (var obj in statusData.Values)
            {
                obj.SetActive(false);
                Destroy(obj);
            }

            statusData.Clear();
            sortedStatus.Clear();

        }

    }
}
