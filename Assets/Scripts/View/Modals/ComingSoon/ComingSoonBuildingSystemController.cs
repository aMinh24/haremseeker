using System.Collections;
using System.Collections.Generic;
using UnityEngine;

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
        Application.OpenURL("https://runeseeker.com/white-paper");
        ModalController.Instance.CloseModal();
    }
    
    public void Exit()
    {
        ModalController.Instance.CloseModal();
    }
}
