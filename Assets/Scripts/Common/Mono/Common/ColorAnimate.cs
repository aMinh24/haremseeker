using System.Collections;
using UnityEngine;
using UnityEngine.UI;

public class ColorAnimate : MonoBehaviour
{
	public SpriteRenderer spriteRenderer;
	public Image imageObject;

	public float initAlpha = 0;
	public float minAlpha = 0;
	public float maxAlpha = 1.0f;
	public float duration = 0.5f;


	private bool isShow = true;
	private bool isEnable = false;

	private float remain = 0.5f;


	private Color color;

	private Color objectColor
	{
		get
		{
			if (spriteRenderer != null) return spriteRenderer.color;
			if (imageObject != null) return imageObject.color;
			return Color.white;
		}
		set
		{
			if (spriteRenderer != null) spriteRenderer.color = value;
			if (imageObject != null) imageObject.color = value;
		}
	}
	private void Start()
	{
		color = objectColor;
		color.a = initAlpha;
		objectColor = color;
	}

	private void Update()
	{
		if (!isEnable) return;

		remain -= Time.deltaTime;
		var value = remain / duration;
		var alpha = isShow ? (1.0f - value) : value;
		alpha = (maxAlpha - minAlpha) * alpha;
		alpha = minAlpha + alpha;

		color.a = alpha;
		objectColor = color;

		if (value <= 0)
		{
			color.a = isShow ? maxAlpha : minAlpha;
			objectColor = color;

			isEnable = false;
			remain = duration;
		}
	}

	public IEnumerator WaitToShow()
	{
		show();
		yield return new WaitForSeconds(duration);
	}
	
	public IEnumerator WaitToHide()
	{
		hide();
		yield return new WaitForSeconds(duration);
	}

	public void show()
	{
		remain = duration;
		isEnable = true;
		isShow = true;
	}

	public void hide()
	{
		remain = duration;
		isEnable = true;
		isShow = false;
	}
}
