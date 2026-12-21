using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using DG.Tweening;
using Game;
using Spine.Unity;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class UnitMPDetail : MonoBehaviour
{
	[SerializeField] public TextMeshProUGUI nameTMP;
	[SerializeField] public TextMeshProUGUI idTMP;
	[SerializeField] public TextMeshProUGUI powerTMP;
	[SerializeField] public TextMeshProUGUI levelTMP;
	[SerializeField] public TextMeshProUGUI elementTMP;

	[SerializeField] public TextMeshProUGUI heroStoryTMP;



	[SerializeField] public TextMeshProUGUI atkTMP;
	[SerializeField] public TextMeshProUGUI hpTMP;
	[SerializeField] public TextMeshProUGUI spdTMP;
	[SerializeField] public TextMeshProUGUI eqlTMP;
	[SerializeField] public TextMeshProUGUI attackTypeTMP;


	[SerializeField] public TextMeshProUGUI priceTMP;

	[SerializeField] private GameObject skeletonUnitPrefab;
	[SerializeField] private Transform unitTrans;
	private SkeletonGraphic skeletonUnit;
	private SpineAnimator unitSA;
	private GameObject unitObj;
	private string animName = null;

	public List<UnitDetailRune> runes;

	[SerializeField] public Transform runesTrans;
	[SerializeField] public GameObject runePrefab;


	[SerializeField] public Transform gearsTrans;
	[SerializeField] public GameObject gearPrefab;


	[SerializeField] public Transform historiesTrans;
	[SerializeField] public GameObject historyPrefab;


	private Marketplace marketplace;

	private UnitMPConfig _unitMPConfig;
	public UnitMPConfig unitMPConfig
	{
		get { return _unitMPConfig; }
		set
		{
			_unitMPConfig = value;

			UnitInfo unit = Common.unitInfoData.unitEnemyTroop.Where(x => x.id == value.unitMPInfo.unitId).First();

			idTMP.text = value.unitMPInfo.id;
			nameTMP.text = unit.LocaleDisplayData.name;
			powerTMP.text = value.unitMPInfo.power.ToString();
			levelTMP.text = value.unitMPInfo.level.ToString();
			priceTMP.text = value.unitMPInfo.price.ToString();

			atkTMP.text = unit.atk.ToString();
			hpTMP.text = unit.hp.ToString();
			spdTMP.text = unit.spd.ToString();
			eqlTMP.text = unit.eql.ToString();
			attackTypeTMP.text = unit.action == ActionType.BasicAtk ? "AUTO" : "NORMAL";

			heroStoryTMP.text = unit?.story;

			switch (unit.element)
			{
				case ElementType.Earth:
					elementTMP.text = "Terra"; // Water
					break;
				case ElementType.Water:
					elementTMP.text = "Aqua"; // Earth
					break;
				case ElementType.Fire:
					elementTMP.text = "Ignis"; //Fire
					break;
				case ElementType.Wind:
					elementTMP.text = "Acer"; // Wind
					break;
			}

			for (int i = 0; i < unit.skills.Count; i++)
			{
				var runeId = unit.skills[i];
				var skill = Common.unitInfoData.unitSkills.Where(x => x.id == runeId).First();
				SkillRenderer(skill);
			}

            for (int i = 0; i < unit.gears.Count; i++)
            {
                string gearId = unit.gears[i];
                GearInfo gear = Common.marketplaceInfoData.gears.Where(x => x.id == gearId).First();

                GearRenderer(gear);
            }

            for (int i = 0; i < value.unitMPInfo.histories.Count; i++)
			{
				string historyId = value.unitMPInfo.histories[i];
				HistoryInfo history = Common.marketplaceInfoData.histories.Where(x => x.id == historyId).First();
				HistoryRenderer(history);
			}
		}
	}

	// Start is called before the first frame update
	private void Start()
	{
		UnitInfo unit = Common.unitInfoData.unitEnemyTroop.Where(x => x.id == unitMPConfig.unitMPInfo.unitId).First();
		if (unit == null) return;
		SkeletonLoaded(unit);

		Transform canvas = transform.root;
		Transform marketTrans = canvas.Find("MarketplaceBG(Clone)");
		if (marketTrans == null) return;
		marketplace = marketTrans.GetComponent<Marketplace>();

		RectTransform unitRT = marketplace.scrollView.GetComponent<RectTransform>();
		unitRT.anchoredPosition = new Vector3(116.55f, -500f, -1.590003f);

		StartCoroutine(IE_Anim(unitRT, true));
		ResetContentViewPos();
	}

	private void ResetContentViewPos()
	{
		ContentSizeFitter fitter = GetComponent<ContentSizeFitter>();
		VerticalLayoutGroup vertical = gameObject.AddComponent<VerticalLayoutGroup>();

		if (fitter.verticalFit != ContentSizeFitter.FitMode.MinSize)
		{
			fitter.verticalFit = ContentSizeFitter.FitMode.MinSize;
			vertical.padding.bottom = 60;

		}
	}

	// Update is called once per frame
	private void Update()
	{

	}

	private IEnumerator IE_Anim(RectTransform rt, bool isOpen = false)
	{
		if (rt != null)
		{
			Vector3 offsetPos = rt.anchoredPosition;
			float rtPosY = -30f;
			offsetPos.y = rtPosY;
			Tween infoTween = rt.DOAnchorPos(offsetPos, 0.2f).SetEase(Ease.OutQuad);
			yield return infoTween.WaitForCompletion();

		}
	}


	private void HistoryRenderer(HistoryInfo history)
	{
		GameObject historyObj = Instantiate(historyPrefab);
		historyObj.transform.SetParent(historiesTrans);
		historyObj.transform.localScale = new Vector3(1f, 1f, 1f);

		HistoryMPItem gearDetail = historyObj.transform.GetComponent<HistoryMPItem>();
		gearDetail.history = history;
	}

	private void GearRenderer(GearInfo gear)
	{
		GameObject gearObj = Instantiate(gearPrefab);
		gearObj.transform.SetParent(gearsTrans);
		gearObj.transform.localScale = new Vector3(1f, 1f, 1f);

		GearItem gearDetail = gearObj.transform.GetComponent<GearItem>();
		gearDetail.gearInfo = gear;
	}

	private void SkillRenderer(UnitSkill skill)
	{
		GameObject runeObj = Instantiate(runePrefab);
		runeObj.transform.SetParent(runesTrans);
		runeObj.transform.localScale = new Vector3(1f, 1f, 1f);

		UnitDetailRune runeDetail = runeObj.transform.GetComponent<UnitDetailRune>();
		runeDetail.unitRune = skill;
	}

	private void SkeletonLoaded(UnitInfo unitMPInfo)
	{
		StartCoroutine(Common.loadSkeleton(unitMPInfo.skeletonAssetUri, skeletonLoaded));
	}

	private void skeletonLoaded(String asset, String data, SkeletonDataAsset skeletonDataAsset)
	{
		//Debug.Log(skeletonDataAsset);
		StartCoroutine(IE_LoadSkeleton(skeletonDataAsset));
	}


	private IEnumerator IE_LoadSkeleton(SkeletonDataAsset asset)
	{
		yield return new WaitForEndOfFrame();
		unitObj = Instantiate(skeletonUnitPrefab);
		unitObj.transform.SetParent(unitTrans);
		unitObj.transform.localScale = new Vector3(2f, 2f, 2f);
		RectTransform unitRT = unitObj.GetComponent<RectTransform>();
		unitRT.anchoredPosition = new Vector3(0f, -180f, 0f);

		skeletonUnit = unitObj.GetComponent<SkeletonGraphic>();

		unitSA = new SpineAnimator(asset, this.transform, true);
		unitSA.SetAnimation("idle");
		unitSA.setSkin(0);
		unitSA.Reload();

		skeletonUnit.skeletonDataAsset = unitSA.skeletonDataAsset;

		skeletonUnit.AnimationState.TimeScale = 1f;
		animName = unitSA.skeletonAnimation.AnimationState.ToString();
		skeletonUnit.AnimationState.SetAnimation(0, animName, true);
		yield return new WaitForEndOfFrame();
	}
}
