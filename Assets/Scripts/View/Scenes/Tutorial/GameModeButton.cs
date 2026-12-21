using UnityEngine;
using UnityEngine.UI;

public class GameModeButton : MonoBehaviour
{
    public enum GameModeButtonState
    {
        Locked,
        Default
    }
    public GameObject background;
    public GameObject button;
    public GameObject blockIcon;

    readonly Color activeColor = new Color32(255, 255, 255, 255);
    readonly Color disabledColor =  new Color32(126, 126, 126, 255);

    private GameModeButtonState _State;

    private void Awake()
    {
        SetState(GameModeButtonState.Default);   
    }
    
    public void SetState(GameModeButtonState state)
    {
        _State = state;
        
        switch (state)
        {
            case  GameModeButtonState.Default:
                RenderButton(false);
                break;
            case GameModeButtonState.Locked:
                RenderButton(true);
                break;
        }
    }
    
    public void RenderButton(bool isLocked)
    {
        Image backgroundImage = background.GetComponent<Image>();

        backgroundImage.color = isLocked ? disabledColor : activeColor;

        button.GetComponent<Button>().interactable = !isLocked;
        blockIcon.SetActive(isLocked);
    }
}
