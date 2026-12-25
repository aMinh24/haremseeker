using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using BaseTutorial;
using Newtonsoft.Json;
using UnityEngine;
using HaremSeeker.Contracts;

public class BaseTutorialController : MonoBehaviour
{
    [Header("UI")] 
    public GameObject BaseTutorialCanvasTemplate;
    public BaseTutorialCanvas baseTutorialCanvas;

    [Header("Data")] private BaseTutorialMissionProgressList ProgressList;
    public static BaseTutorialController Instance
    {
        get;
        private set;
    }


    private void Awake()
    {
        
        if (Instance == null)
        {
            Instance = this;
        }
        else if (Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        DontDestroyOnLoad(gameObject);

        UnityThread.initUnityThread();
        
        ProgressList = Common.gameConfig.GameStorage.baseTutorialMissionProgressList;
    }
    
    void Start()
    {
        GetCurrentMission();
    }

    // save / load mission progress from server
    private async Task SaveProgress()
    {
        await GameStorage.Save();
    }

    // render mission
    public void GetCurrentMission()
    {
        var currentMission = ProgressList.GetCurrentProgress();
        if (currentMission == null)
        {
            Reset();
            return;
        }
        
        // Compose data
        var mission = Common.BaseTutorialMissionContentData.Mission.Find(item => item.Id == currentMission.Id);
        var questDict = Common.gameConfig.GameStorage.QuestDictionary;
        RpcAchievement achievement = null;
        if (questDict != null && questDict.TryGetValue(QuestCategories.tutorial.ToString(), out var tutorialGroup) && tutorialGroup?.Achievements != null)
        {
            achievement = tutorialGroup.Achievements.FirstOrDefault(item => item.Id == currentMission.Id);
        }
        
        var baseTutorialData = new BaseTutorialMission(mission,currentMission,achievement);
        
        RenderMission(baseTutorialData);
    }

    public void OnTaskDone(int taskIndex)
    {
        ProgressList.Update(ProgressList.GetCurrentProgress().Id,taskIndex);
        SaveProgress();
    }

    public void OnMissionDone()
    {
        
    }
    
    public void RenderMission(BaseTutorialMission baseTutorial)
    {
        CreateBaseTutorialCanvas();

        baseTutorialCanvas.BaseTutorialMissionData = baseTutorial;
    }
    
    // create canvas
    private BaseTutorialCanvas CreateBaseTutorialCanvas()
    {
        if (baseTutorialCanvas != null) return baseTutorialCanvas;
        
        var canvasObject = Instantiate(BaseTutorialCanvasTemplate, transform.parent);
        canvasObject.TryGetComponent(out baseTutorialCanvas);
        
        return baseTutorialCanvas;
    }
    
    // custom components
    
    private void OnDestroy()
    {
        Reset();
        if (Instance == this)
        {
            Instance = null;
        }
    }

    private void Reset()
    {
        if (baseTutorialCanvas != null)
        {
            Destroy(baseTutorialCanvas.gameObject);
            baseTutorialCanvas = null;
        }
    }
}
