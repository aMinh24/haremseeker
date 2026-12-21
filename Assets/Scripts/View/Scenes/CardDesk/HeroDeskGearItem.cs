using System;
using System.Collections.Generic;
using System.Linq;
using Game.Modals.BrokkrForge;
using Newtonsoft.Json;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

public class HeroDeskGearItem : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler
{
    [Header("UI")]
    public Sprite itemDefaultBg;
    public Sprite itemUpgradeBg;
    public GameObject AlertIcon;
    public GameObject Wrapper;
    public Image gearImg;
    public GameObject LevelBadge;
    public List<Sprite> gearLevelList;
    public List<Sprite> gearFrameList = new List<Sprite>();
    [SerializeField] public GameObject upgradeModal;

    public Image levelBadge;
    // private TextMeshProUGUI _levelBadgeText;
    public string imgUri;
    public string unitId;
    public string gearId;
    [HideInInspector] public HeroDesk.HeroDeskGetGearValidateDelegate GetGearValidateDelegate;

    public Action afterUpgrade = null;
    private void Awake() {
        // _levelBadgeText = LevelBadge.transform.GetComponentInChildren<TextMeshProUGUI>();
    }

    public void OnPointerEnter(PointerEventData eventData)
    {
        MouseMgr.SetCursor(1);
    }

    public void OnPointerExit(PointerEventData eventData)
    {
        if (!eventData.fullyExited) return;
        MouseMgr.SetCursor(0);
    }

    private void onImageLoaded(string image, string data, Sprite sprite)
    {
        gearImg.sprite = sprite;
        gearImg.color = Color.white;
        gearImg.preserveAspect=true;
    }
    
    public void RenderGear() 
    {
        StartCoroutine(Common.loadSprite(imgUri, imgUri, onImageLoaded));
        
        var gearValidateItem = GetGearValidateDelegate(gearId);
        var canUpgrade = !gearValidateItem.isMaxLevel;
        var isUpgradable = gearValidateItem.canUpgrade;

        LevelBadge.SetActive(gearValidateItem.level > 0);
        // _levelBadgeText.text = !canUpgrade ? "MAX" :  gearValidateItem.level.ToString();
        levelBadge.sprite = (gearLevelList != null && gearLevelList.Count > 0)
            ? ((gearValidateItem.level >= 0 && gearValidateItem.level < gearLevelList.Count) ? gearLevelList[gearValidateItem.level] : gearLevelList[0])
            : null;
        
        
        // var btnImg = GetComponent<Image>();
        print("gearValidateItem.level " + gearValidateItem.level.ToString());
        
        if (Wrapper != null && gearFrameList != null && gearFrameList.Count > 0)
        {
            Wrapper.GetComponent<Image>().sprite = (gearValidateItem.level >= 0 && gearValidateItem.level < gearFrameList.Count)
                ? gearFrameList[gearValidateItem.level]
                : gearFrameList[0];
        }
        
        AlertIcon.gameObject.SetActive(isUpgradable);


        // Reset listener
        var btn = GetComponent<Button>();
        btn.onClick.RemoveAllListeners();
        btn.onClick.AddListener(Upgrade);
    }

    public GameObject BrokkForgeModal;

    private void Upgrade()
    {
        // // get current gear level
        var gearValidateItem = GetGearValidateDelegate(gearId);
        var canUpgrade = !gearValidateItem.isMaxLevel;
        var isUpgradable = gearValidateItem.canUpgrade;
 
        if (!canUpgrade || !isUpgradable) return;
  
        // ModalController.Instance.OpenModal(upgradeModal, null, modal => {
        //     GearUpgradeModal gum = modal.GetComponent<GearUpgradeModal>();
        //     if (gum is null) return;
        //     gum.imgUri = "Assets/Images/" + imgUri;
        //     gum.gearId = gearId;
        //     gum.GetGearValidateDelegate = GetGearValidateDelegate;
        //     gum.afterUpgrade = (unitId) => {
        //         afterUpgrade?.Invoke();
        //     };
        //     gum.RenderGear();
        // });

        if (CardDesk.Instance != null && !CardDesk.Instance.IsValidCardEql()) return;

        // Common.LoadScene(
        //     GameScenes.BrokkForgeUI
        // );

        if (ModalController.Instance == null || BrokkForgeModal == null) return;
        ModalController.Instance.CloseModal();
        ModalController.Instance.OpenModal(BrokkForgeModal,
            modal =>
            {
                var ctrl = modal != null ? modal.GetComponent<BrokkrForgeController>() : null;
                if (ctrl == null) return;
                ctrl.gearId = gearId;
                ctrl.unitId = unitId;
            });
    }

    // private void SetIsUpgradable(bool isUpgradable) {
    //     var btnImg = Wrapper.GetComponent<Image>();
    //     switch (isUpgradable) {
    //         case true:
    //             btnImg.sprite = itemUpgradeBg;
    //             break;
    //         default: 
    //             btnImg.sprite = itemDefaultBg;
    //             break;
    //     }
    //     AlertIcon.gameObject.SetActive(isUpgradable);
    // }
}


