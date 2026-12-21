using UnityEngine;
using UnityEngine.UI;
using System;
using System.Collections.Generic;
using System.Text.RegularExpressions;

public class ChangeNameForm : MonoBehaviour {
    public GameObject NameSectionGO;
    [Header("Inputs")]
    public InputField nameInputField;
    [Header("Other")]
    public GameObject Loader;
    [HideInInspector] public Action onNameChanged = null;

    private string _currentName;
    private FormController _form;

    private void Awake() {
        _form = GetComponent<FormController>();
        _form.OnSubmit = Save;
        gameObject.SetActive(false);
    }

    private void OnEnable() {
        _currentName = Common.gameConfig.Owner.name;
        nameInputField.text = _currentName;
    }
    public void Init() {
        NameSectionGO.SetActive(false);
        gameObject.SetActive(true);
        StartCoroutine(_form.FocusField());
    }
    private bool ValidateName(string name) {
        string pattern = @"^\w+$";
        Regex regex = new Regex(pattern);
        if (!regex.IsMatch(name)) {
            _form.ShowError("Username can only have letters and numbers");
            _form.FocusField();
            return false;
        }
        return true;
    }
    public async void Save() {
        string inputName = nameInputField.text.Trim();
        Logger.Info("ChangeNameForm/Save", $"inputName={inputName}");
        
        Tracker.Instance.TrackActionEvent(EventName.changeName.ToString());
        
        if (string.IsNullOrEmpty(inputName)) {
            _form.ShowError("Invalid username!");
            StartCoroutine(_form.FocusField());

            return;
        };
        try {
            Common.isValidUsername(inputName);
        } catch (Exception e) {
            Logger.Warning(e.Message);
            _form.ShowError(e.Message);
            StartCoroutine(_form.FocusField());

            return;
        }

        if (inputName == _currentName) {
            Close();
            return;
        }

        Loader.SetActive(true);
        try {
            await ServerController.Instance.Client.UpdateAccountAsync(Common.gameConfig.Session, inputName);
            Common.gameConfig.Owner.name = inputName;
            onNameChanged?.Invoke();
            Close();
        }catch(Exception e) {
            _form.ShowError(e.Message);
            StartCoroutine(_form.FocusField());
        }finally {
            Loader.SetActive(false);
        }
    }

    public void Close() {
        nameInputField.text="";
        _form.ShowError("");
        gameObject.SetActive(false);
        NameSectionGO.SetActive(true);
    }
}