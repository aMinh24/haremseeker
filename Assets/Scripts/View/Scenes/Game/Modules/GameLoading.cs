using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using NaughtyAttributes;
using Newtonsoft.Json;
using TMPro;
using UnityEngine;
using UnityEngine.UI;


public class GameLoading : MonoBehaviour
{
	[Button]
	private void ShowAction()
	{
		StartCoroutine(UpdateState(true));
	}
	
	[Button]
	private void HideAction()
	{
		StartCoroutine(UpdateState(false));
	}
	
	[Button]
	private void ResetAction()
	{
		// Reset();
		var index = 0;
		quoteText.text = GetQuote(index);
	}
	
	
	public GameObject BlackScreen;
	public SpriteRenderer spriteRenderer;
	public SpriteRenderer logoSR;
	public SpriteRenderer logoSR1;
	public SpriteRenderer logoSR2;
	public GameObject coverCanvas;
	public GameObject logoAnchor;
	
	public Image quoteBG;
	public Image quoteIcon;
	public TextMeshProUGUI quoteText;

	private int hideState = -2;//-1: black to white, 0: idle, 1: white to black, 2: alpha to 0
	
	[HideInInspector]
	public float duration = 1.5f;

	private float remain = 1.5f;

	private Color color;
	private Color logoColor;

	private bool isLoaded = false;
	private int flag = 0;


	private void Awake()
	{
		var quote = transform.FindGameObject("quote-bg");
		var scale = 58.0f;
		var distance = 1.4f;
		if (Common.IsTablet)
		{
			scale = 50.0f;
			quote.transform.localScale = new Vector3(0.75f, 0.75f, 1);
			distance = 1.15f;
		}
		
		
		logoSR.transform.localScale = new Vector3(scale, scale, scale);
		logoSR.transform.position = new Vector3(0, quote.transform.position.y + distance, 1);
		
		Reset();
	}

	private IEnumerator Start()
	{
		color = spriteRenderer.color;
		logoColor = logoSR.color;

		var bgs = new List<string>() { "Assets/Images/loading-screen/loading_bg_1.jpg", 
			"Assets/Images/loading-screen/loading_bg_2.jpg", 
			"Assets/Images/loading-screen/loading_bg_3.jpg", 
			"Assets/Images/loading-screen/loading_bg_4.jpg", 
			"Assets/Images/loading-screen/loading_bg_5.jpg", 
			"Assets/Images/loading-screen/loading_bg_6.jpg" };
		
		Sprite result = null;
		yield return Common.Run<Sprite>(Common.loadSprite(bgs[Common.random.Next(bgs.Count())]), (output) => result = output);
		if (spriteRenderer != null) spriteRenderer.sprite = result;

		try
		{
			if (quoteText != null) quoteText.text = GetQuote();
		}
		catch (Exception e)
		{
			Debug.LogWarning($"[GameLoading] GetQuote failed: {e.Message}");
		}

		#if UNITY_EDITOR
		duration = 0.1f;
		#endif

		isLoaded = true;
	}
	
	public void Reset()
	{
		color = Color.black;
		spriteRenderer.color = color;
		logoColor.a = 0;
		setLogoColor(logoColor);
		logoSR.gameObject.SetActive(true);

		var textColor = quoteText.color;
		textColor.a = 0;
		quoteText.color = textColor;
	}

	public IEnumerator Show()
	{
		yield return UpdateState(true, duration);
	}
	
	public IEnumerator Hide(Action onAfterHide = null)
	{
		yield return UpdateState(false, duration);
		ModalController.Instance?.ClearLoading();
		onAfterHide?.Invoke();
	}

	private IEnumerator UpdateState(bool isShow, float animDuration = 1.5f)
	{
		flag++;
		var currentFlag = flag;
		var hideEndState = false;
		var textColor = quoteText != null ? quoteText.color : Color.white;

		while (!isLoaded)
		{
			if(currentFlag != flag) yield break;
			yield return null;
		}

		#if UNITY_EDITOR
		animDuration = Mathf.Min(animDuration, duration);
		#endif

		textColor.a = isShow ? 0 : 1;
		logoColor = color = isShow ? Color.black : Color.white;
		setLogoColor(logoColor);
		if (spriteRenderer != null) spriteRenderer.color = color;
		if (quoteText != null) quoteText.color = textColor;
		
		
		var anim = new AnimateHelper(animDuration, 1, 0);
		while (true)
		{
			var result = anim.update();

			if(currentFlag != flag) yield break;
			
			if(isShow)
			{
				logoColor = color = new Color(1.0f - anim.value, 1.0f - anim.value, 1.0f - anim.value);
				textColor.a = 1.0f - anim.value;
				if(!result) break;
			}
			else
			{
				if (!result)
				{
					if(hideEndState) break;
					else
					{
						hideEndState = true;
						anim.reset();
						quoteBG.gameObject.SetActive(false);
						logoSR.gameObject.SetActive(false);
						logoSR1.gameObject.SetActive(false);
						logoSR2.gameObject.SetActive(false);
						continue;
					}
				}
				
				if(hideEndState) color.a = logoColor.a = anim.value;
				else
				{
					logoColor = color = new Color(anim.value, anim.value, anim.value);
					textColor.a = anim.value;
				}
			}
			
			spriteRenderer.color = color;
			setLogoColor(logoColor);
			quoteText.color = textColor;

			yield return null;
		}
		
		if(currentFlag != flag) yield break;
		logoColor = color = !isShow ? Color.black : Color.white;
		textColor.a = logoColor.a = color.a = isShow ? 1 : 0;
		setLogoColor(logoColor);
		spriteRenderer.color = color;
		quoteText.color = textColor;
		
		
		if (!isShow) Destroy(gameObject);
	}
	

	private void setLogoColor(Color color)
	{
		logoSR.color = color;
		logoSR1.color = color;
		logoSR2.color = color;

		quoteBG.color = color;
		quoteIcon.color = color;
	}

	private string GetQuote(int index = -1)
	{
		var jsonFile = Resources.Load("Jsons/Quotes") as TextAsset;
		var data = JsonConvert.DeserializeObject<Dictionary<string, List<string>>>(jsonFile.text);
		
		var langCode = "en";
		
		if (GameSettingsController.Instance != null)
			langCode = GameSettingsController.Instance.gameSettings.langCode;
		List<string> quotes = new();
		if (data.TryGetValue(langCode, out var l))
		{
			quotes = l;
		}
		else
		{
			quotes = data["en"];
		}

		return quotes[ index >= 0 ? index : Common.random.Next(quotes.Count)];
	}
}
