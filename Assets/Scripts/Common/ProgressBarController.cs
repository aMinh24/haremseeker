using System;
using System.Collections;
using System.Collections.Generic;
using EditorCools;
using NaughtyAttributes;
using TMPro;
using Unity.VisualScripting;
using UnityEngine;
using UnityEngine.Serialization;
using UnityEngine.UI;

using UnityEngine.UI.Extensions;

public class ProgressBarController : MonoBehaviour
{
    [Header("UI")]
    public Image ContainerBackground;

    private RectTransform _ContainerTrans;
    public RectTransform ProgressTrans;
    public RectTransform InnerContainerTrans;
    public RectTransform InnerTrans;

    public TextMeshProUGUI label;
    public Canvas labelCanvas;

    [Header("FX")]
    [SerializeField] private bool _hasFx = true;
    public bool HasFx
    {
        get
        {
            return _hasFx;
        }

        set
        {
            _hasFx = value;
            // OnFxStatusChange();
        }
    }
    [SerializeField] private Transform _fxTF;
    public SpriteMask InnerFxMask;
    [SerializeField, NaughtyAttributes.ReadOnly] private float _fxMaskMinBound;

    [Header("Data")]
    [SerializeField, NaughtyAttributes.ReadOnly] private float _progress;
    public float Progress
    {
        get => _progress;
        set
        {
            _progress = value >= 1.0f ? 1.0f : value;
            StartCoroutine(SetProgressPosition());
        }
    }

    private string _labelText;
    public string labelText
    {
        get => _labelText;
        set
        {
            _labelText = value;
            if (Logger.EnableVerboseLogs) print("value " + value);
            if (!string.IsNullOrEmpty(value))
            {
                label.gameObject.SetActive(true);
                
                if (labelCanvas == null)
                {
                    labelCanvas = label.AddComponent<Canvas>();
                }

                if (HasFx)
                {
                    // labelCanvas.overrideSorting = true;
                    // labelCanvas.sortingLayerName = "Modals";
                    // labelCanvas.sortingOrder = 10;
                }
                
                label.text = value;
            }
            else
            {
                label.gameObject.SetActive(false);
            }
        }
    }

    public Sprite bgDefault;
    public Sprite bgActive;
    public Sprite bgFull;

    private float _basePosX;

    public bool fixedStyle = false;

    private int _offset = 1;

    public enum ProgressBarType
    {
        ProductionBuilding,
        LandInfo
    }

    private void Awake()
    {
        // OnFxStatusChange();
        _fxMaskMinBound = InnerFxMask.transform.localPosition.x;

    }

    private void Start()
    {
        _ContainerTrans = ContainerBackground.GetComponent<RectTransform>();
        
        Common.SetRectTransformRight(InnerTrans,_ContainerTrans.sizeDelta.x);

        StartCoroutine(IE_SetProgressBaseSize());
    }

    public void SetFx(bool active)
    {
        HasFx = active;
    }

    private void OnFxStatusChange()
    {
        ProgressTrans.gameObject.SetActive(!HasFx);
    }

    private IEnumerator IE_SetProgressBaseSize()
    {
        // Wait for 1 frame to calculate real size
        yield return new WaitForEndOfFrame();

        _basePosX = _ContainerTrans.rect.width;

        // var baseWidth = 0f;
        // set width
        // InnerTrans.sizeDelta = new Vector2(baseWidth, InnerTrans.sizeDelta.y);
    }

    public void SetProgress(float progressRatio)
    {
        // Logger.Info("PDebug ", "progress ratio " + progressRatio.ToString());
        Progress = progressRatio;
    }

    public void Reset()
    {
        Progress = 0f;
    }

    private IEnumerator SetProgressPosition()
    {
        // yield return new WaitForSeconds(1f);
        yield return new WaitForEndOfFrame();
        var basePosX = _ContainerTrans.rect.width;
        // var percentage = -_basePosX * (1 - (progress));
        
        var percentage = basePosX * (1-Progress);

        var innerContainerOffset = 4f;
        if (Progress > 0.9f)
        {
            innerContainerOffset = 0f;
        }
        else
        {
            innerContainerOffset = 4f;
        }
        
        Common.SetRectTransformLeft(InnerContainerTrans,innerContainerOffset);
        Common.SetRectTransformRight(InnerContainerTrans,innerContainerOffset);

        Common.SetRectTransformRight(InnerTrans,percentage);
        Common.SetRectTransformLeft(InnerTrans,-percentage);

        var isFull = _progress >= 1.0f;
        SetBackground(isFull);
    }

    private void SetBackground(bool isFull = false)
    {
        if (fixedStyle) return;

        if (isFull && bgFull != null)
        {
            ContainerBackground.sprite = bgFull;
        }
        else
        {
            ContainerBackground.sprite = bgDefault;
        }
    }

}
