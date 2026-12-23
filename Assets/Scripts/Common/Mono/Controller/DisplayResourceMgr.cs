using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Newtonsoft.Json;
using UnityEngine;
using UnityEngine.UI;

public class DisplayResourceMgr : MonoBehaviour
{
    [Header("UI")]
    private RectTransform _objectRTF;

    public Transform ResourceListTrans;
    public GameObject ResourceItemPrefab;
    
    [Header("Data")]
    // TODO: create class for resource management
    public static List<string> DisplayResourceList = new List<string>()
    {
        "R-01",
        "R-05",
        "R-06",
        "R-02",
        "R-04",
        "R-03",
    };
    
    [HideInInspector]
    public List<DisplayResourceItem> resourceOnDisplayList;

    public enum ResourceChangeMode
    {
        Default,
        Animated
    }
    
    public static DisplayResourceMgr Instance {get; private set;}
    
    private readonly Debounce _debounce = new Debounce();

    private void Awake()
    {
        GameStorage.AddRefreshEvent(RefreshDataEvent);
        
        _objectRTF = GetComponent<RectTransform>();

        if (Instance == null) {
            Instance = this;
        }else {
            Destroy(gameObject);
        }

        RefreshLayout();
    }

    private void Start()
    {
        if (Common.gameConfig?.GameStorage?.Resources != null)
        {
            RefreshUI();
        }
    }

    private ResourceChangeMode _rsChangeMode = ResourceChangeMode.Default;
    public void SetResourceChangeMode(ResourceChangeMode mode)
    {
        _rsChangeMode = mode;
        
        switch (mode)
        {
            case ResourceChangeMode.Animated:
                foreach (var resource in resourceOnDisplayList)
                {
                    resource.isAnimated = true;
                }
                break;
            case ResourceChangeMode.Default:
                default:
                    break;
        }
    }
    
    public void RefreshLayout() {
        LayoutRebuilder.ForceRebuildLayoutImmediate(_objectRTF);
    }

    public static async Task<bool> Reload()
    {
        return await GameStorage.ReloadResourceByCategory(ResourceCategories.Resource);
    }
    
    private void RefreshUI()
    {
        var resources = Common.gameConfig?.GameStorage?.Resources;
        if (resources == null || ResourceItemPrefab == null || ResourceListTrans == null || resourceOnDisplayList == null)
            return;

        var addedNew = false;
        foreach (var resourceId in DisplayResourceList)
        {
            var resource = resources.Values.FirstOrDefault(x => x != null && x.ResourceId == resourceId);
            if (resource is null) continue;
            
            var resourceObj = resourceOnDisplayList.FirstOrDefault(x => x != null && x.resourceData != null && x.resourceData.ResourceId == resourceId);
            
            if (resourceObj is null)
            {
                var resourceItem = Instantiate(ResourceItemPrefab, ResourceListTrans);
                resourceItem.SetActive(true);
                var controller = resourceItem.GetComponent<DisplayResourceItem>();
                if (controller == null) continue;
                controller.resourceData = resource;
                controller.SetProductivity();

                resourceOnDisplayList.Add(controller);
                addedNew = true;
            }
            else
            {
                if (_rsChangeMode != ResourceChangeMode.Animated)
                {
                    if (Logger.EnableVerboseLogs) Logger.Info("refresh resoure event", JsonConvert.SerializeObject(resource));
                    resourceObj.resourceData = resource;
                }
                
                resourceObj.SetProductivity();
            }
        }
        
        if (addedNew) RefreshLayout();
    }

    public Transform GetResourceIconTrans(string resourceId)
    {
        if (resourceOnDisplayList == null) return null;
        var resource = resourceOnDisplayList.Find(rs => rs != null && rs.resourceData != null && rs.resourceData.ResourceId == resourceId);

        return resource != null && resource.image != null ? resource.image.transform : null;
    }

    public void LogResources(string messg = ""){
        if (!Logger.EnableVerboseLogs || resourceOnDisplayList == null) return;
        Logger.Info("Log resources", messg);
        foreach(var resource in resourceOnDisplayList){
            if (resource?.resourceData == null) continue;
            Logger.Info("Log resources", resource.resourceData.Name + resource.resourceData.Count.ToString());
        }
    }
    public void SetResourceQuantityById(string resourceId, int quantity)
    {
        if (resourceOnDisplayList == null) return;
        var resource = resourceOnDisplayList.Find(rs => rs != null && rs.resourceData != null && rs.resourceData.ResourceId == resourceId);
        if (resource == null) return;
        
        resource.AddQuantity(quantity);
        
        _debounce.Run((() =>
        {
            if (Logger.EnableVerboseLogs) print("SetResourceQuantityById > reload resource");
            GameStorage.ReloadResourceByCategory(ResourceCategories.Resource);
        }), 3.0f , this);
    }
    
    private void RefreshDataEvent(List<ResourceCategories> categories)
    {
        if (!categories.Contains(ResourceCategories.Resource)) return; 
        if (Logger.EnableVerboseLogs) print("RefreshDataEvent >>>");
        RefreshUI();
    }
    
    private void OnDestroy()
    {
        GameStorage.RemoveRefreshEvent(RefreshDataEvent);
        if (Instance == this) Instance = null;
    }
}
