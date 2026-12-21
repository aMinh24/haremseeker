using System.Collections.Generic;
using UnityEngine;

public class BlurCanvasPath:MonoBehaviour
{
    public GameObject topCover;
    public GameObject bottomCover;
    public GameObject leftCover;
    public GameObject rightCover;
    public static BlurCanvasPath Instance { get; private set; }
    
    private int _screenSizeX = 1920;
    private int _screenSizeY = 1080;
    
    private void Awake()
    {
        if (Instance == null)
        {
            Instance = this;
        }
        else
        {
            Destroy(this);
        }
        DontDestroyOnLoad(gameObject);
        
        Hide();

        RescaleCamera();
    }

    public void Show()
    {
        this.gameObject.SetActive(true);
    }

    public void Hide()
    {
        this.gameObject.SetActive(false);
    }
    
    

    private void RescaleCamera()
    {
        if (Screen.width == _screenSizeX && Screen.height == _screenSizeY) return;

        const float targetAspect = 16.0f / 9.0f;
        var windowAspect = (float)Screen.width / (float)Screen.height;
        var scaleHeight = windowAspect / targetAspect;
        var selectedCamera = GetComponent<Camera>();

        var list = new List<GameObject>();
        
        if (scaleHeight < 1.0f)
        {
            list.Add(topCover);
            list.Add(bottomCover);
        }
        else // add pillarbox
        {
            list.Add(leftCover);
            list.Add(rightCover);
        }
        
        foreach (var item in list)
        {
            item.SetActive(true);
        }
        
    }


}