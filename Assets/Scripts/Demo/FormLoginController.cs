using UnityEngine;
using UnityEngine.UI;

public class FormLoginController : MonoBehaviour
{
    [SerializeField] public InputField inputEmail;
    [SerializeField] public InputField inputPassword;

    private void Awake() {
        inputEmail.text = "admin@admin.com";
        inputPassword.text = "dcm123";
    }
}
