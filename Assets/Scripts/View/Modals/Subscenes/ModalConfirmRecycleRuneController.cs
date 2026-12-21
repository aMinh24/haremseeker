using System;
using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class ModalConfirmRecycleRuneController : MonoBehaviour
{
    [SerializeField] private TMP_Text textCountRs;

    public Action actionYes;
    public Action actionNo;


    public void SetEvent(Action aYes,Action aNo, int counter)
    {
        textCountRs.text = counter.ToString();
        actionYes = aYes;
        actionNo = aNo;
    }
    
    
    
    public void OnSelectYes()
    {
        actionYes?.Invoke();
    }

    public void OnSelectNo()
    {
        actionNo?.Invoke();
    }
}
