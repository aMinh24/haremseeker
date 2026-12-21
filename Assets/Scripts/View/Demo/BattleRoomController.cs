using System.Collections.Generic;
using System.Globalization;
using TMPro;
using UnityEngine;

public class BattleRoomController : MonoBehaviour
{
	private Texture2D _texture;
	private Dictionary<string, GameObject> createdObjects; //dictionary to store all created game objects

	private void Start()
	{
		// _texture = await Common.getRemoteTexture("http://ocr.poptato.com/uploads/2023/02/bgr.png");
		// var obj = GameObject.Find("Square").GetComponent<SpriteRenderer>();
		// obj.sprite = Sprite.Create(_texture, new Rect(0, 0, _texture.width, _texture.height), new Vector2(0.5f, 0.5f));
		string textScript = "<object id=\"container\" scale=\"0.93|0.93\">\n" +
												"<image url=\"http://ocr.poptato.com/uploads/2023/02/bgr.png\" parent=\"container\" id=\"bg\" scale=\"1|1\">\n" +
												"<image url=\"http://ocr.poptato.com/uploads/2023/02/Layer_19.png\" parent=\"bg\" scale=\"1|1\" >\n" +
												"<text value=\"Hello there\" parent=\"container\" size=\"20\" color=\"#ff00ff\" align=\"center\" valign=\"middle\" >\n" +
												"<text value=\"Hello there2\" parent=\"container\">";

		CreateGameObjectsFromTextScript(textScript);
	}

	//======================
	public void CreateGameObjectsFromTextScript(string textScript)
	{
		createdObjects = new Dictionary<string, GameObject>();

		string[] lines = textScript.Split('\n');

		foreach (string line in lines)
		{
			if (line.Contains("<object"))
			{
				CreateEmptyGameObject(line);
			}
			else if (line.Contains("<image"))
			{
				CreateSpriteRendererGameObject(line);
			}
			else if (line.Contains("<text"))
			{
				CreateTextMeshProGameObject(line);
			}
		}
	}

	private void CreateEmptyGameObject(string line)
	{
		print(line);
		string id = GetAttributeValue(line, "id");
		GameObject emptyGameObject = new GameObject(id);

		SetParent(emptyGameObject, line);
		SetScale(emptyGameObject, line);

		createdObjects.Add(id, emptyGameObject);
	}

	private void CreateSpriteRendererGameObject(string line)
	{
		string id = GetAttributeValue(line, "id");
		string url = GetAttributeValue(line, "url");

		GameObject imageGameObject = new GameObject(id);
		SpriteRenderer spriteRenderer = imageGameObject.AddComponent<SpriteRenderer>();

		SetParent(imageGameObject, line);
		SetScale(imageGameObject, line);
		SetSprite(spriteRenderer, url);

		createdObjects.Add(id, imageGameObject);
	}

	private void CreateTextMeshProGameObject(string line)
	{
		string id = GetAttributeValue(line, "id");
		string value = GetAttributeValue(line, "value");

		GameObject textGameObject = new GameObject(id);
		SetParent(textGameObject, line);
		Canvas canvas = textGameObject.AddComponent<Canvas>();
		canvas.renderMode = RenderMode.WorldSpace;
		canvas.pixelPerfect = true;
		canvas.sortingOrder = 1;

		RectTransform canvasRectTransform = canvas.GetComponent<RectTransform>();
		canvasRectTransform.sizeDelta = new Vector2(1920, 1080);
		canvasRectTransform.localScale = new Vector3(0.01f, 0.01f, 1f);


		TextMeshProUGUI textMeshPro = new GameObject("Text").AddComponent<TextMeshProUGUI>();
		textMeshPro.transform.SetParent(textGameObject.transform);
		textMeshPro.rectTransform.localScale = Vector3.one;
		// textMeshPro.rectTransform.anchorMin = Vector2.zero;
		// textMeshPro.rectTransform.anchorMax = Vector2.one;
		// textMeshPro.rectTransform.pivot = new Vector2(0.5f, 0.5f);
		// textMeshPro.rectTransform.sizeDelta = new Vector2(1920, 1080);



		SetScale(textGameObject, line);
		SetText(textMeshPro, value);
		SetSize(textMeshPro, line);
		SetColor(textMeshPro, line);
		SetAlign(textMeshPro, line);
		SetVAlign(textMeshPro, line);

		createdObjects.Add(id, textGameObject);
	}

	private string GetAttributeValue(string tag, string attributeName)
	{
		string result = "";
		int startIndex = tag.IndexOf(attributeName + "=\"") + attributeName.Length + 2;

		if (startIndex >= attributeName.Length + 2)
		{
			int endIndex = tag.IndexOf("\"", startIndex);
			result = tag.Substring(startIndex, endIndex - startIndex);
		}

		if (attributeName == "id" && result == "")
		{
			result = "newid" + createdObjects.Count;
		}

		return result;
	}


	private void SetParent(GameObject gameObject, string line)
	{
		string parentId = GetAttributeValue(line, "parent");
		print("parentId: " + parentId);
		if (!string.IsNullOrEmpty(parentId))
		{
			gameObject.transform.SetParent(createdObjects[parentId].transform);
		}
	}

	private void SetScale(GameObject gameObject, string line)
	{
		string scale = GetAttributeValue(line, "scale");
		if (!string.IsNullOrEmpty(scale))
		{
			string[] scaleValues = scale.Split('|');
			Vector3 newScale = Vector3.one;
			if (scaleValues.Length > 0)
			{
				newScale.x = float.Parse(scaleValues[0]);
			}
			if (scaleValues.Length > 1)
			{
				newScale.y = float.Parse(scaleValues[1]);
			}
			if (scaleValues.Length > 2)
			{
				newScale.z = float.Parse(scaleValues[2]);
			}
			print("newScale: " + newScale);
			gameObject.transform.localScale = newScale;
		}
	}

	private async void SetSprite(SpriteRenderer spriteRenderer, string url)
	{
		var texture = await Common.getRemoteTexture(url);

		Sprite sprite = Sprite.Create(
					texture,
					new Rect(0, 0, texture.width, texture.height),
					Vector2.one * 0.5f);

		// Set sprite on sprite renderer
		spriteRenderer.sprite = sprite;

	}
	private void SetText(TextMeshProUGUI textMeshPro, string value)
	{
		textMeshPro.text = value;
	}

	private void SetSize(TextMeshProUGUI textMeshPro, string line)
	{
		string size = GetAttributeValue(line, "size");
		if (!string.IsNullOrEmpty(size))
		{
			float fontSize = float.Parse(size);
			textMeshPro.fontSize = fontSize;
		}
	}

	private void SetColor(TextMeshProUGUI textMeshPro, string line)
	{
		string color = GetAttributeValue(line, "color");
		if (!string.IsNullOrEmpty(color))
		{
			Color32 color32 = HexToColor32(color);
			textMeshPro.color = color32;
		}
	}

	private void SetAlign(TextMeshProUGUI textMeshPro, string line)
	{
		string align = GetAttributeValue(line, "align");
		if (!string.IsNullOrEmpty(align))
		{
			switch (align.ToLower())
			{
				case "left":
					textMeshPro.alignment = TextAlignmentOptions.Left;
					break;
				case "right":
					textMeshPro.alignment = TextAlignmentOptions.Right;
					break;
				case "center":
					textMeshPro.alignment = TextAlignmentOptions.Center;
					break;
				default:
					Debug.LogWarning("Invalid text align value: " + align);
					break;
			}
		}
	}

	private void SetVAlign(TextMeshProUGUI textMeshPro, string line)
	{
		string valign = GetAttributeValue(line, "valign");
		if (!string.IsNullOrEmpty(valign))
		{
			switch (valign.ToLower())
			{
				case "top":
					textMeshPro.alignment = TextAlignmentOptions.Top;
					break;
				case "bottom":
					textMeshPro.alignment = TextAlignmentOptions.Bottom;
					break;
				case "middle":
					textMeshPro.alignment = TextAlignmentOptions.Midline;
					break;
				default:
					Debug.LogWarning("Invalid text vertical align value: " + valign);
					break;
			}
		}
	}

	private Color32 HexToColor32(string hex)
	{
		byte r = byte.Parse(hex.Substring(1, 2), NumberStyles.HexNumber);
		byte g = byte.Parse(hex.Substring(3, 2), NumberStyles.HexNumber);
		byte b = byte.Parse(hex.Substring(5, 2), NumberStyles.HexNumber);
		return new Color32(r, g, b, 255);
	}

}
