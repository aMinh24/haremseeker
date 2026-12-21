using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

public class Dot : MonoBehaviour
{
    [Header("List Dot")] 
    public Image backgroundDot;

    public Sprite dotActive;
    public Sprite dotDefault;
    public void SetDataDotItem(bool isActive)
    {
        backgroundDot.sprite = isActive ? dotActive : dotDefault;
    }

}