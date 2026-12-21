using System;
using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;

public class DetailTask : MonoBehaviour
{
  public TMP_Text nameTask;
  public Action OnSelect;
  
  public void OnClick()
  {
    OnSelect?.Invoke();
  }
}
