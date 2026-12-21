using UnityEngine;
using UnityEngine.UI;

using TMPro;
using System.Threading.Tasks;


public class ConfirmController : MonoBehaviour
{
    #region Variables
    [Header("UI")]
    public TextMeshProUGUI title;
    public TextMeshProUGUI message;
    [Header("Buttons")]

    public GameObject ButtonGroup;
    
    public Button okBtn;
    public TextMeshProUGUI okText;

    public GameObject ResourceObject;
    public Image ResourceIcon;
    public TextMeshProUGUI ResourceName;
    
    public Button cancelBtn;
    public TextMeshProUGUI cancelText;
    
    public bool reverseButtons = false;
    
    [Header("Styles")]
    public Sprite PirmaryBtnBg;
    public Sprite SecondaryBtnBg;
    
    public Color PrimaryColor;
    public Color SecondaryColor;

    [HideInInspector] public Task onOk = null;
    [HideInInspector] public Task onCancel = null;
    
    #endregion

    #region Methods

    public void Awake()
    {
        ResourceObject.SetActive(false);
    }
    
    public void Start()
    {
        SetButtonStyles();
    }
    
    private void SetButtonStyles()
    {
        var buttonLayout = ButtonGroup.GetComponent<HorizontalLayoutGroup>();
        
        buttonLayout.reverseArrangement = reverseButtons;

        // cancelBtn.image.sprite = reverseButtons ? PirmaryBtnBg : SecondaryBtnBg;
        // cancelText.color = reverseButtons ? PrimaryColor : SecondaryColor;
        //
        // okBtn.image.sprite = reverseButtons ? SecondaryBtnBg : PirmaryBtnBg;
        // okText.color = reverseButtons ? SecondaryColor : PrimaryColor;
        // ResourceName.color = reverseButtons ? SecondaryColor : PrimaryColor;
    }

    public void SetResource(string resourceId, int amount)
    {
        ResourceObject.SetActive(true);
        StartCoroutine(Common.RenderResourceIcon(resourceId,ResourceIcon));

        ResourceName.text = amount.ToString();
        okText.alignment = TextAlignmentOptions.Bottom;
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
    #endregion
}