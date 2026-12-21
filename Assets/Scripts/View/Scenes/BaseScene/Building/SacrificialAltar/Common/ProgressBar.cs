using UnityEngine;
using TMPro;

public class ProgressBar : MonoBehaviour {
    public GameObject progressBar;
    public TextMeshProUGUI progressText;
    public RectTransform innerRTF;
    public RectTransform outerRTF;
    public void SetProgress(float progress) {
        innerRTF.sizeDelta = new Vector2(outerRTF.sizeDelta.x * progress, innerRTF.sizeDelta.y);
    }
}