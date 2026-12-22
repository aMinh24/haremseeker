using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using BaseTutorial;
using DG.Tweening;
using JetBrains.Annotations;

using NaughtyAttributes;
using TMPro;
using UnityEngine;
using Image = UnityEngine.UI.Image;

public class ModalNotiTutorial : MonoBehaviour
{
    [Header("Prefab")]
    [SerializeField] GameObject preFabImg;
    [Header("UI")]
    [SerializeField] TMP_Text textNameMission;
    [SerializeField] TMP_Text textBigTitle;
    [SerializeField] Transform contenParent;
   // [Header("Color Card")] 
    //[SerializeField] public Color startColor, endColor;
    [Header("List")] public List<GameObject> _prefabs =new List<GameObject>();
    [Header("Data")] public BaseTutorialMissionTask CurrentTask; //detail information of that content will show in modal
    [Header("Variable")] 
    private int _currentIndexPrefab=0;
    
    //DEBUG
    [Header("DEBUG")] [SerializeField] private int indexGuides=0;
    [SerializeField] private int indexTask=0;
    private void Awake()
    {
      //  CurrentTask = Common.dataNewbieTutorial.Mission[0].En.Tasks[0];
    }

    private void Start()
    {
        preFabImg.SetActive(false);
        textBigTitle.gameObject.SetActive(false);
        RenderUI();
      
    }

    

  

 
    private void AnimateImageColor(CanvasGroup canvasGr)
    {
        canvasGr.alpha = 0.3f;

        canvasGr.DOFade(1, 0.4f).SetEase(Ease.InQuad);
    }

    #region Logic

    private void RenderUI()
    {
        try
        {
            if (CurrentTask?.Guides == null) return;
            List<BaseTutorialMissionGuide> contents = CurrentTask.Guides.ToList();
            if (textNameMission != null) textNameMission.text = CurrentTask.Name;

            BaseTutorialMissionGuide firstContent = contents.FirstOrDefault();
            int firstContentImagesCount = firstContent?.Images?.ToList().Count ?? 0;

            // Case: only one content with multiple images
            if (contents.Count == 1 && firstContentImagesCount > 1)
            {
                StartCoroutine(IERenderContentWithMultipleImages(firstContent));
                return;
            }

            // Case: each image has a corresponding text
            StartCoroutine(IERenderContentWithTextAndImages(contents));
        }
        catch (Exception e)
        {
            Debug.LogError(e.Message);
        }
    }

    private IEnumerator IERenderContentWithMultipleImages(BaseTutorialMissionGuide content)
    {
        for (int i = 0; i < content.Images.ToList().Count; i++)
        {
            GameObject obj = Instantiate(preFabImg, contenParent);
            obj.GetComponentInChildren<TMP_Text>().text = "";
            string pathImage = $"Tutorial/Tutorial V2/Image-State-Tutorial/{content.Images.ToList()[i]}";
            yield return (Common.loadSprite(pathImage, (image, data, sprite) =>
            {
                obj.GetComponent<Image>().sprite = sprite;
            }));
            obj.SetActive(true);
            _prefabs.Add(obj);
        }
        textBigTitle.gameObject.SetActive(true);
        textBigTitle.text = content.Description;
        
        yield return new WaitForSeconds(0.01f);
        AnimateParentCard(contenParent);
        NextPrefabAppear(); //init first card appear
    }

    private IEnumerator IERenderContentWithTextAndImages(List<BaseTutorialMissionGuide> contents)
    {
        foreach (BaseTutorialMissionGuide content in contents)
        {
            GameObject obj = Instantiate(preFabImg, contenParent);
            obj.GetComponentInChildren<TMP_Text>().text = content.Description;
            string pathImage = $"Tutorial/Tutorial V2/Image-State-Tutorial/{content.Images.FirstOrDefault()}";
            yield return (Common.loadSprite(pathImage, (image, data, sprite) =>
            {
                obj.GetComponent<Image>().sprite = sprite;
            }));
            obj.SetActive(true);
            _prefabs.Add(obj);
        }

        yield return new WaitForSeconds(0.01f);
        AnimateParentCard(contenParent);
        NextPrefabAppear(); //init first card appear
    }

    private void AnimateParentCard(Transform parent)
    {
        try
        {
            CanvasGroup canvasG = parent.GetComponent<CanvasGroup>();
            canvasG.alpha = 0;
            canvasG.DOFade(1, 0.1f).SetEase(Ease.OutQuad);
        }
        catch (Exception e)
        {
            Debug.LogException(e);
        }
    }
    #endregion
    #region Action Button

    public void CloseModal()
    {
        ModalController.Instance.CloseModal();
    }

    public void NextPrefabAppear()
    {
        if (_currentIndexPrefab >= _prefabs.Count) return;
        SoundManager.Instance.PlaySfx(SfxClips.Click);
        AnimateImageColor(_prefabs[_currentIndexPrefab].GetComponent<CanvasGroup>());
        _currentIndexPrefab++;
        
    }
    #endregion

    #region DEBUG

    [Button]
    public void DebugIndexGuides()
    {
       

        for (int i = contenParent.childCount - 1; i >0 ; i--)
        {
            Destroy(contenParent.GetChild(i).gameObject);
        }
        _prefabs.Clear();
        _currentIndexPrefab = 0;
            
        CurrentTask = Common.BaseTutorialMissionContentData.Mission[indexGuides+1].En.Tasks.ToList()[indexTask];
        
        preFabImg.SetActive(false);
        textBigTitle.gameObject.SetActive(false);
        RenderUI();
        NextPrefabAppear(); //init first card appear
    }
    

    #endregion
}

