using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using HaremSeeker.Contracts;

public class ComingSoonBuildingSystemController : MonoBehaviour
{
    // Start is called before the first frame update
    private void Start()
    {
        
    }

    // Update is called once per frame
    private void Update()
    {
        
    }

    public void openRskWhitePaperURL()
    {
        NetworkGuard.Default.RecordBlocked("ComingSoonBuildingSystemController.openRskWhitePaperURL", "External URL disabled in offline mode");
        Debug.Log("[Offline] External white paper link disabled in offline mode.");
        ModalController.Instance.CloseModal();
    }
    
    public void Exit()
    {
        ModalController.Instance.CloseModal();
    }
}
