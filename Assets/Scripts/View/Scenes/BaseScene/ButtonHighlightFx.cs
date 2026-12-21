using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class ButtonHighlightFx : MonoBehaviour
{
    public GameObject HighlightFx;
    
    public void SetHighlightState(bool isActive)
    {
        HighlightFx.SetActive(isActive);
    }
}
