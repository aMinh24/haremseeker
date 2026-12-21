using UnityEngine;

public class ToolbarButton : MonoBehaviour {
    public GameObject WarningIcon;
    public GameObject FlareFx;
    private bool _needNotify = false;
    public bool needNotify {
        get => _needNotify;
        set {
            _needNotify = value;
            WarningIcon.SetActive(value);
            FlareFx.SetActive(value);
        }
    }
    
    private void Awake()
    {
        DeviceScale();
    }
    
    private void DeviceScale()
    {
        var fxScale = new Vector3(0f,0f,0f);

        if (
            Common.IsTablet
        )
        {
            fxScale = new Vector3(0.4f,0.4f,0.4f);
        }
        else
        {
            fxScale = new Vector3(0.7f,0.7f,0.7f);
        }

        if (FlareFx != null)
        {
            foreach (Transform child in FlareFx.transform)
            {
                child.localScale = fxScale;
            }
        }
    }
}