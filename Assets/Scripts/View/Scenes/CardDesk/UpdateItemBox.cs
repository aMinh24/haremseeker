using UnityEngine;
using UnityEngine.EventSystems;

public class UpdateItemBox : MonoBehaviour
{
	public GameObject bg1;
	public GameObject bg2;
	public GameObject blackBg;

	public void ListenerMethod(Vector2 value)
	{
		levelUpRight();
	}

	public void OnPointerDown(PointerEventData eventData)
	{
		levelUpRight();
	}

	public void levelUpAction()
	{
		SoundManager.Instance.PlaySfx(SfxClips.Click);
		bg1.SetActive(false);
		bg2.SetActive(true);
	}
	public void levelUpLeft()
	{
		SoundManager.Instance.PlaySfx(SfxClips.Click);
		Destroy(gameObject);
	}

	public void levelUpRight()
	{
		SoundManager.Instance.PlaySfx(SfxClips.Click);
		Destroy(gameObject);
	}


}
