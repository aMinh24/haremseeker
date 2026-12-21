using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class LandInformationTableRow : MonoBehaviour

{
    public Image icon;
    public TextMeshProUGUI name;
    public TextMeshProUGUI number;
    public ProgressBarController progressBarController;
    
    public void SetValue(string rowFieldName,string rowValue = null, float progressRatio = -1f, string progressLabelText = null)
    {
        number.gameObject.SetActive(progressRatio < 0f || progressLabelText == null);
        progressBarController.gameObject.SetActive(rowValue == null);

        name.text = $"{rowFieldName.Truncate(23)}:";
        name.autoSizeTextContainer = true; 

        if (rowValue != null)
        {
            number.text = rowValue;
            number.autoSizeTextContainer = true;
        }

        if (!(progressRatio >= 0f) || progressLabelText == null) return;
        
        progressBarController.SetProgress(progressRatio);
        progressBarController.labelText =
            progressRatio.Equals(1f) ? LanguageKeys.CommonClaimBtn.Text() : progressLabelText;
    }

}
