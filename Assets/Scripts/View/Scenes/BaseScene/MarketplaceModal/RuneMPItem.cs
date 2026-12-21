using System.Collections.Generic;
using System.Linq;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

public class RuneMPItem : MonoBehaviour, IPointerEnterHandler, IPointerClickHandler, IPointerExitHandler
{
	[SerializeField] public TextMeshProUGUI idTMP;
	[SerializeField] public TextMeshProUGUI unitNameTMP;
	[SerializeField] public TextMeshProUGUI terrainNameTMP;

	[SerializeField] public TextMeshProUGUI starTMP;

	[SerializeField] public TextMeshProUGUI typeTMP;
	[SerializeField] public TextMeshProUGUI targetTMP;

	[SerializeField] public TextMeshProUGUI priceTMP;

	[SerializeField] private GameObject outlineObj;

	public Image unitImage;
	public Image terrainImage;
	public List<GameObject> unitStars;
	public List<GameObject> terrainStars;

	[SerializeField] private GameObject runeDetailScrollViewPrefab;
	private Marketplace marketplace;

	private RuneMPConfig _runeMPConfig;
	public RuneMPConfig runeMPConfig
	{
		get { return _runeMPConfig; }
		set
		{
			_runeMPConfig = value;

			idTMP.text = value.runeMPInfo.id;

			UnitShard unitShard = Common.RuneInfoData.unitShards.Where(x => x.id == value.runeMPInfo.unitShard).First();
			TerrainShard terrainShard = Common.RuneInfoData.terrainShards.Where(x => x.id == value.runeMPInfo.terrainShard).First();


			unitNameTMP.text = unitShard.name;
			terrainNameTMP.text = terrainShard.name;

			priceTMP.text = value.runeMPInfo.price.ToString();

			switch (value.runeMPInfo.target)
			{
				case 0:
				default:
					targetTMP.text = "Enemy";
					break;
			}

			switch (value.runeMPInfo.type)
			{
				case 0:
				default:
					typeTMP.text = "Effect";
					break;
			}

			int star = terrainShard.star + unitShard.star;

			starTMP.text = star.ToString();

			StartCoroutine(Common.loadSprite(unitShard.icon, loadedImage));
			StartCoroutine(Common.loadSprite(terrainShard.icon, loadedImage));

			setStars(true, unitShard.star);
			setStars(false, terrainShard.star);
		}
	}

	// Start is called before the first frame update
	private void Start()
	{
		Transform canvas = transform.root;
		Transform marketTrans = canvas.Find("MarketplaceBG(Clone)");
		if (marketTrans == null) return;
		marketplace = marketTrans.GetComponent<Marketplace>();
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

	private void loadedImage(string image, string data, Sprite sprite)
	{
		if (image.Contains("/Terrain"))
		{
			terrainImage.gameObject.SetActive(true);
			terrainImage.sprite = sprite;
			terrainImage.color = Color.white;
		}
		else
		{
			unitImage.gameObject.SetActive(true);
			unitImage.sprite = sprite;
			unitImage.color = Color.white;
		}
	}

	public void DetailRenderer()
	{
		if (marketplace == null) return;
		SoundManager.Instance.PlaySfx(SfxClips.Click);
		Destroy(marketplace.scrollView);
		marketplace.scrollView = Instantiate(runeDetailScrollViewPrefab);
		marketplace.scrollView.transform.SetParent(marketplace.transform.Find("MaskBG"));
		marketplace.scrollView.transform.localScale = new Vector3(1f, 1f, 1f);
		RectTransform rt = marketplace.scrollView.transform.GetComponent<RectTransform>();
		rt.anchoredPosition = new Vector3(116.55f, -30.6f, 0f);

		Transform viewPort = marketplace.scrollView.transform.Find("Viewport");
		Transform content = viewPort.Find("Content");

		if (content == null) return;

		RuneMPDetail detail = content.GetComponent<RuneMPDetail>();
		if (detail == null) return;
		detail.runeMPConfig = runeMPConfig;

	}

	public void OnPointerClick(PointerEventData eventData)
	{

	}

	public void OnPointerEnter(PointerEventData eventData)
	{
		if (!eventData.pointerEnter || this.gameObject == null) return;

		if (outlineObj == null) return;
		outlineObj.SetActive(true);
	}

	public void OnPointerExit(PointerEventData eventData)
	{
		if (!eventData.fullyExited) return;
		if (outlineObj == null) return;
		outlineObj.SetActive(false);
	}
}
