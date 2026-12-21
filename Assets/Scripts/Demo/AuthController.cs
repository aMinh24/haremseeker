using System;
using UnityEngine;

public class AuthController : MonoBehaviour
{
    [Header("Form")]
    [SerializeField] private GameObject formLogin;
    [SerializeField] private GameObject formLogout;

    private bool isLoading = false;
    private FormLoginController formLoginCtrl;
    private FormLogoutController formLogoutCtrl;

    private void Awake()
    {
        formLogin.SetActive(true);
        formLogout.SetActive(false);
    }

    // Start is called before the first frame update
    private void Start()
    {

        if (formLogin)
        {
            formLoginCtrl = formLogin.GetComponent<FormLoginController>();
        }
        if (formLogout)
        {
            formLogoutCtrl = formLogout.GetComponent<FormLogoutController>();
        }

        if (Common.gameConfig.AuthToken == null) return;
        formLogin.SetActive(false);
        formLogout.SetActive(true);
    }

    public async void Login()
    {
        string email = formLoginCtrl.inputEmail.text;
        string password = formLoginCtrl.inputPassword.text;

        isLoading = true;

        try
        {
            var loginResult = await GQLController.Instance.Login(email, password);

            Common.gameConfig.Email = email;

            formLogoutCtrl.inputEmail.text = Common.gameConfig.Email;
            formLogoutCtrl.inputToken.text = Common.gameConfig.AuthToken;

            formLogin.SetActive(false);
            formLogout.SetActive(true);

        }
        catch (Exception e)
        {
            Debug.LogException(e);
            Logger.Exception(e);
        }
        finally
        {
            isLoading = false;
        }

    }

    public void Logout()
    {
        isLoading = true;

        Common.gameConfig.AuthToken = null;
        formLogoutCtrl.inputEmail.text = "";
        formLogoutCtrl.inputToken.text = "";
        formLogin.SetActive(true);
        formLogout.SetActive(false);

        isLoading = false;
    }
}
