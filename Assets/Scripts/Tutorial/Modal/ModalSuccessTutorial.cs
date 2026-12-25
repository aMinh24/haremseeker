using System;
using System.Collections;
using System.Collections.Generic;
using DG.Tweening;
using System.Threading.Tasks;
using BaseTutorial;
using NaughtyAttributes;
using Spine.Unity;
using TMPro;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Serialization;

public class ModalSuccessTutorial : MonoBehaviour
{
    [SerializeField] private GameObject _objNewMission;
    [SerializeField] private GameObject _objSuccessTask;
    [SerializeField] private TMP_Text textNameMission;
    [SerializeField] private TMP_Text textNameGuide;
    [SerializeField] private TMP_Text textContentTask;

    [SerializeField] private ContentFitterRefresh _contentRefresh;
    [SerializeField] private SkeletonAnimation skeletonVFX;
    [SerializeField] private GameObject _objFX;

    [SerializeField] private GameObject _objNotiEndTutorial;

    private string _currentMissionId;
    
    public Action<string> OnModalOpen;
    public Func<string,Task> OnModalClose;

    private void OnDestroy()
    {
        OnModalClose?.Invoke(_currentMissionId);
    }

    private void Start()
    {
        OnModalOpen?.Invoke(_currentMissionId);
    }

    /*private void Awake()
    {
        _objNewMission.SetActive(false);
        _objSuccessTask.SetActive(false);
    }*/

    //overload to 2 type modal : NewMission & SuccessMission
    /// <summary>
    /// New Mission
    /// </summary>
    /// <param name="nameMission"></param>
    public void SetData(BaseTutorialMissionContent missionContent)
    {
        if (missionContent?.CurrentLang == null) return;
        //sound fx complete task
        SoundManager.Instance?.PlaySfx(SfxClips.NewMission);
        _currentMissionId = missionContent.Id;
        
        StartCoroutine(SetDataIE(missionContent.CurrentLang.Name));
    }

    private IEnumerator SetDataIE(string nameMission)
    {
        
        _objSuccessTask.SetActive(false);
        
        textNameMission.text = nameMission;
        InitVFX(true);
        yield return new WaitForSeconds(0.2f);
        _objNewMission.SetActive(true);
    }
    /// <summary>
    /// Task completed
    /// </summary>
    /// <param name="nameGuide"></param>
    /// <param name="contentTask"></param>
    public void SetData(string nameGuide,string contentTask)
    {
       
        StartCoroutine(SetDataIE(nameGuide, contentTask));
    }

    private IEnumerator SetDataIE(string nameGuide,string contentTask)
    {
        // Wait before starting task completion
        yield return new WaitForSeconds(0.8f);

        // Play the completion sound effect and show the completion effect
        SoundManager.Instance.PlaySfx(SfxClips.CompleteTask);
        FxCompleteTask(_objSuccessTask.GetComponent<CanvasGroup>());

        // Hide the new mission object
        _objNewMission.SetActive(false);

        // Set the guide name and task content
        textNameGuide.text = nameGuide;
        textContentTask.text = contentTask;

        // Show the success task object
        _objSuccessTask.SetActive(true);

        // Wait for the end of the frame before refreshing content fitters
        yield return new WaitForEndOfFrame();
        _contentRefresh.RefreshContentFitters();
    }

    //default : 250
    //fx end Tutotrial : 380
    public void ModalEndTutorial()
    {
        //sound fx complete tutorial
        SoundManager.Instance.PlaySfx(SfxClips.NewMission);
        StartCoroutine(IEModalEndTutorial());
    }
    private IEnumerator IEModalEndTutorial()
    {
        InitVFX(newMission:true);
        _objFX.transform.localScale =new (338f, 338f, 338f);
        yield return new WaitForSeconds(0.1f);
        _objNotiEndTutorial.SetActive(true);
    }
    public IEnumerator DestroyTimer(float value, Action onTimeOut = null)
    {
        yield return new WaitForSeconds(value);
        if (this == null || gameObject == null) yield break;
        var canvasGroup = this.GetComponent<CanvasGroup>();
        if (canvasGroup == null)
        {
            onTimeOut?.Invoke();
            ModalController.Instance?.CloseModal(gameObject);
            yield break;
        }
        canvasGroup.DOFade(0, 0.8f)
            .SetEase(Ease.InQuart)
            .OnComplete(() =>
            {
                if (this == null || gameObject == null) return;
                onTimeOut?.Invoke();
                ModalController.Instance?.CloseModal(gameObject);
            });
    }

    #region Animate
    private void InitVFX(bool newMission=true)
    {
        try
        {
            skeletonVFX.gameObject.SetActive(true);
            _objFX.GetComponent<ParticleSystem>().Play();
            Canvas canvas = GetComponent<Canvas>();
            //set state animaiton
            string FXnewMission=newMission?"2" : "1";
            skeletonVFX.AnimationState.SetAnimation(0, FXnewMission, false);
            //set layer animation
            skeletonVFX.gameObject.GetComponent<SortingGroup>().sortingOrder = canvas.sortingOrder ;
        }
        catch (Exception e)
        {
            Debug.LogException(e);
        }
    }

    private void FxCompleteTask(CanvasGroup canvasGR)
    {
        //Y : 0 -> 170
        //opacity : 0 ->1
        canvasGR.alpha = 0f;
        
        //creat sequence animation
        Sequence sequence = DOTween.Sequence();

        RectTransform rectTran = canvasGR.GetComponent<RectTransform>();
        sequence.Append(rectTran.DOAnchorPosY(rectTran.anchoredPosition.y+170f , 0.4f).SetEase(Ease.OutExpo));
       
        sequence.Join(canvasGR.DOFade(1f, 0.4f).SetEase(Ease.OutExpo));
    }
    
    #endregion
   

    #region debug

    [Button]
    public void debugRenderEndModal()
    {
        ModalEndTutorial();
    }

    [Button]
    public void debugRenderCompleteTask()
    {
        SetData("Rune rune", "123123123123");
        StartCoroutine(DestroyTimer(2f));
    }
    [Button]
    public void debugRenderCompleteMission()
    {
      //  SetData("Rune rune");
        StartCoroutine(DestroyTimer(2f));
    }
    #endregion
}
