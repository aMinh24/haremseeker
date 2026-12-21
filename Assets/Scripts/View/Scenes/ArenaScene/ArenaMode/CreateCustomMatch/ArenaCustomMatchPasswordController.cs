using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

public class ArenaCustomMatchPasswordController : MonoBehaviour
{
    public InputField passwordField;
    
    private bool _isShown = true;
    private bool _isTyping = false;

    private string _passwordValue;
    // Start is called before the first frame update
    private void Start()
    {
        passwordField.onValueChanged.AddListener(delegate { OnPasswordInputValueChange();  });
    }
    
    private void OnPasswordInputValueChange()
    {
        var passwordValue = passwordField.text;
        if (_isTyping) {
            StopCoroutine("DebouncedInput");
        }
        _isTyping = true;
        StartCoroutine(DebouncedInput(passwordValue));
    }
    
    private IEnumerator DebouncedInput(string text)
    {
        yield return new WaitForSeconds(0.5f);
        SavePassword(text);
        _isTyping = false;
    }

    private void SavePassword(string text)
    {
        _passwordValue = text;
    }

    public string GetPasswordValue()
    {
        if (_passwordValue == "" || _passwordValue == null)
        {
            return null;
        }
        
        return _passwordValue;
    }

    public void SetReadOnly(bool isTrue){
        passwordField.readOnly = isTrue;
    }
    
}
