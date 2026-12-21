using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class GearItem : MonoBehaviour
{
	[SerializeField] public TextMeshProUGUI gearName;
	[SerializeField] public TextMeshProUGUI level;
	[SerializeField] public TextMeshProUGUI atk;
	[SerializeField] public TextMeshProUGUI spd;
	[SerializeField] public Transform descTrans;

	[SerializeField] public GameObject descPrefab;



	public Image img;

	private GearInfo _gearInfo;
	[HideInInspector]
	public GearInfo gearInfo
	{
		get { return _gearInfo; }
		set
		{
			_gearInfo = value;
			gearName.text = value.name;
			level.text = value.level.ToString();
			atk.text = value.atk.ToString();
			spd.text = value.spd.ToString();

			StartCoroutine(Common.loadSprite(value.img.uri, imageLoaded));

			for(var i = 0; i < value.descList.Count; i++)
            {
				GameObject descObj = Instantiate(descPrefab);
				descObj.transform.SetParent(descTrans);
				descObj.transform.localScale = new Vector3(1f, 1f, 1f);

				GearItemDesc descDetail = descObj.transform.GetComponent<GearItemDesc>();
				descDetail.desc = value.descList[i];
			}
		}
	}

	private void imageLoaded(String image, String data, Sprite sprite)
	{
		img.sprite = sprite;
		img.color = Color.white;
		img.SetNativeSize();
		RectTransform rt = img.transform.GetComponent<RectTransform>();
		rt.Rotate(new Vector3(0f, 0f, gearInfo.img.rotate));
	}
}
