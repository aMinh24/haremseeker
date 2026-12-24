using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using System;
using System.Linq;
using Game.Modals.BrokkrForge;
using Newtonsoft.Json;
using TMPro;
using UnityEngine.UI;
using HaremSeeker.Contracts;

public class SlotInfoUnit : MonoBehaviour
{
    public List<SlotGearItem> SlotGearItems = new List<SlotGearItem>();
    public List<SlotCardItem> SlotCardItems = new List<SlotCardItem>();

    public List<RpcGearLevel> rpcGearLevels;
    [Header("Prefabs Gear")]
    public GameObject gearPrefabs;
    public Transform gearTransform;

    [Header("Prefabs Rune")]
    public GameObject cardPrefabs;
    public Transform cardTransform;

    [Header("Unit detail UI (Info)")]
    public Image imgAvatar;
    [SerializeField] public TextMeshProUGUI textAtk;
    [SerializeField] public TextMeshProUGUI textHp;
    [SerializeField] public TextMeshProUGUI textSpd;
    [SerializeField] public TextMeshProUGUI textEql;

    [Header("Gear info popup")]
    public GearInfoPopup gearInfoPopup;

    [Header("Card info popup")]
    public CardInfoPopup cardInfoPopup;

    public UnitConfig unitConfig;
    public CardConfig cardConfig;

    public int unitIndex;

    public GridLayoutGroup cardGridLayout;
    
    private void Awake()
    {
        // var infoPopupCanvas = gearInfoPopup.AddComponent<Canvas>();
        // infoPopupCanvas.overrideSorting = true;
        // infoPopupCanvas.sortingLayerName = "Modals";
        // infoPopupCanvas.sortingOrder = 5;
    }
    private readonly Dictionary<string, GearUpgradeValidationResult> _gearValidateItems = new Dictionary<string, GearUpgradeValidationResult>();

    public void SetData(RpcResource unitResource, List<RpcResourceUnitCard> cardList, List<RpcGearLevel> upgradedGearList)
    {
        StartCoroutine(Common.RenderUnitAvatar(unitResource.ResourceId, imgAvatar));
        // unitConfig = Common.gameConfig.Units.Where(x => x.unitInfo.id == unitResource.ResourceId).First();
        var unitInfo = Common.unitInfoData.unit.ToList().Find(unit => unit.id == unitResource.ResourceId);
        unitConfig = new UnitConfig(unitResource, unitInfo);
        
        textAtk.text = unitConfig.unitInfo.atk.ToString();
        textHp.text = unitConfig.unitInfo.hp.ToString();
        textSpd.text = unitConfig.unitInfo.spd.ToString();
        textEql.text = unitConfig.unitInfo.eql.ToString();


        // gear
        if (SlotGearItems.Count > 0)
        {
            SlotGearItems.ForEach(gearItem =>
            {
                Destroy(gearItem.gameObject);
            });

            SlotGearItems.Clear();
        }
        foreach (var gearId in unitConfig.unitInfo.gears)
        {
            _gearValidateItems[gearId] = GameStorage.ValidateGearUpgrade(unitConfig, gearId);

            var slotGearItem = Instantiate(gearPrefabs, gearTransform).GetComponent<SlotGearItem>();
            slotGearItem.gameObject.SetActive(true);
            var gearLevel = upgradedGearList.Find(gear => gear.GearId == gearId)?.Level ?? 0;

            slotGearItem.SetData(gearId, gearLevel);
            // slotGearItem.OnGearHoveringIn = item => ToggleGearHover(true, item);
            // slotGearItem.OnGearHoveringOut = item => ToggleGearHover(false, item);

            slotGearItem.GetGearValidateDelegate = GetGearValidateDelegate;
            SlotGearItems.Add(slotGearItem);
        }

        // card 
        if (SlotCardItems.Count > 0)
        {
            SlotCardItems.ForEach(gearItem =>
            {
                Destroy(gearItem.gameObject);
            });

            SlotCardItems.Clear();
        }

        if (cardList.Count > 4)
        {
            cardGridLayout.spacing = new Vector2(0,-54);
        }
        else
        {
            cardGridLayout.spacing = new Vector2(0,5);
        }

        for (var index = 0; index < cardList.Count; index++)
        {
            var card = cardList[index];
            
            var slotCardItem = Instantiate(cardPrefabs, cardTransform).GetComponent<SlotCardItem>();
            slotCardItem.gameObject.SetActive(true);

            slotCardItem.unitIndex = unitIndex;
            slotCardItem.cardIndex = index;
            
            var cardId = card.Id + "|" + card.ResourceId;
            var cardInfo = CardInfo.init(cardId);

            cardConfig = new CardConfig(cardInfo);
            slotCardItem.cardConfig = cardConfig;

            // slotCardItem.OnHoverIn = item => ToggleCardHover(true, slotCardItem);
            // slotCardItem.OnHoverOut = item => ToggleCardHover(false, slotCardItem);

            SlotCardItems.Add(slotCardItem);
        }
    }


    private void ToggleGearHover(bool isHovering, SlotGearItem gear)
    {
        if (isHovering)
        {
            gearInfoPopup.GetGearValidateDelegate = gear.GetGearValidateDelegate;

            if (!gearInfoPopup.gameObject.activeSelf)
            {
                gearInfoPopup.gameObject.SetActive(true);
            }

            gearInfoPopup.ShowInfo(gear.id, (RectTransform)gear.transform);
        }
        else
        {
            gearInfoPopup.Hide();
        }
    }

    private GearUpgradeValidationResult GetGearValidateDelegate(string gearId)
    {
        return _gearValidateItems[gearId];
    }
    
    private void ToggleCardHover(bool isHovering, SlotCardItem cardItem)
    {
        if (isHovering)
        {
            if (!cardInfoPopup.gameObject.activeSelf)
            {
                cardInfoPopup.gameObject.SetActive(true);
            }

            cardInfoPopup.cardConfig = cardItem.cardConfig;

            var rt = cardInfoPopup.GetComponent<RectTransform>();
            
            rt.localPosition = new Vector3(
                cardItem.GetComponent<RectTransform>().localPosition.x  + cardItem.GetComponent<RectTransform>().sizeDelta.x,
                cardItem.GetComponent<RectTransform>().localPosition.y ,
                cardItem.GetComponent<RectTransform>().localPosition.z
            );
            
            Logger.Info("position ", JsonConvert.SerializeObject(cardItem.GetComponent<RectTransform>().position.x));
            Logger.Info("position ", JsonConvert.SerializeObject(cardItem.GetComponent<RectTransform>().position.y));
        }
        else
        {
            cardInfoPopup.Clear();
            cardInfoPopup.gameObject.SetActive(false);
        }
    }
}
