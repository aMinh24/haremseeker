using UnityEngine;
using UnityEngine.UI;
using TMPro;

public class DemoArenaScene : MonoBehaviour {
    public Button findBtn;
    public Button stopFindBtn;
    public TextMeshProUGUI displayText;

    public bool isFinding {
        set { 
            findBtn.gameObject.SetActive(value);
            stopFindBtn.gameObject.SetActive(!value);
        }
    }

    private void Awake() {
        findBtn.gameObject.SetActive(true);
        stopFindBtn.gameObject.SetActive(false);
    }

    public async void Find() {
        await Common.gameConfig.Arena.CreateMatchmakingTicket();
        isFinding= true;
    }
    public async void StopFind() {
        await Common.gameConfig.Arena.CancelMatchmakingTicket();
        isFinding = false;
    }

}