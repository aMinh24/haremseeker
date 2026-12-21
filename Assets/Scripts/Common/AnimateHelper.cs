using System;
using Spine.Unity;
using UnityEngine;

public delegate void SpriteLoadedDelegate(String image, String data, Sprite sprite);
public delegate void SkeletonLoadedDelegate(String asset, String data, SkeletonDataAsset skeletonDataAsset);
public delegate void ButtonClickDelegate();


public enum AnimateHelperType
{
	Alpha,
	Scale,
	ScaleAndAlpha,
	Position,
	None,
}

public enum AnimateHelperCurveType
{
	Linear,
	EasyOut,
	EasyInOut,
}

public class AnimateHelper
{
	private SpineAnimator spine;
	private GameObject gameObject;

	private float remaining = 0;
	private float duration = 0;

	public float startValue { get; private set; }
	public float endValue { get; private set; }
	public Vector3 startPoint { get; private set; }
	public Vector3 endPoint { get; private set; }

	public float percent { get; private set; }
	public float value { get; private set; }

	public Vector3 valuePosition = Vector3.zero;
	private bool isPause = false;


	private AnimateHelperType updateType = AnimateHelperType.None;
	private AnimateHelperCurveType curveType = AnimateHelperCurveType.Linear;


	public AnimateHelper(float duration, float startValue = 0, float endValue = 1.0f, AnimateHelperType updateType = AnimateHelperType.None, AnimateHelperCurveType curveType = AnimateHelperCurveType.Linear)
	{
		this.startValue = startValue;
		this.endValue = endValue;
		remaining = this.duration = duration;
		this.updateType = updateType;
		this.curveType = curveType;
	}

	public AnimateHelper(float duration, Vector3 startPoint, Vector3 endPoint, AnimateHelperType updateType = AnimateHelperType.Position, AnimateHelperCurveType curveType = AnimateHelperCurveType.Linear)
	{
		this.startPoint = startPoint;
		this.endPoint = endPoint;
		remaining = this.duration = duration;
		this.updateType = updateType;
		this.curveType = curveType;
	}

	public AnimateHelper(SpineAnimator obj, float duration, float startValue = 0, float endValue = 1.0f, AnimateHelperType updateType = AnimateHelperType.Alpha, AnimateHelperCurveType curveType = AnimateHelperCurveType.Linear)
	{
		spine = obj;
		this.startValue = startValue;
		this.endValue = endValue;
		remaining = this.duration = duration;
		this.updateType = updateType;
		this.curveType = curveType;
	}

	public AnimateHelper(GameObject obj, float duration, float startValue = 0, float endValue = 1.0f, AnimateHelperType updateType = AnimateHelperType.Scale, AnimateHelperCurveType curveType = AnimateHelperCurveType.Linear)
	{
		gameObject = obj;
		this.startValue = startValue;
		this.endValue = endValue;
		remaining = this.duration = duration;
		this.updateType = updateType;
		this.curveType = curveType;
	}

	public AnimateHelper(GameObject obj, float duration, Vector3 startPoint, Vector3 endPoint, AnimateHelperType updateType = AnimateHelperType.Position, AnimateHelperCurveType curveType = AnimateHelperCurveType.Linear)
	{
		gameObject = obj;
		this.startPoint = startPoint;
		this.endPoint = endPoint;
		remaining = this.duration = duration;
		this.updateType = updateType;
		this.curveType = curveType;
	}

	public bool update()
	{

		if (remaining <= 0 || isPause) return false;
		remaining -= Time.deltaTime;

		switch (curveType)
		{
			case AnimateHelperCurveType.Linear:
				percent = 1.0f - (remaining / duration); // 0->1
				break;
			case AnimateHelperCurveType.EasyOut:
				percent = Mathf.Lerp(percent, 1, Time.deltaTime * (9 / duration));
				break;
			case AnimateHelperCurveType.EasyInOut:
				var timePassed = duration - (remaining + Time.deltaTime);
				var factor = timePassed / duration;
				factor = Mathf.SmoothStep(0, 1, factor);
				percent = Mathf.Lerp(0, 1, factor);
				break;
		}



		updateValue(percent);


		if (remaining <= 0)
		{
			percent = 1.0f;
			value = endValue;
			valuePosition = endPoint;
			updateValue(1.0f);
			return false;
		}

		return true;
	}


	private void updateValue(float percent)
	{
		value = startValue + ((endValue - startValue) * percent);

		switch (updateType)
		{
			case AnimateHelperType.Alpha:
			case AnimateHelperType.ScaleAndAlpha:

				if (spine != null) spine.alpha = value;
				if (gameObject != null) Common.setObjOpacity(gameObject, value);

				if (updateType == AnimateHelperType.ScaleAndAlpha)
				{
					if (spine != null) spine.skeletonAnimation.transform.localScale = new Vector3(value, value);
					if (gameObject != null) gameObject.transform.localScale = new Vector3(value, value);
				}

				break;
			case AnimateHelperType.Scale:
				if (spine != null) spine.skeletonAnimation.transform.localScale = new Vector3(value, value);
				if (gameObject != null) gameObject.transform.localScale = new Vector3(value, value);
				break;
			case AnimateHelperType.Position:
				var valueX = startPoint.x + ((endPoint.x - startPoint.x) * percent);
				var valueY = startPoint.y + ((endPoint.y - startPoint.y) * percent);
				valuePosition = new Vector3(valueX, valueY);

				if (spine != null) spine.skeletonAnimation.transform.position = valuePosition;
				if (gameObject != null) gameObject.transform.position = valuePosition;
				break;
		}
	}

	public void reset()
	{
		if (spine != null) spine.alpha = startValue;
		remaining = duration;
	}

	public void stop()
	{
		if (spine != null) spine.alpha = endValue;
		remaining = 0;
	}

	public void pause(bool _isPause)
	{
		isPause = _isPause;
	}

}
