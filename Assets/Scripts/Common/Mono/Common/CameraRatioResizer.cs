using System;
using UnityEngine;

public class CameraRatioResizer : MonoBehaviour
{
    [SerializeField] private Vector2 ratio;
    [SerializeField] private Camera targetCamera;

    private void Awake()
    {
        targetCamera ??= this.GetComponent<Camera>();
        var targetAspect = ratio.x / ratio.y;
        var screenAspect = (float)Screen.height / (float)Screen.width;
        if (!(screenAspect >= targetAspect)) return;
            
        var scaleFactor = screenAspect / targetAspect;
        targetCamera.orthographicSize *= scaleFactor;
    }
}