using TMPro;
using UnityEngine;

public class ArenaMode : MonoBehaviour
{
    public TextMeshProUGUI ownerName;
    // Start is called before the first frame update
    private void Start()
    {
        if (Common.gameConfig.AuthToken == null) return;
        // ownerName.text = Common.gameConfig.owner.name;
    }
    public void BackToMainScreen()
	{
		Common.LoadScene(GameScenes.BaseScene);
	}
}
