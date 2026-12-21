using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class BattlePassButtonNotify : MonoBehaviour
{
    private bool _needNotify = false;
    
    public GameObject FlareFx;
    public GameObject ExclamationIcon;
    
    
    public bool needNotify {
        get => _needNotify;
        set
        {
            _needNotify = value;
            var showNotify = value;
            
            FlareFx.SetActive(showNotify);
            ExclamationIcon.SetActive(showNotify);
            
        }
    }
}
