using UnityEngine;
using UnityEngine.UI;
using System.Collections.Generic;
using System;
using TMPro;
using System.Collections;
using System.Linq;
using HaremSeeker.Offline;
using UnityEngine.Serialization;

public class FormController : MonoBehaviour
{
    [Header("Input fields")] [SerializeField]
    private List<TMP_InputField> TMPFields;

    public List<InputField> fields;
    [SerializeField] private bool _usingTmpInput = false;

    [Header("Error")] public TextMeshProUGUI error;
    public Color messageTextColor;
    public Color errorTextColor;

    public Button submitButton;

    // >>>>>> 
    private int _currentInputIndex = 0;
    public event Action<bool> OnFocus;
    public Action OnSubmit = null;

    private void Awake()
    {
        if (error != null)
        {
            error.text = "";
        }

        submitButton?.onClick.RemoveAllListeners();
        submitButton?.onClick.AddListener(Submit);
    }

    private void Update()
    {
        var currentFocusedIndex = _usingTmpInput
            ? TMPFields.FindIndex(item => item.isFocused)
            : fields.FindIndex(item => item.isFocused);
        if (currentFocusedIndex > -1)
        {
            _currentInputIndex = currentFocusedIndex;
        }

        if (Input.GetKeyDown(KeyCode.Tab) && Input.GetKey(KeyCode.LeftShift))
        {
            StartCoroutine(FocusField(-1));
        }
        else if (Input.GetKeyDown(KeyCode.Tab))
        {
            StartCoroutine(FocusField(+1));
        }

        if (Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.KeypadEnter))
        {
            Submit();
        }
    }

    public void Submit()
    {
        if (submitButton != null && !submitButton.interactable) return;
        OnSubmit?.Invoke();
    }

    public void ShowError(string message)
    {
        error.gameObject.SetActive(true);
        if (errorTextColor != null)
        {
            error.color = new Color(errorTextColor.r, errorTextColor.g, errorTextColor.b, 1);
        }

        error.text = message;
    }

    public void ShowMessage(string message)
    {
        error.gameObject.SetActive(true);
        if (messageTextColor != null)
        {
            error.color = new Color(messageTextColor.r, messageTextColor.g, messageTextColor.b, 1);
            ;
        }

        error.text = message;
    }

    public IEnumerator FocusField(int step = 0)
    {
        yield return new WaitForEndOfFrame();
        
        // If there are no fields, return
        if (!fields.Any() && !TMPFields.Any()) yield break;
        
        if (_usingTmpInput)
        {
            _currentInputIndex = Math.Clamp(_currentInputIndex + step, 0, TMPFields.Count - 1);
            TMPFields[_currentInputIndex].ActivateInputField();
        }
        else
        {
            _currentInputIndex = Math.Clamp(_currentInputIndex + step, 0, fields.Count - 1);
            fields[_currentInputIndex].ActivateInputField();
        }
    }

    public void OnLinkClicked()
    {
        OfflineNetworkGuard.Default.RecordBlocked("FormController.OnLinkClicked", "External URL disabled in offline mode");
        Debug.Log("[Offline] External privacy link disabled in offline mode.");
    }
}