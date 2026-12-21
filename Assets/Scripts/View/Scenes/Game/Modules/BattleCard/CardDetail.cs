using System;
using System.Collections.Generic;
using System.Linq;
using Newtonsoft.Json;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using Object = UnityEngine.Object;

namespace Game
{
    public class CardDetail : MonoBehaviour
    {

        public TextMeshProUGUI textName1;
        public TextMeshProUGUI textName2;

        public TextMeshProUGUI tmContentItem1;
        public TextMeshProUGUI tmContentItem2;
        public TextMeshProUGUI tmDesc1;
        public TextMeshProUGUI tmDesc2;

        public Image imgIcon1;
        public Image imgIcon2;

        public Image imgSkull1a;
        public Image imgSkull1b;
        public Image imgSkull1c;

        public Image imgSkull2a;
        public Image imgSkull2b;
        public Image imgSkull2c;
        
        [Header("Pos")]
        public float bottomOffsetY = 500f;
        public float bottomOffsetYTablet = 550f;
        public float bottomOffsetYFinal;

        private BattleCard _battleCard;
        [Header("Prefab")] public CardDeskDetailDescText prefabDescStatusFx;
        public Transform parentDetailRune_1;
        public Transform parentDetailRune_2;
    
        [HideInInspector]
        public BattleCard battleCard
        {
            get { return _battleCard; }
            set
            {
                _battleCard = value;

                cardConfig = value.cardConfig;

                imgIcon1.sprite = value.spriteIcon1.sprite;
                imgIcon2.sprite = value.spriteIcon2.sprite;
            }
        }

        private CardConfig _cardConfig;

        [HideInInspector]
        public CardConfig cardConfig
        {
            get { return _cardConfig; }
            set
            {
                _cardConfig = value;

                textName1.text = value.cardInfo.unitShard.LocaleDisplayData.name;
                textName2.text = value.cardInfo.terrainShard.LocaleDisplayData.name;
                tmDesc1.text = value.cardInfo.unitShard.note;
                tmDesc2.text = value.cardInfo.terrainShard.note;

                SetStars(true, value.cardInfo.unitShard.star);
                SetStars(false, value.cardInfo.terrainShard.star);

                AddText(true, value.cardInfo.unitShard.LocaleDisplayData.desc);
                AddText(false, value.cardInfo.terrainShard.LocaleDisplayData.desc);


                #region unique status ID and render
                var uniqueStatusUnitDetails = value.cardInfo.unitShard.statusDetails
                    .GroupBy(status => status.id)
                    .Select(group => group.First()) // Chỉ lấy phần tử đầu tiên của mỗi nhóm có id trùng nhau
                    .ToList();
                foreach (var status in uniqueStatusUnitDetails)
                {
                    setDataStatusFx(parentDetailRune_1,status.id,$"<color=#E88931>{status.LocaleDisplayData.name}</color>: {status.LocaleDisplayData.desc}");
                }
                
                var uniqueStatusCardDetails = value.cardInfo.terrainShard.statusDetails
                    .GroupBy(status => status.id)
                    .Select(group => group.First()) // Chỉ lấy phần tử đầu tiên của mỗi nhóm có id trùng nhau
                    .ToList();
                foreach (var status in uniqueStatusCardDetails)
                {
                    setDataStatusFx(parentDetailRune_2,status.id,$"<color=#E88931>{status.LocaleDisplayData.name}</color>: {status.LocaleDisplayData.desc}");
                }
                #endregion
                
                
                // HoaiNam: Rune effects
                {
                    var terrainRuneEffectDesc = Common.GetRuneEffectDesc(value.cardInfo.terrainShard.id);
                    if (terrainRuneEffectDesc.Length > 0)
                    {
                        var itemFx = Instantiate(prefabDescStatusFx, parentDetailRune_2);
                        itemFx.gameObject.SetActive(true);
                        itemFx.Render(null,terrainRuneEffectDesc);
                        if (itemFx.TryGetComponent(out HorizontalLayoutGroup horizontalGr))
                        {
                            horizontalGr.padding.left = 50;
                        }
                    }
                    
                    var unitRuneEffectDesc = Common.GetRuneEffectDesc(value.cardInfo.unitShard.id);
                    if (unitRuneEffectDesc.Length > 0)
                    {
                        var itemFx = Instantiate(prefabDescStatusFx, parentDetailRune_1);
                        itemFx.gameObject.SetActive(true);
                        itemFx.Render(null,unitRuneEffectDesc);
                        if (itemFx.TryGetComponent(out HorizontalLayoutGroup horizontalGr))
                        {
                            horizontalGr.padding.left = 50;
                        }
                    }
                }
                
                //refresh size rectTransform
                if (parentDetailRune_1.TryGetComponent(out ContentFitterRefresh refresh1))
                { 
                    refresh1.RefreshContentFitters();
                }
                if (parentDetailRune_2.TryGetComponent(out ContentFitterRefresh refresh2))
                { 
                    refresh2.RefreshContentFitters();
                }
            }
        }


        private bool isDispose = false;


        private AnimateHelper animateHelper;
        private Vector3 topPosition, bottomPosition;
        private RectTransform detailRT;

        //============

        private void Awake()
        {
            bottomOffsetYFinal = Common.IsTablet ? bottomOffsetYTablet : bottomOffsetY;
        }

        private void Start()
        {
            Common.setObjOpacity(this.gameObject, 0);

            tmContentItem1.gameObject.SetActive(false);
            tmContentItem2.gameObject.SetActive(false);

            var canvas = transform.Find("Canvas").GetComponent<Canvas>();
            detailRT = canvas.transform.Find("Details").GetComponent<RectTransform>();

            var posIndexes = new List<float>() { 302, 185, -193, -306 };
            detailRT.anchoredPosition3D = new Vector3(posIndexes[_battleCard.cardPosition], bottomOffsetYFinal);

            topPosition = detailRT.position;
            bottomPosition = new Vector3(topPosition.x, topPosition.y - 25f);
            detailRT.position = bottomPosition;

            animateHelper = new AnimateHelper(0.5f, bottomPosition, topPosition, AnimateHelperType.Position,
                AnimateHelperCurveType.EasyOut);
        }


        private void Update()
        {
            if (animateHelper == null) return;
            if (animateHelper.update())
            {
                Common.setObjOpacity(this.gameObject, isDispose ? 1.0f - animateHelper.percent : animateHelper.percent);
                detailRT.position = animateHelper.valuePosition;
            }
            else
            {
                Common.setObjOpacity(this.gameObject, isDispose ? 0 : 1.0f);
                detailRT.position = isDispose ? bottomPosition : topPosition;
                animateHelper = null;
                if (isDispose) Destroy(gameObject);
            }
        }

        //===========

        private void AddText(bool isUnit, String content)
        {
            var objgameObject = Object.Instantiate(isUnit ? tmContentItem1.gameObject : tmContentItem2.gameObject,
                Vector3.zero, Quaternion.identity) as GameObject;
            objgameObject.gameObject.SetActive(true);
            objgameObject.transform.SetParent(
                isUnit ? tmContentItem1.transform.parent : tmContentItem2.transform.parent);
            objgameObject.transform.localScale = tmContentItem1.transform.localScale;
            objgameObject.GetComponent<TextMeshProUGUI>().text = content;
        }

        public void Dispose()
        {
            isDispose = true;
            animateHelper = new AnimateHelper(0.3f, topPosition, bottomPosition, AnimateHelperType.Position,
                AnimateHelperCurveType.EasyOut);
        }

        private void SetStars(bool isUnit, int stars)
        {
            if (stars == 1) return;

            if (isUnit) imgSkull1b.sprite = imgSkull1a.sprite;
            else imgSkull2b.sprite = imgSkull2a.sprite;

            if (stars == 2) return;

            if (isUnit) imgSkull1c.sprite = imgSkull1a.sprite;
            else imgSkull2c.sprite = imgSkull1a.sprite;
        }

        private void setDataStatusFx(Transform parent, string id, string content)
        {
            CardDeskDetailDescText detailStatus = Instantiate(prefabDescStatusFx, parent);
            detailStatus.gameObject.SetActive(true);
            detailStatus.Render(id,content);
        }
       

    }
}
