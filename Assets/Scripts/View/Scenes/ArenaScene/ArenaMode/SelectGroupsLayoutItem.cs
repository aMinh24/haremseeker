using System;
using UnityEngine;
using UnityEngine.UI;

public class SelectGroupsLayoutItem : MonoBehaviour
{

	[HideInInspector] public string itemId;

	private UnitConfig _unitConfig;
	public UnitConfig unitConfig
	{
		get { return _unitConfig; }
		set
		{
			_unitConfig = value;
			itemId = value.unitInfo.id;

			AvatarLoaded(value.unitInfo);
		}
	}

	// Start is called before the first frame update
	private void Start()
	{

	}

	// Update is called once per frame
	private void Update()
	{

	}

	private void AvatarLoaded(UnitInfo unitInfo)
	{
		var image = "avatar/units/" + unitInfo.id + ".png";
		StartCoroutine(Common.loadSprite(image, imageLoaded));
	}

	private void imageLoaded(String image, String data, Sprite sprite)
	{
		Image img = transform.GetComponent<Image>();
		img.color = Color.white;
		img.sprite = sprite;
	}

}
