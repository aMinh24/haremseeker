using System;
using System.Collections;
using System.Collections.Generic;
using TMPro;
using Unity.VisualScripting;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.UI;

public class PopUpLevelUp : MonoBehaviour
{
    public TextMeshProUGUI levelText;
    private int _level;
    public GameObject CivicCentreModal;
    public GameObject body;

    public SortingGroup FxSortingGroup;
    private bool _isDry;
    
    private void Update()
    {
        if (_isDry)
        {
            levelText.text = _level.ToString();
            _isDry = false;
        }
    }
    
    public async void Show(int level, float secondsToShow = -1f)
    {
        _level = level;
        _isDry = true;
       await GameStorage.ReloadResourceByCategory(ResourceCategories.Xp);
      //  if (secondsToShow == -1) return;
      //  StartCoroutine(IE_ShowPopupCoroutine(secondsToShow));
    }

    public void ViewAction()
    {
        ModalController.Instance?.CloseModal();
        try
        {
            if (CivicCentreModal == null || ModalController.Instance == null) return;
            ModalController.Instance.OpenModal(CivicCentreModal,
                onModalSpawned: modal =>
                {
                    var controller = modal != null ? modal.GetComponent<CivicCentreController>() : null;
                    if (controller != null) controller.SelectTab(0);
                });
        }
        catch (Exception e)
        {
            Logger.Exception(e);
        }
        /*Common.LoadScene(GameScenes.CivicCentreUI, new RSLoadSceneData()
        {
            initSceneData = new RSInitSceneData()
            {
                btnName = "ClaimGiftLevelUp"
            }
        });*/
    }
    IEnumerator IE_ShowPopupCoroutine(float secondsToShow)
    {
        yield return new WaitForSeconds(secondsToShow);
        ModalController.Instance.CloseModal();
    }
    
}
