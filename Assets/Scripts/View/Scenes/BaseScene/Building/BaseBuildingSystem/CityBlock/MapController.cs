using System.Collections;
using System.Collections.Generic;
using DG.Tweening;
using TMPro;
using UnityEngine;

public class MapController : MonoBehaviour
{
	public List<Transform> routePoints;
	[SerializeField] public GameObject battleCanvasPrefab;
	[SerializeField] public GameObject bgBlurCanvasPrefab;

	public Transform routesTrans;

	public Transform userPoint;

	private float wiggleDistance = 0.7f;
	private float wiggleSpeed = 3f;

	private bool _isOpenModal = false;
	[HideInInspector]
	public bool isOpenModal
	{
		get { return _isOpenModal; }
		set
		{
			_isOpenModal = value;
		}
	}

	private GameObject modal;
	private GameObject bgBlurModal;

	private RoutesGroup routesGroup;
	public TextMeshProUGUI ownerName;

	// Start is called before the first frame update
	private void Start()
	{
		if (Common.gameConfig.AuthToken == null) return;
		ownerName.text = Common.gameConfig.Owner.name;

		routesGroup = routesTrans.GetComponent<RoutesGroup>();
	}

	// Update is called once per frame
	private void Update()
	{
		//float newPosY = Mathf.Sin(Time.time * wiggleSpeed) * wiggleDistance;

		//RectTransform userPointRT = userPoint.GetComponent<RectTransform>();
		//Vector2 anchoredPosition = userPointRT.anchoredPosition;
		//float posY = anchoredPosition.y + newPosY;
		//anchoredPosition.y = posY;
		//userPointRT.anchoredPosition = anchoredPosition;

	}

	public void SelectHeroModal(int itemNum)
	{
		OpenModal(battleCanvasPrefab, itemNum);
	}

	public void CloseSelectHeroModal()
	{
		DestroyModal();
		DestroyBgBlurModal();
		SoundManager.Instance.PlaySfx(SfxClips.Click);
		routesGroup.Select();
	}


	public void BackToMainScreen()
	{
		SoundManager.Instance.PlaySfx(SfxClips.Click);
		Common.LoadScene(GameScenes.BaseScene, shouldCleanUpAddressable: true);
	}

	public void DestroyModal()
	{
		if (modal == null) return;
		RectTransform modalRT = modal.transform.GetComponent<RectTransform>();
		if (!modalRT) return;
		Destroy(modal);
	}

	public void DestroyBgBlurModal()
	{
		Destroy(bgBlurModal);
	}

	private void AddBgBlur()
	{
		bgBlurModal.transform.SetParent(transform);
		bgBlurModal.transform.localScale = new Vector3(1f, 1f, 1f);
		bgBlurModal.transform.position = new Vector3(0f, 0f, 0f);
	}

	private void AddModal(int itemNum)
	{

		AddBgBlur();

		modal.transform.SetParent(transform);
		modal.transform.localScale = new Vector3(1f, 1f, 1f);

		Vector3 offsetPos = modal.transform.position;
		offsetPos.x = Screen.width * 0.5f;
		offsetPos.y = Screen.height * 0.5f;
		modal.transform.position = offsetPos;

		CampaignModeModal campaign = modal.transform.GetComponent<CampaignModeModal>();

		// campaign.isNum = itemNum;
		RectTransform modalRT = modal.transform.GetComponent<RectTransform>();
		if (!modalRT) return;
		modalRT.anchoredPosition = new Vector3(0f, -500f, 0f);
		StartCoroutine(IE_AnimModal(modalRT, true));

	}

	public void OpenModal(GameObject modalPrefab, int itemNum)
	{
		if (isOpenModal)
		{
			DestroyModal();
			DestroyBgBlurModal();

			if (modalPrefab)
			{
				bgBlurModal = Instantiate(bgBlurCanvasPrefab);
				modal = Instantiate(modalPrefab);
				AddModal(itemNum);
			}
			else
			{
				isOpenModal = false;
			}
		}
		else
		{
			bgBlurModal = Instantiate(bgBlurCanvasPrefab);
			modal = Instantiate(modalPrefab);
			AddModal(itemNum);
			isOpenModal = true;
		}
	}

	private IEnumerator IE_AnimModal(RectTransform rt, bool isOpen = false, float posY = 500f)
	{
		if (rt != null)
		{
			Vector3 offsetPos = rt.anchoredPosition;

			rt.anchoredPosition = offsetPos;
			float rtPosY = isOpen ? 0f : posY * -1f;
			offsetPos.y = rt.position.y + rtPosY;
			Tween infoTween = rt.DOAnchorPos(offsetPos, 0.2f).SetEase(Ease.OutQuad);
			yield return infoTween.WaitForCompletion();

		}
	}

}
