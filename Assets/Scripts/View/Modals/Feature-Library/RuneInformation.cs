using System;
using System.Collections;
using System.Collections.Generic;
using DG.Tweening;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public struct Data
{
    public string id;
    public TypeRune typeRune;
    public int start;
    public string nameRune;
    public Data(string id, int start,string name)
    {
        this.id = id;
        this.typeRune = Common.GetTypeRune(id);
        this.start = start;
        this.nameRune = name;
    }
}
public class RuneInformation : MonoBehaviour
{
    public Image backGround;
    public Image iconRune;
    public TMP_Text textName;
    public List<Image> imgSkulls =new List<Image>();
    public CanvasGroup canvasGroup;
    public Action OnSelect;

    public Data dataCard;

    
    private Vector3 originalScale;
    private Vector3 selectedScale = new Vector3(1.06f, 1.06f, 1.06f);
    #region Render

    public void SetData(string nameRune, string pathIcon, Sprite BackGround, int start, bool isActive=false)
    {
        StartCoroutine(Common.loadSprite(pathIcon, loadedImage));
        textName.text = nameRune;
        backGround.sprite = BackGround;
        SetSkull(start);
        if (isActive) canvasGroup.alpha = 1;
        else canvasGroup.alpha = 0.35f;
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

    private void Start()
    {
        originalScale = transform.localScale;
    }

    public void OnCLick() //set event in button
    {
        OnSelect?.Invoke();
        transform.DOScale(selectedScale, 0.3f).SetEase(Ease.OutBounce);
    }
    public void ResetButton()
    {
        // Reset the button to its original scale
        transform.DOScale(originalScale, 0.3f).SetEase(Ease.OutBounce);

        // Optionally, reset color or other properties here
    }
    #endregion
}
