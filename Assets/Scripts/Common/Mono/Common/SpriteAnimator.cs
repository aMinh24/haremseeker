using System;
using UnityEngine;

public class SpriteAnimator : MonoBehaviour
{
	private Renderer _meshRenderer;
	public Renderer meshRenderer
	{
		get
		{
			if (_meshRenderer != null) return _meshRenderer;
			_meshRenderer = this.GetComponent<Renderer>();
			return _meshRenderer;
		}
	}

	private float duration = 0;
	private float remaining = 0;
	private int state = 0;

	private float scaleFrom = 0;
	private float scaleTo = 0;
	private float whiteFrom = 0;
	private float whiteTo = 0;
	private float alphaFrom = 0;
	private float alphaTo = 0;

	//=======

	private void Start()
	{
		var spriteMask = transform.GetChild(0).GetComponent<SpriteMask>();
		var spriteRenderer = GetComponent<SpriteRenderer>();
		spriteMask.sprite = spriteRenderer.sprite;
		Reset();
	}

	private void Update()
	{
		if (remaining <= 0) return;

		remaining -= Time.deltaTime;
		float percent = 1.0f - (remaining / duration); // 0->1

		float white = -1.0f;
		float alpha = -1.0f;
		float scale = -1.0f;

		if (state == 0)
		{
			white = 1.0f - (percent * 0.2f);
			alpha = percent;
			scale = 0.4f + (percent * 0.2f);
		}
		else if (state == 1)
		{
			white = 0.8f - (percent * 0.8f);
			alpha = 1.0f;
		}
		else if (state == 2)
		{
			white = percent;
			alpha = 1.0f;
			scale = 0.6f + (percent * 0.4f);
		}
		else if (state == 3)
		{
			white = 1.0f;
			alpha = 1.0f - percent;
		}

		var darkColor = new Color(white, white, white);
		var tintColor = new Color(1.0f, 1.0f, 1.0f, alpha);
		setTintColor(tintColor, darkColor);
		if (scale >= 0) transform.localScale = new Vector3(scale, scale);

		if (remaining <= 0)
		{
			if (state == 0)
			{

				darkColor = new Color(0.8f, 0.8f, 0.8f);
				tintColor = new Color(1.0f, 1.0f, 1.0f, 1.0f);
				setTintColor(tintColor, darkColor);
				transform.localScale = new Vector3(0.6f, 0.6f);

				remaining = duration = 0.2f;
				state = 1;
			}
			else if (state == 1)
			{
				darkColor = Color.black;
				tintColor = new Color(1.0f, 1.0f, 1.0f, 1.0f);
				setTintColor(tintColor, darkColor);
				state = -1;
			}
			else if (state == 2)
			{
				darkColor = Color.white;
				tintColor = new Color(1.0f, 1.0f, 1.0f, 1.0f);
				setTintColor(tintColor, darkColor);
				transform.localScale = new Vector3(1.0f, 1.0f);

				remaining = duration = 0.15f;
				state = 3;
			}
			else if (state == 3)
			{
				darkColor = Color.white;
				tintColor = new Color(1.0f, 1.0f, 1.0f, 0.0f);
				setTintColor(tintColor, darkColor);
				state = -1;
			}

		}
	}

	//====================

	public void updateData(Sprite sprite, String layerName)
	{
		var spriteMask = transform.GetChild(0).GetComponent<SpriteMask>();
		var spriteRenderer = GetComponent<SpriteRenderer>();
		spriteMask.sprite = spriteRenderer.sprite = sprite;
		spriteMask.sortingLayerName = spriteRenderer.sortingLayerName = layerName;
		Reset();
	}


	public void addAnimateScale(float from, float to)
	{
		alphaFrom = from;
		alphaTo = to;
	}

	public void show()
	{
		duration = remaining = 0.1f;
		state = 0;
	}

	public void hide()
	{
		duration = remaining = 0.2f;
		state = 2;
	}

	public void Reset()
	{
		transform.localScale = new Vector3(0.8f, 0.8f);
		var darkColor = Color.white;
		var tintColor = new Color(1.0f, 1.0f, 1.0f, 0);
		setTintColor(tintColor, darkColor);
	}

	public void setFillShader(String shaderName = "Spine/Skeleton Fill Color")
	{
		for (int i = 0; i < meshRenderer.materials.Length; i++)
		{
			if (meshRenderer.materials[i].shader.name == shaderName) continue;
			meshRenderer.materials[i].shader = Shader.Find(shaderName);
		}
	}

	public void setMaterialColor(String colorKeyName, Color color)
	{
		if (meshRenderer == null) return;
		foreach (var item in meshRenderer.sharedMaterials)
		{
			item.SetColor(colorKeyName, color);
		}

	}

	public void setMaterialFloat(String paramName, float value)
	{
		if (meshRenderer == null) return;
		foreach (var item in meshRenderer.sharedMaterials)
		{
			item.SetFloat(paramName, value);
		}
	}

	public void setTintColor(Color tintColor, Color darkColor)
	{
		setFillShader("Spine/Skeleton Tint");
		setMaterialColor("_Color", tintColor);
		setMaterialColor("_Black", darkColor);
	}

	public void setFillColor(Color color, float colorAlpha = 1.0f)
	{
		setFillShader("Spine/Skeleton Fill Color");
		setMaterialColor("_FillColor", color);
		setMaterialFloat("_FillAlpha", colorAlpha);
	}

	public void resetColor()
	{
		setFillShader("Spine/Skeleton");
	}



}
