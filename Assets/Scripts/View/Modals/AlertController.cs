using UnityEngine;
using UnityEngine.UI;

using TMPro;
using System.Threading.Tasks;
using NaughtyAttributes;


public class AlertController : MonoBehaviour
{

    #region Variables
    public TextMeshProUGUI title;
    public GameObject imageContainer;
    public Image image;
    public TextMeshProUGUI message;
    public GameObject cancelBtn;
    public GameObject okBtn;
    public TextMeshProUGUI okText;
    public TextMeshProUGUI cancelText;
    public Sprite disableSpriteBg;
    public Material disableTextMaterial;


    public Task onOk = null;
    public Task onCancel = null;
    #endregion

    #region Methods

    [Button]
    private void ForceClose()
    {
        ModalController.Instance.CloseModal(this.gameObject);
    }
    public void Ok()
    {
        if (onOk is null) return;
        if (!onOk.IsCompletedSuccessfully)
        {
            onOk.RunSynchronously();
        }
    }
    public void Cancel()
    {
        if (onCancel is null) return;
        if (!onCancel.IsCompletedSuccessfully)
        {
            onCancel.RunSynchronously();
        }
    }

    public void DisableButton(GameObject button)
    {
        button.GetComponent<Image>().sprite = disableSpriteBg;
        var textMesh = button.transform.GetChild(0).GetComponent<TextMeshProUGUI>();
        var topColor = Common.hexColor("#FDEED3");
        var bottomColor = Common.hexColor("#F4CA82");
        textMesh.colorGradient = new VertexGradient(topColor, topColor, bottomColor, bottomColor);
        textMesh.fontSharedMaterial = disableTextMaterial;
    }
    #endregion
}