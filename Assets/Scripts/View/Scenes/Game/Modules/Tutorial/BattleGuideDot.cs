using System;
using System.Collections.Generic;
using NaughtyAttributes;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class BattleGuideDot:MonoBehaviour
{
    [SerializeField] private GameObject dot;
    private Color normalColor = Color.clear;
    private Color selectedColor = Color.clear;
    private List<GameObject> allDots = new List<GameObject>();
    private int selectedIndex = 0;

    private void Awake()
    {
        normalColor = Common.hexColor("AF9072");
        selectedColor = Common.hexColor("69482B");
        dot.SetActive(false);
    }

    public void RenderDot(int totalDot)
    {
        if (allDots.Count == totalDot) return;
        
        if (allDots.Count > 0)
        {
            foreach (var oneDot in allDots)
            {
                Destroy(oneDot);
            }
            allDots.Clear();
        }
        
        var allPosX = new List<int> { 0 };
        switch (totalDot)
        {
            case 2: allPosX = new List<int> { -18, 18 }; break;
            case 3: allPosX = new List<int> { -36, 0, 36 }; break;
            case 4: allPosX = new List<int> { -54, -18, 18, 54 }; break;
            case 5: allPosX = new List<int> { -72, -36, 0, 36, 72 }; break;
            case 6: allPosX = new List<int> { -90, -54, -18, 18, 54, 90 }; break;
            case 7: allPosX = new List<int> { -108, -72, -36, 0, 36, 72, 108 }; break;
            case 8: allPosX = new List<int> { -126, -90, -54, -18, 18, 54, 90, 126 }; break;
        }

        for (var i = 0; i < allPosX.Count; i++)
        {
            print($"i {i} {allPosX[i]}");
            var newDot = Common.duplicateObject(dot, new Vector3(allPosX[i], 0), transform);
            SetDotColor(newDot, i == 0 ? selectedColor : normalColor);
            newDot.SetActive(true);
            allDots.Add(newDot);
        }

        selectedIndex = 0;
    }

    public void NextDot(int forcedIndex = -1)
    {
        
        if (forcedIndex >= 0) selectedIndex = forcedIndex;
        else selectedIndex++; 
        
        if (selectedIndex >= allDots.Count) return;

        for (var i = 0; i < allDots.Count; i++)
        {
            var oneDot = allDots[i];
            SetDotColor(oneDot, i == selectedIndex ? selectedColor : normalColor);
        }
    }

    private void SetDotColor(GameObject oneDot, Color color)
    {
        var dotImage = oneDot.GetComponent<Image>();
        dotImage.color = color;
    }
}
