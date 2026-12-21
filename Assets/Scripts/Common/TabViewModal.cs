using System;
using UnityEngine;
using UnityEngine.UI;

public class TabViewModal : MonoBehaviour
{
    public HeaderController headerController;

    public Action OnModalClose;
    public Button closeBtn;

    public void Awake()
    {
        if (closeBtn == null) return;
        
        closeBtn.onClick.AddListener(() =>
        {
            OnModalClose?.Invoke();
            
            ModalController.Instance.CloseModal();
        });
    }
    
    public void SelectTabByIndex(int index)
    {
        headerController.SelectTabByIndex(index);
    }
    
}
