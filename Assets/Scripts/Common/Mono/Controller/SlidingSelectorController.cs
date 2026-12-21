using UnityEngine;
using UnityEngine.UI;
using TMPro;
using System.Collections.Generic;
using System;

public class SlidingSelectorController : MonoBehaviour {
    public Button prevBtn;
    public Button nextBtn; 
    public TextMeshProUGUI label;
    public List<string> values;
    private bool _isDisabled = false;
    public bool isDisabled {
        get => _isDisabled;
        set {
            _isDisabled = value;
            UpdateStatus();
        }
    }
    private int _currentIndex = 0;
    public int currentIndex {
        get => _currentIndex;
        set {
            _currentIndex = value;
            UpdateStatus();
        }
    }
    public Action<int> onSelectionChange = null;

    private void Start()
    {
        values ??= new List<string>();
    }
    public void SelectNext() {
        _currentIndex = Math.Clamp(_currentIndex+1, 0, values.Count-1);
        UpdateStatus();
        onSelectionChange?.Invoke(_currentIndex);

    }
    public void SelectPrev() {
        _currentIndex = Math.Clamp(_currentIndex-1, 0, values.Count-1);
        onSelectionChange?.Invoke(_currentIndex);
        UpdateStatus();
        onSelectionChange?.Invoke(_currentIndex);

    }
    public void UpdateStatus() {
        nextBtn.interactable = !_isDisabled && _currentIndex < values.Count - 1;
        prevBtn.interactable= !_isDisabled && _currentIndex > 0;
        label.text=values[_currentIndex];
    }
}