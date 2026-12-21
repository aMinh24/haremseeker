using System.Collections;
using System.Collections.Generic;
using System.Linq;
using DG.Tweening;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class RuneMPDetail : MonoBehaviour
{

	[SerializeField] public TextMeshProUGUI nameTMP;
	[SerializeField] public TextMeshProUGUI idTMP;
	[SerializeField] public TextMeshProUGUI powerTMP;

	[SerializeField] public TextMeshProUGUI unitNameTMP;
	[SerializeField] public TextMeshProUGUI terrainNameTMP;

	[SerializeField] public TextMeshProUGUI unitCoverNameTMP;
	[SerializeField] public TextMeshProUGUI terrainCoverNameTMP;

	public Image unitImage;
	public Image terrainImage;

	public Image unitCoverImage;
	public Image terrainCoverImage;

	[SerializeField] public Transform historiesTrans;
	[SerializeField] public GameObject historyPrefab;

	public List<GameObject> unitStars;
	public List<GameObject> terrainStars;

	private Marketplace marketplace;


	private RuneMPConfig _runeMPConfig;
	public RuneMPConfig runeMPConfig
	{
		get { return _runeMPConfig; }
		set
		{
			_runeMPConfig = value;

			UnitShard unitShard = Common.RuneInfoData.unitShards.Where(x => x.id == value.runeMPInfo.unitShard).First();
			TerrainShard terrainShard = Common.RuneInfoData.terrainShards.Where(x => x.id == value.runeMPInfo.terrainShard).First();

			unitNameTMP.text = unitShard.name;
			terrainNameTMP.text = terrainShard.name;

			unitCoverNameTMP.text = unitShard.name;
			terrainCoverNameTMP.text = terrainShard.name;

			idTMP.text = value.runeMPInfo.id;
			nameTMP.text = "RUNE - " + value.runeMPInfo.id;
			StartCoroutine(Common.loadSprite(unitShard.icon, loadedImage));
			StartCoroutine(Common.loadSprite(terrainShard.icon, loadedImage));

			setStars(true, unitShard.star);
			setStars(false, terrainShard.star);

			for (int i = 0; i < value.runeMPInfo.histories.Count; i++)
			{
				string historyId = value.runeMPInfo.histories[i];
				HistoryInfo history = Common.marketplaceInfoData.histories.Where(x => x.id == historyId).First();
				HistoryRenderer(history);
			}
		}
	}

	// Start is called before the first frame update
	private void Start()
	{
		Transform canvas = transform.root;
		Transform marketTrans = canvas.Find("MarketplaceBG(Clone)");
		if (marketTrans == null) return;
		marketplace = marketTrans.GetComponent<Marketplace>();

		RectTransform rt = marketplace.scrollView.GetComponent<RectTransform>();
		rt.anchoredPosition = new Vector3(116.55f, -500f, -1.590003f);

		StartCoroutine(IE_Anim(rt, true));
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

	private void setStars(bool isUnit, int stars)
	{
		if (stars == 3) return;
		var list = isUnit ? unitStars : terrainStars;
		list[2].SetActive(false);
		if (stars == 2) return;
		list[1].SetActive(false);
	}

	private void HistoryRenderer(HistoryInfo history)
	{
		GameObject historyObj = Instantiate(historyPrefab);
		historyObj.transform.SetParent(historiesTrans);
		historyObj.transform.localScale = new Vector3(1f, 1f, 1f);

		HistoryMPItem gearDetail = historyObj.transform.GetComponent<HistoryMPItem>();
		gearDetail.history = history;
	}

	private void loadedImage(string image, string data, Sprite sprite)
	{
		if (image.Contains("/Terrain"))
		{
			SetImage(terrainImage, sprite);
			SetImage(terrainCoverImage, sprite);
		}
		else
		{
			SetImage(unitImage, sprite);
			SetImage(unitCoverImage, sprite);
		}
	}

	private void SetImage(Image img, Sprite sprite)
	{
		img.gameObject.SetActive(true);
		img.sprite = sprite;
		img.color = Color.white;
		img.SetNativeSize();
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
}
