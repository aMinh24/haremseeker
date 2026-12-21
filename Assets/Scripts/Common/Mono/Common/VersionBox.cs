using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;

public class VersionBox : MonoBehaviour
{
    private void Start()
    {
        var versionText = this.GetComponent<TextMeshProUGUI>();
        if (ServerController.IsDevServer)
        {
            versionText.text = $"{Application.version} (DEV SERVER)";
            versionText.color = Color.red;
        }
        else
        {
            versionText.text = Application.version;
            Color color = new Color(103f / 255f, 91f / 255f, 79f / 255f);
            versionText.color = color;
        }
    }
}
