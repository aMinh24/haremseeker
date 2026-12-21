using System;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;

public class TextWithLinkBehavior : MonoBehaviour, IPointerClickHandler, IPointerEnterHandler, IPointerExitHandler
{

    private TextMeshProUGUI text;

    private void Awake()
    {
        text = gameObject.GetComponent<TextMeshProUGUI>();
    }

    public void OnPointerEnter(PointerEventData eventData)
    {
        MouseMgr.Instance.setCursor(MouseCursorType.Hand);
     
    }

    public void OnPointerExit(PointerEventData eventData)
    {
        MouseMgr.Instance.setCursor(MouseCursorType.Arrow);
    }


    public void OnPointerClick(PointerEventData eventData)
    {
        // Detect left click only
        if (eventData.button == PointerEventData.InputButton.Left)
        {
            var index = TMP_TextUtilities.FindIntersectingLink(text, Input.mousePosition, Camera.main);
            if (index > -1)
            {
                onNavigate(text.textInfo.linkInfo[index].GetLinkID());
                
            }
           
        }
       
    }

    private void onNavigate(string sceneName)
    {
        try
        {
            var scene = (GameScenes)Enum.Parse(typeof(GameScenes), sceneName);
            Debug.Log("Navigating to scene: " + scene);
            Common.LoadScene(scene);
        }
        catch (Exception e)
        {
            Debug.LogError("Scene not found!");
            Logger.Exception(e);
        }
    }
}