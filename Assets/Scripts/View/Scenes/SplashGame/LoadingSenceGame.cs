using System.Collections;
using System.Collections.Generic;
using NaughtyAttributes;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class LoadingSenceGame : MonoBehaviour
{
    [Button]
    private void ActionText()
    {
        // Reset();
        //
        // StartCoroutine(FillToPercentage(100, 15));
        //
        // StartCoroutine(Common.delayCoroutine(3, () =>
        // {
        //     StartCoroutine(FillToPercentage(100, 1));
        // }));
    }
    
    public RectTransform RectImage;
    public TextMeshProUGUI textCountLoading;
    public string loadingPrefix = "Loading";
    private float _parentWidth = 0f;
    private float _currentFillAmount = 0.0f;
    private float _currentPercentage = 0.0f;
    private int flag = 0;
    
    private void Start()
    {
        _parentWidth = (float)this.GetComponent<RectTransform>().rect.width-30;
    }

    public void Reset()
    {
        _currentFillAmount = 0;
        RectImage.sizeDelta = new Vector2(0, RectImage.sizeDelta.y);
    }

    public IEnumerator FillToPercentage(float targetPercent, float duration)
    {
        if (targetPercent < _currentPercentage) yield break;
        _currentPercentage = targetPercent;
        flag++;
        var currentFlag = flag;
        
        //wait for WidthParentFillImage
        while (_parentWidth == 0) yield return new WaitForSeconds(0.1f);
        if(currentFlag != flag) yield break;

        var targetFillAmount = _parentWidth/100.0f* (targetPercent);
        var lastCurrentFillAmount = _currentFillAmount;
        
        var elapsedTime = 0f;
        while (elapsedTime < duration)
        {
            elapsedTime += Time.deltaTime;
            var t = elapsedTime / duration;
            var fillAmount = Mathf.Lerp(lastCurrentFillAmount, targetFillAmount, t);
            _currentFillAmount = fillAmount;
            
            // print($"flag: {currentFlag} - fillAmount: {fillAmount}");
            
            if(currentFlag != flag)
            {
                // print($"break flag: {currentFlag} - _currentFillAmount: {_currentFillAmount}");
                yield break;
            }
            
            RectImage.sizeDelta = new Vector2(fillAmount, RectImage.sizeDelta.y);
            
            textCountLoading.text = $"{LanguageKeys.CommonLoading.Text()} {Mathf.RoundToInt((fillAmount/_parentWidth)*100)}%";
            yield return null;
        }

        _currentFillAmount = targetFillAmount;
        // print($"end flag: {currentFlag} - _currentFillAmount: {_currentFillAmount}");
    }
}
