using System;
using System.Collections;
using System.Collections.Generic;
using Spine.Unity;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class ArenaModeLayoutItem : MonoBehaviour
{
	[SerializeField] public TextMeshProUGUI cardName;
	[SerializeField] private TextMeshProUGUI _skull;
	[SerializeField] private ContentFitterRefresh _refresh;
	[SerializeField] public Image imgElement;
	[SerializeField]  public List<Sprite> elementSprites;
	
	public Action<UnitConfig> onDeselect = null;

	[SerializeField] public Transform unitSkeletonTrans;
	[SerializeField] private GameObject skeletonUnitPrefab;
	private SkeletonGraphic _skeletonGraphic = null;
	
	#region UI

	[SerializeField] private Sprite _startIdle;
	[SerializeField] private Sprite _startActive;
	[SerializeField] private List<Image> _startCurrent = new List<Image>();
	#endregion
	private UnitConfig _unitConfig;
	public UnitConfig unitConfig
	{
		get { return _unitConfig; }
		set
		{
			_unitConfig = value;
			RenderUnit();
		}
	}
private void OnEnable() {
	RenderUnit();
}
private void OnDisable() {
	if (_skeletonGraphic != null)
		{
			Destroy(_skeletonGraphic.gameObject);
		}
}
	public void Deselect()
	{
		if (unitConfig == null) return;
		onDeselect?.Invoke(unitConfig);
	}

	private void RenderSkeleton(UnitInfo unitMPInfo)
	{
		if(gameObject.activeInHierarchy){
		StartCoroutine(Common.loadSkeleton(unitMPInfo.skeletonAssetUri, (asset, data, skeletonDataAsset) =>
		{
			StartCoroutine(IE_LoadSkeleton(skeletonDataAsset));
		}));
		}
	}

	private void RenderUnit()
	{
		if (_unitConfig == null)
		{
			gameObject.SetActive(false);
			return;
		}
		for(int i = 0 ; i < unitSkeletonTrans.childCount; i++){
			Transform skeleton = unitSkeletonTrans.GetChild(i);
			if(skeleton.name.Contains("Clone")){
				Destroy(skeleton.gameObject);
			}
		}
		if (_skeletonGraphic != null)
		{
			Destroy(_skeletonGraphic.gameObject);
		}
		gameObject.SetActive(true);
		cardName.text = _unitConfig.unitInfo.LocaleDisplayData.name;
		if(_skull != null)
		_skull.text = _unitConfig.cardLoaded.ToString() +  "/" + _unitConfig.unitInfo.liveStat2(_unitConfig.resource.Id)["eql"];
		if(_refresh != null)
		_refresh.RefreshContentFitters();
		imgElement.sprite = elementSprites[(int)_unitConfig.unitInfo.element - 1];
		
		RenderSkeleton(_unitConfig.unitInfo);
		
		//render Start by level
		foreach (var item in _startCurrent)
		{
			item.sprite = _startIdle;
		}

		for (int i = 0; i < _unitConfig.star; i++)
		{
			_startCurrent[i].sprite = _startActive;
		}
	}

	private IEnumerator IE_LoadSkeleton(SkeletonDataAsset asset)
	{
		var unitObj = Instantiate(skeletonUnitPrefab, unitSkeletonTrans.transform);
		unitObj.transform.localScale = new Vector3(0.65f, 0.65f, 0.65f);
		RectTransform unitRT = unitObj.GetComponent<RectTransform>();
		//unitRT.anchoredPosition = new Vector3(-0.04116821f, -0.2009125f,0f);
		unitRT.transform.localPosition = new Vector3(-0.04116821f, -0.2009125f, 0f);
		_skeletonGraphic = unitObj.GetComponent<SkeletonGraphic>();

		var unitSA = new SpineAnimator(asset, this.transform, true);
		unitSA.SetAnimation("idle");
		unitSA.setSkin(0);
		unitSA.Reload();
		
        _skeletonGraphic.skeletonDataAsset = unitSA.skeletonDataAsset;
        var animName = unitSA.skeletonAnimation.AnimationState.ToString();
        _skeletonGraphic.AnimationState.SetAnimation(0, animName, true);

        yield return new WaitForEndOfFrame();
	}

}
