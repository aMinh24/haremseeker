using System;
using System.Collections;
using System.Collections.Generic;
using Spine.Unity;
using TMPro;
using UnityEngine;

public class ItemTask : MonoBehaviour
{
    [SerializeField] private TMP_Text textContent;
    [SerializeField] private GameObject iconTick;
    [SerializeField] private Color disableColor;
    [SerializeField] private GameObject lineWord;
    //FX success task
    [SerializeField] private SkeletonGraphic spineFrame;
    [SerializeField] private SkeletonGraphic spineNoti;
    [SerializeField] private GameObject FXsuccess;
    public Action OnSelect;


/// <param name="Status"> set status of current task</param> (true -> complete)
/// <param name="contents">set data to text</param>
    public void SetData(bool status, string contents)
    {
        try
        {
            Debug.Log("Set Data to item task:"+status+"/"+contents);
            textContent.text = contents;
            if (status)
            {
                iconTick.SetActive(status);
                lineWord.SetActive(true);
                textContent.color = disableColor;
                //turn on FX success task
                try
                {
                    StartCoroutine(IeAnimation());
                }
                catch (Exception e)
                {
                    Debug.Log(e);
                }
            }
        }
        catch (Exception e)
        {
            Debug.LogException(e);
        }
    }

    private IEnumerator IeAnimation()
    {
        yield return new WaitForSeconds(0.5f);
        SoundManager.Instance.PlaySfx(SfxClips.Healing);
        spineFrame.AnimationState.SetAnimation(0, "khung", false);
        FXsuccess.SetActive(true);
        spineNoti.AnimationState.SetAnimation(0, "animation", false);
    }
    #region Action UI

    public void Select()
    {
        OnSelect?.Invoke();
        spineNoti.AnimationState.SetAnimation(0, "animation", false);
    }

    #endregion
}
