using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using DG.Tweening;
using Spine;
using Spine.Unity;
using Spine.Unity.AttachmentTools;
using UnityEngine;
using UnityEngine.AddressableAssets;
using Animation = Spine.Animation;
using Object = UnityEngine.Object;

public delegate void SpineAnimatorFadeCompleteDelegate(bool isFadeIn);

public class SpineAnimator
{

	private bool _isLoadedFromAddressable = false;
	private SkeletonDataAsset _skeletonDataAsset;
	public SkeletonDataAsset skeletonDataAsset
	{
		get { return _skeletonDataAsset; }
		set
		{
			_skeletonDataAsset = value;
		}
	}

	private SkeletonAnimation _skeletonAnimationObj;
	public SkeletonAnimation skeletonAnimation
	{
		get { return _skeletonAnimationObj; }
	}

	// private SkeletonRenderTexture _skeletonRenderTexture;
	// public SkeletonRenderTexture skeletonRenderTexture
	// {
	// 	get
	// 	{
	// 		if (skeletonAnimation == null) return null;
	// 		if (_skeletonRenderTexture == null)
	// 		{
	// 			if (skeletonAnimation.gameObject.GetComponent<SkeletonRenderTexture>() == null)
	// 				_skeletonAnimation.gameObject.AddComponent<SkeletonRenderTexture>();
	// 			_skeletonRenderTexture =
	// 		 skeletonAnimation.gameObject.GetComponent<SkeletonRenderTexture>();
	// 		}
	// 		return _skeletonRenderTexture;
	// 	}
	// }

	private List<Animation> _spineAnimations;
	public List<Animation> spineAnimations
	{	
		get
		{
			if (skeletonDataAsset == null) return null;
			if (_spineAnimations == null) _spineAnimations =
			 skeletonDataAsset.GetSkeletonData(false).Animations.ToList();
			return _spineAnimations;
		}
	}

	private MeshRenderer _meshRenderer;
	public MeshRenderer meshRenderer
	{
		get
		{
			if (skeletonAnimation == null) return null;
			if (_meshRenderer != null) return _meshRenderer;
			_meshRenderer = skeletonAnimation.GetComponent<MeshRenderer>();
			return _meshRenderer;
		}
	}

	private List<Skin> _spineSkins;
	public List<Skin> spineSkins
	{
		get
		{
			if (_spineSkins == null) _spineSkins =
			 skeletonDataAsset.GetSkeletonData(false).Skins.ToList();
			return _spineSkins;
		}
	}

	private Skin _selectedSkin;
	public Skin selectedSkin
	{
		get { return _selectedSkin; }
	}

	private Animation _selectedAnimation;
	private Animation selectedAnimation
	{
		get { return _selectedAnimation; }
	}

	public String sortingLayerName
	{
		get
		{
			if (meshRenderer == null) return "";
			return meshRenderer.sortingLayerName;
		}
	}

	public int sortingOrder
	{
		get
		{
			if (meshRenderer == null) return 0;
			return meshRenderer.sortingOrder;
		}
	}



	public SpineAnimator(SkeletonDataAsset sDAsset, Transform parentTransform, int maxSize, bool isLoadedFromAddressable = false)
	{
		_isLoadedFromAddressable = isLoadedFromAddressable;
		_skeletonDataAsset = maxSize > 0 ? Common.resizeDataAsset(sDAsset, maxSize) : sDAsset;
		// _skeletonDataAsset = sDAsset;
		_skeletonDataAsset.GetSkeletonData(false);
		_skeletonAnimationObj = SkeletonAnimation.NewSkeletonAnimationGameObject(skeletonDataAsset);
		skeletonAnimation.gameObject.transform.localPosition = new Vector3(0, 0);
		if (parentTransform != null) skeletonAnimation.transform.SetParent(parentTransform, false);
	}

	public SpineAnimator(SkeletonDataAsset sDAsset, Transform parentTransform, bool isLoadedFromAddressable = false) : this(sDAsset, parentTransform, 0, isLoadedFromAddressable) { }

	public SpineAnimator(SkeletonAnimation skAnimation)
	{
		_skeletonDataAsset = skAnimation.skeletonDataAsset;
		_skeletonAnimationObj = skAnimation;
	}

	public float alpha
	{
		get
		{
			if (_skeletonAnimationObj == null) return -1;
			// return skeletonRenderTexture.color.a;
			return _skeletonAnimationObj.skeleton.A;
		}
		set
		{
			if (_skeletonAnimationObj == null) return;
			// skeletonRenderTexture.color.a = value;
			_skeletonAnimationObj.skeleton.A = value;
		}
	}

	private Skin equipsSkin;
	private readonly MaterialPropertyBlock _mpb = new MaterialPropertyBlock();

	//==========================================================================

	public void setupDefault(bool loop = true, string animationName = null)
	{
		if (animationName != null)
		{
			SetAnimation(animationName, loop);
		}
		else
		{
			SetAnimation(0, loop);
		}
		setSkin(0);
		Reload();
	}

	public void SetAnimation(int animationIndex, bool loop = true)
	{
		SetAnimation(null, animationIndex, loop);
	}
	public void SetAnimation(String animationName, bool loop = true)
	{
		SetAnimation(animationName, 0, loop);
	}
	public void SetAnimation(String animationName, int animationIndex, bool loop = true)
	{
		if (spineAnimations == null) return;

		_selectedAnimation = searchAnimation(animationName, animationIndex);

		skeletonAnimation.loop = loop;
		skeletonAnimation.Initialize(false);
		skeletonAnimation.AnimationState.SetAnimation(0, _selectedAnimation, loop);
	}

	public void addAnimation(int animationIndex, bool loop = true)
	{
		addAnimation(null, animationIndex, loop);
	}
	public void addAnimation(String similarName, bool loop = true)
	{
		addAnimation(similarName, 0, loop);
	}
	public void addAnimation(String similarName, int animationIndex, bool loop = true)
	{
		if (spineAnimations == null) return;

		_selectedAnimation = searchAnimation(similarName, animationIndex);

		skeletonAnimation.AnimationState.AddAnimation(0, _selectedAnimation, loop, 0);
	}

	private Animation searchAnimation(String similarName, int animationIndex)
	{
		if (spineAnimations == null) return null;

		Animation anim = spineAnimations[animationIndex >= 0 ? animationIndex : 0];

		if (similarName != null && similarName.Length > 0)
		{
			foreach (var item in spineAnimations)
			{
				if (item.Name.ToLower().Contains(similarName.ToLower()))
				{
					anim = item;
					break;
				}
			}
		}

		return anim;
	}

	public void StopAnimation()
	{
		if (skeletonAnimation.AnimationState != null) skeletonAnimation.AnimationState.TimeScale = 0;
	}

	public void ResumeAnimation()
	{
		if (skeletonAnimation.AnimationState != null)skeletonAnimation.AnimationState.TimeScale = 1;
		
	}

	public void setSkin(int skinIndex)
	{
		setSkin(null, skinIndex);
	}
	public void setSkin(String similarName)
	{
		setSkin(similarName, 0);
	}
	public void setSkin(String similarName, int skinIndex)
	{
		_selectedSkin = spineSkins[skinIndex >= 0 ? skinIndex : 0];

		if (similarName != null && similarName.Length > 0)
		{
			foreach (var item in spineSkins)
			{
				if (item.Name.ToLower().Contains(similarName.ToLower()))
				{
					_selectedSkin = item;
					break;
				}
			}
		}
		skeletonAnimation.initialSkinName = _selectedSkin.Name;
		skeletonAnimation.skeleton.SetSkin(_selectedSkin.Name);
	}

	public void SetLayerSortingOrder(String layerName, int sortingOrder)
	{
		if (meshRenderer is null) return;
		if ($"{meshRenderer}" == "null") return;
		meshRenderer.sortingLayerName = layerName;
		meshRenderer.sortingOrder = sortingOrder;
	}

	public void setRenderLayer(String layerName)
	{
		if (skeletonAnimation is null) return;
		if ($"{skeletonAnimation}" == "null") return;
		skeletonAnimation.gameObject.layer = LayerMask.NameToLayer(layerName);
	}

	public void Reload()
	{
		if (skeletonAnimation == null) return;
		ResumeAnimation();
		if (skeletonAnimation.Skeleton != null) skeletonAnimation.Skeleton.SetSlotsToSetupPose();
		if (skeletonAnimation.AnimationState != null) skeletonAnimation.AnimationState.Apply(skeletonAnimation.skeleton);
	}
	
	public IEnumerator SetAnimateColor(
		bool fadeIn = true, 
		SpineAnimatorFadeCompleteDelegate onComplete = null, 
		Color? color = null, 
		float duration = 0.5f)
	{
		var currentOpacityValue = 1f;
		var endOpacityValue = 0f;
		if (fadeIn)	
		{
			currentOpacityValue = 0;
			endOpacityValue = 1;
		}
		
		DOTween.To(
				() => currentOpacityValue, 
				x => currentOpacityValue = x, 
				endOpacityValue, 
				duration)
			.OnUpdate(() =>
			{
				setMaterialFloat("_FillAlpha", currentOpacityValue);
				this.alpha = 1 - currentOpacityValue;
			})
			.OnComplete(() =>
			{
				onComplete?.Invoke(fadeIn);
			});
		yield return new WaitForSeconds(duration);
	}

	private void initSlot()
	{
		if (equipsSkin != null) return;

		equipsSkin = new Skin("Equips");
		var templateSkin = skeletonAnimation.Skeleton.Data.FindSkin(selectedSkin.Name);
		if (templateSkin != null)
			equipsSkin.AddSkin(templateSkin);

		skeletonAnimation.Skeleton.Skin = equipsSkin;
		Reload();
	}

	public void removeBg(string slotName, bool isReplace = true)
	{
		initSlot();

		var skeletonData = skeletonDataAsset.GetSkeletonData(true);
		var slotIndex = skeletonData.FindSlot(slotName).Index;
		var texture2D = new Texture2D(1, 1);
		var newSp = Sprite.Create(texture2D, new Rect(0, 0, texture2D.width, texture2D.height), new Vector2(0.5f, 0.5f));
		var templateAttachment = selectedSkin.GetAttachment(slotIndex, slotName);
		var attachment = templateAttachment.GetRemappedClone(newSp, meshRenderer.material, premultiplyAlpha: true);

		equipsSkin.SetAttachment(slotIndex, slotName, isReplace ? attachment : templateAttachment);
		skeletonAnimation.Skeleton.SetSkin(equipsSkin);

		Reload();
	}

	public void Destroy()
	{
		if (skeletonAnimation != null) Object.Destroy(skeletonAnimation.gameObject);
		_selectedAnimation = null;
		_selectedSkin = null;
		_selectedAnimation = null;
		_skeletonDataAsset = null;
		_spineAnimations = null;
		_meshRenderer = null;
		Resources.UnloadAsset(skeletonDataAsset);
	}

	public void setFillShader(string shaderName = "Spine/Skeleton Fill Color")
	{
		foreach (var t in meshRenderer.materials)
		{
			if (t.shader.name == shaderName) continue;
			t.shader = Shader.Find(shaderName);
		}
	}

	public void setMaterialColor(string colorKeyName, Color color, bool shouldClearPreviousProps = true)
	{
		if (meshRenderer is null) return;
		if (shouldClearPreviousProps) _mpb.Clear();
		_mpb.SetColor(colorKeyName, color);
		meshRenderer.SetPropertyBlock(_mpb);
	}

	public void setMaterialFloat(string paramName, float value, bool shouldClearPreviousProps = true)
	{
		if (meshRenderer is null) return;
		if (shouldClearPreviousProps) _mpb.Clear();
		_mpb.SetFloat(paramName, value);
		meshRenderer.SetPropertyBlock(_mpb);
	}

	public void setTintColor(Color tintColor, Color blackColor)
	{
		setFillShader("Spine/Skeleton Tint");
		setMaterialColor("_Color", tintColor);
		setMaterialColor("_Black", blackColor, false);
	}

	public void setFillColor(Color color, float colorAlpha = 1.0f)
	{
		setMaterialColor("_FillColor", color);
		setMaterialFloat("_FillAlpha", colorAlpha, false);
	}

	public void ResetColor()
	{
		setMaterialFloat("_FillAlpha", 0);
		setMaterialColor("_FillColor", Color.white, false);

	}
	
}

