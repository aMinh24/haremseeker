using System;
using System.Threading.Tasks;
using UnityEngine;
using UnityEngine.UI;

public class JoinCustomMatchPasswordModalController : MonoBehaviour
{
    public InputField passwordField;
    public GameObject Loader;
    public Func<string, Task<bool>> onSubmit;
    private string _passwordValue;
    public FormController formController;
    // Start is called before the first frame update
    private void Awake() {
        formController = GetComponent<FormController>();
        Loader.SetActive(false);
    }

    private void Start()
    {
        passwordField.onValueChanged.AddListener(delegate { OnPasswordInputValueChange();  });
        formController.OnSubmit = OnSubmit;
    }
    
    private void OnPasswordInputValueChange()
    {
        _passwordValue = passwordField.text;
    }

    public async void OnSubmit()
    {
        Loader.SetActive(true);
        var rs = await onSubmit?.Invoke(_passwordValue);
        if (!rs) {
            Loader.SetActive(false);
            formController.ShowError("Invalid password");
        }
    }

    public void Exit()
    {
        ModalController.Instance.CloseModal();
    }
    
}
