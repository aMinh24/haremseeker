using System.Collections;
using System.Collections.Generic;
using System.Threading.Tasks;
using HaremSeeker.Offline;
using Newtonsoft.Json;
using UnityEngine;
using UnityEngine.UI;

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

            if (isSelected)
            {
                QuestDetailController.QuestTileController = _QuestTileList[index];
                // QuestDetailController.Quest = _QuestTileList[index].Quest;
                // QuestDetailController.State = _QuestTileList[index].State;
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
        _contentFitterRefresh.RefreshContentFitters();
    }
    
}
