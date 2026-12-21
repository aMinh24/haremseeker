using System;
using System.Collections.Generic;
using DG.Tweening;
using TMPro;
using UnityEngine;
using UnityEngine.UI;


public class RuneInformation2 : MonoBehaviour
{
    public Image iconRune;
    public TMP_Text textName;
    public List<GameObject> imgSkulls = new List<GameObject>();
    public CanvasGroup canvasGroup;
    public Action OnSelect;

    public DataCard dataCard;

    private Tween _tween;

    public void SetUp(DataCard rune)
    {
        dataCard = rune;
        StartCoroutine(Common.loadSprite(rune.PathIcon, loadedImage));
        textName.text = rune.NameRune;
        SetSkull(rune.Star);
        if (rune.IsActive) canvasGroup.alpha = 1;
        else canvasGroup.alpha = 0.35f;
    }
    private Vector3 originalScale;
    private Vector3 selectedScale = new Vector3(1.06f, 1.06f, 1.06f);
    #region Render

    private void OnDestroy()
    {
        _tween.Kill();
    }

    private void SetSkull(int star)
    {
        ResetSkulls();
        for (int i = 0; i < star; i++)
        {
            imgSkulls[i].gameObject.SetActive(true);
        }
    }
    private void ResetSkulls()
    {
        foreach (var iconSkull in imgSkulls)
        {
            iconSkull.gameObject.SetActive(false);
        }
    }

    #endregion

    #region Support

    private void loadedImage(string image, string data, Sprite sprite)
    {
        iconRune.sprite = sprite;
    }

    #endregion

    #region Event

    private void Awake()
    {
        originalScale = transform.localScale;
    }

    public void OnCLick() //set event in button
    {
        OnSelect?.Invoke();
    }
    public void ScaleUp(bool Anim)
    {
        if (transform.localScale == selectedScale) return;
        if (_tween != null)
        {
            _tween.Kill();
        }
        if (Anim)
        {
            _tween = transform.DOScale(selectedScale, 0.2f).SetEase(Ease.Flash);
        }
        else
        {
            transform.localScale = selectedScale;
        }
    }
    public void ScaleDown(bool Anim)
    {
        // Reset the button to its original scale
        if (transform.localScale == originalScale) return;
        if (_tween != null)
        {
            _tween.Kill();
        }
        if (Anim)
        {
            _tween = transform.DOScale(originalScale, 0.2f).SetEase(Ease.Flash).OnComplete(()=> _tween = null);
        }
        else
        {
            transform.localScale = originalScale;
            _tween = null;
        }
        // Optionally, reset color or other properties here
    }
    #endregion
}
