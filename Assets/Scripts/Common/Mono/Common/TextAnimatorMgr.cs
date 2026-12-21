using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using DG.Tweening;
using TMPro;

public class TextAnimatorMgr : MonoBehaviour
{
    public TMP_FontAsset font;
    public TMP_FontAsset fontOutline;

    public string text = "+10";
    public bool isNum = false;
    public float fontSize = 40f;

    public float textOffset = 12f;

    public Transform offset;

    public Vector3 positionOffset;
    public bool isShaking = true;

    public Color textColor = Color.red;

    private int showCounter = 0;

    public void Click()
    {
        Vector3 vt1 = new Vector3(-2f, -2f, 0f);
        Vector3 vt2 = new Vector3(0f, 0f, 0f);

        CreateObj(Color.white, fontOutline, vt1);
        CreateObj(textColor, font, vt2);
    }
    
    public IEnumerator ShowText(
        string text, 
        float fontSize = 80, 
        float textOffset = 12, 
        Color? color = null, 
        bool isNum = false, 
        Transform parentTransform = null, 
        Vector3? positionOffset = null, 
        bool isShaking = true)
    {
        
        this.text = text;
        this.fontSize = fontSize;
        this.textOffset = textOffset;
        this.isNum = isNum;
        this.isShaking = isShaking;
        if(positionOffset is not null) this.positionOffset = (Vector3)positionOffset;
        if(parentTransform is not null) offset = parentTransform;
        if(color is not null) textColor = (Color)color;

        showCounter = 2;

        Click();

        while (showCounter > 0) yield return new WaitForEndOfFrame();
        yield break;
    }

    private void CreateObj(Color color, TMP_FontAsset csFont, Vector3 vt)
    {
        var obj = new GameObject("TextAnimator");
        obj.transform.SetParent(offset);
        obj.transform.localScale = new Vector3(1f, 1f, 1f);
        obj.SetActive(true);
        var rt = obj.AddComponent<RectTransform>();
        rt.anchoredPosition = vt;
        var with = 400f;
        var delta = rt.sizeDelta;
        delta.x = with * rt.localScale.x;
        rt.sizeDelta = delta;
        obj.transform.localPosition += new Vector3(positionOffset.x, positionOffset.y);

        var tmp = obj.AddComponent<TextMeshProUGUI>();
        color.a = 0;
        tmp.text = text;
        tmp.font = csFont;
        tmp.color = color;
        tmp.fontSize = fontSize;
        tmp.horizontalAlignment = HorizontalAlignmentOptions.Center;
        tmp.verticalAlignment = VerticalAlignmentOptions.Middle;

        this.transform.localPosition = this.transform.localPosition - new Vector3(0, 0, 2);
        try
        {
            StartCoroutine(IE_AnimText(obj, rt, tmp, color));
        }
        catch (Exception e )
        {
            Logger.Exception(e);
        }
    }

    private IEnumerator IE_AnimText(GameObject obj, RectTransform rt, TextMeshProUGUI t, Color color)
    {

        var currentTextOffset = (8.0f / 40.0f) * fontSize;
        
        DOTweenTMPAnimator textAnim2 = new DOTweenTMPAnimator(t);
        for (var i = 0; i < textAnim2.textInfo.characterCount; i++)
        {
            var y = currentTextOffset * i;

            switch (isNum)
            {
                case true:
                    y = currentTextOffset * i;
                    break;
                case false:
                    switch (i % 2)
                    {
                        case 1:
                            y = currentTextOffset;
                            break;
                        case 0:
                        default:
                            y = 0f;
                            break;
                    }
                    break;
            }
          


            textAnim2.DOOffsetChar(i, new Vector3(0, y, 0f), 0f);
            textAnim2.DOScaleChar(i, 0f, 0);
            textAnim2.DOFadeChar(i, 1f, 0.5f).SetDelay(0.05f * i / 2f);
            textAnim2.DOScaleChar(i, 1f, 0.3f).SetEase(Ease.OutBack).SetDelay(0.05f * i / 2f);
            
            if(isShaking)
                textAnim2.DOShakeCharOffset(
                    i,
                    7f,
                    new Vector3(1.2f, 1.2f, 1.2f),
                    10,
                    9f,
                    true
                ).SetLoops(4, LoopType.Yoyo).SetSpeedBased();
       
        }
        
        var sec = (textAnim2.textInfo.characterCount < 5 ? 5 : textAnim2.textInfo.characterCount) * 0.06f;
        if (isNum) sec = 0.45f;
        yield return new WaitForSeconds(sec);
        for (var i = 0; i < textAnim2.textInfo.characterCount; i++)
        {
            textAnim2.DOFadeChar(i, 0f, 0.3f).SetEase(Ease.OutQuad).SetDelay(0.07f * i/2);
        }


        yield return new WaitForSeconds(sec);

        showCounter--;
        Destroy(obj);
    }


}
