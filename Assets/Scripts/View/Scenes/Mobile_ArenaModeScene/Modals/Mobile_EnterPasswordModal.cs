using System;
using System.Threading.Tasks;
using NaughtyAttributes;
using TMPro;
using UnityEngine;

namespace Mobile.UI.Modals
{
    public class Mobile_EnterPasswordModal : MonoBehaviour
    {
        [SerializeField] private FormController _form;
        [SerializeField] private TMP_InputField _passwordInputField;
        [ReadOnly] public GameObject Loader;
        public Func<string, Task<bool>> onSubmit;

        private void Awake()
        {
            _form.OnSubmit = HandleOnSubmit;
        }

        public void Exit()
        {
            ModalController.Instance.CloseModal();
        }

        public async void HandleOnSubmit()
        {
            var shouldCloseModal = false;
            if (string.IsNullOrEmpty(_passwordInputField.text))
            {
                _form.ShowError(LanguageKeys.EmptyPassword.Text());
                return;
            }
            
            var rs = await onSubmit!.Invoke(_passwordInputField.text);
            if (!rs)
            {
                _form.ShowError(LanguageKeys.Password.Text());
            }
            else{
                Exit();
            }
            if (Loader != null) Loader.SetActive(false);
        }
    }
}