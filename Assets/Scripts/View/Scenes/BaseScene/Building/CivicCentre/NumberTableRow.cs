using System;
using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class NumberTableRow : MonoBehaviour
{
    public Image icon;
    public TextMeshProUGUI name;
    public TextMeshProUGUI number;

    private void Awake()
    {
        name.autoSizeTextContainer = true;
        number.autoSizeTextContainer = true;
    }
}
