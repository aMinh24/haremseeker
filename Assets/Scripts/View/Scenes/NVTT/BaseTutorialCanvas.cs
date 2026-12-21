using System.Linq;
using BaseTutorial;
using Newtonsoft.Json;
using UnityEngine;

public class BaseTutorialCanvas : MonoBehaviour
{
    public Canvas canvas;

    private BaseTutorialMission _baseTutorialMission;

    public BaseTutorialMission BaseTutorialMissionData
    {
        get
        {
            return _baseTutorialMission;
        }
        
        set
        {
            _baseTutorialMission = value;
            if (value != null)
            {
                RenderTutorialComponents();
            }
        }
    }
    
    public void Awake()
    {
        gameObject.TryGetComponent(out canvas);
    }

    public void Start()
    {
        ConfigCanvas();
    }

    private void ConfigCanvas()
    {
        // camera
        canvas.renderMode = RenderMode.ScreenSpaceCamera;
        canvas.worldCamera = Camera.main;
        
        // sorting layer
        canvas.sortingLayerName = "Subscene";
        canvas.sortingOrder = 10;

    }
    
    private void RenderTutorialComponents()
    {
        Logger.Info("base tutorial ","render data" +  JsonConvert.SerializeObject(BaseTutorialMissionData));
        
        // Mission tracker panel
        
    }
    
}
