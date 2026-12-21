using System;
using UnityEngine;
using UnityEngine.UI;

public class RangeSliderController : MonoBehaviour {
    [HideInInspector] public Action<float> OnChange = null;
    public Slider slider = null;

    public void OnValueChanged(float value) {
        OnChange?.Invoke(value);
    }
    public void SetValue(float value){ 
        slider.SetValueWithoutNotify(value);
    }
}