using System;
using System.Collections.Generic;
using DG.Tweening;
using TMPro;
using UnityEngine;
using UnityEngine.UI;


public class HeroInformation : MonoBehaviour
{
    [SerializeField] private Image _icon;
    [SerializeField] private Image _background;
    [SerializeField] private TextMeshProUGUI _name;
    [SerializeField] private CanvasGroup _canvasGroup;
    public Action OnSelect;


    public void SetUp(string id, string name, Sprite background, bool IsActive)
    {
        _background.sprite = background;
        StartCoroutine(Common.RenderUnitAvatar(id, _icon));
        _name.text = name;
        if (IsActive) _canvasGroup.alpha = 1;
        else _canvasGroup.alpha = 0.35f;
    }
    public void OnClick()
    {
        OnSelect?.Invoke();
    }
   
}
