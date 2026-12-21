using System;
using GameChat;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

public class ArenaChatPopup : MonoBehaviour, IDeselectHandler, IPointerEnterHandler, IPointerExitHandler
{
    public InputField chatInputField;
    public GameObject messageContainer;

    [HideInInspector]
    public ChatPopup CurrentChatPopup;

    private bool _mouseIsOver = false;

    private void Awake()
    {
        CurrentChatPopup = this.GetComponent<ChatPopup>();
    }

    private void HandleOnTriggerFocus(bool status, bool force = false)
    {
        if (Input.GetKeyDown(KeyCode.Return)) return;
        if (status == messageContainer?.activeSelf) return;
        if (!status && !force) return;
        messageContainer?.SetActive(status);
    }
    
    private void OnEnable() {
        EventSystem.current.SetSelectedGameObject(gameObject);
        CurrentChatPopup.OnBeforeMessageShow += HandleOnBeforeMessageShow;
    }
 
    public void OnDeselect(BaseEventData eventData) {
        //Close the Window on Deselect only if a click occurred outside this panel
        if (!_mouseIsOver)
            Close();
    }

    private void HandleOnBeforeMessageShow()
    {
        ChatController.Seen(Common.gameConfig.Arena.CurrentCustomMatch.MatchId);
        HandleOnTriggerFocus(true, true);
    }

    private void Update()
    {
        HandleOnTriggerFocus(chatInputField?.isFocused ?? false);
    }

    public void OnPointerEnter(PointerEventData eventData) {
        _mouseIsOver = true;
        EventSystem.current.SetSelectedGameObject(gameObject);
    }
     
    public void OnPointerExit(PointerEventData eventData) {
        _mouseIsOver = false;
        EventSystem.current.SetSelectedGameObject(gameObject);
    }

    public void Close()
    {
        HandleOnTriggerFocus(false, true);
    }

    public void OnSelect(BaseEventData eventData)
    {
        HandleOnTriggerFocus(chatInputField?.isFocused ?? false);
    }
}