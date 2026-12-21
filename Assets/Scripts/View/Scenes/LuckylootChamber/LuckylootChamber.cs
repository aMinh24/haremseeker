using TMPro;
using UnityEngine;

public class LuckylootChamber : MonoBehaviour
{
    public TextMeshProUGUI ownerName;
    // Start is called before the first frame update
    private void Start()
    {
        if (Common.gameConfig.AuthToken == null) return;
        ownerName.text = Common.gameConfig.Owner.name;
    }

    public void BackToMainScreen()
	{
		Common.LoadScene(GameScenes.BaseScene);
	}
}
