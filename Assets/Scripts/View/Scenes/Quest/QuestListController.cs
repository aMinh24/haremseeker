using System.Collections;
using System.Collections.Generic;
using System.Threading.Tasks;
using Newtonsoft.Json;
using UnityEngine;
using UnityEngine.UI;
using HaremSeeker.Contracts;

public class QuestListController : MonoBehaviour
{
    private ContentFitterRefresh _contentFitterRefresh;
    private ContentSizeFitter _contentSizeFitter;

    private void Awake()
    {
        _contentSizeFitter = GetComponent<ContentSizeFitter>();
        _contentFitterRefresh = GetComponent<ContentFitterRefresh>();
    }

    private int _currentSelectedIndex = -1;
    private List<QuestTileController> _QuestTileList = new List<QuestTileController>();

    public QuestDetailController QuestDetailController;
    public void AddToList(QuestTileController questTileController)
    {
        _QuestTileList.Add(questTileController);
        questTileController.onSelected = HandleOnQuestSelected;
    }

    public void UpdateList(RpcAchievement achievement)
    {
        
    }
    
    private void HandleOnQuestSelected(QuestTileController questTile)
    {
        var selectedIndex = _QuestTileList.FindIndex(item => item == questTile);
        if (selectedIndex < 0) return;

        SelectQuestByIndex(selectedIndex);
        _currentSelectedIndex = selectedIndex;
    }

    public void SelectQuestByIndex(int tabIndex = 0)
    {
        // if (tabIndex == _currentSelectedIndex) return;

        for (int index = 0; index < _QuestTileList.Count; index++)
        {
            var isSelected = index == tabIndex;
            _QuestTileList[index].SetActive(isSelected);

            if (isSelected && QuestDetailController != null)
            {
                QuestDetailController.QuestTileController = _QuestTileList[index];
            }
        }
    }

    // public IEnumerator RefreshLayout()
    // {
    //     yield return new WaitForEndOfFrame();
    //     _contentFitterRefresh.RefreshContentFitters();
    // }

    public void RefreshLayout()
    {
        if (_contentFitterRefresh != null) _contentFitterRefresh.RefreshContentFitters();
    }
    
}
