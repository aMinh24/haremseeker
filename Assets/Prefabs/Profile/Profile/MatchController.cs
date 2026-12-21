using System;
using System.Collections;
using System.Collections.Generic;
using Unity.VisualScripting;
using UnityEngine;

public class MatchController : MonoBehaviour
{
    public List<string> gameMode;
    public TabController tabController;
    // public GameObject transformMatch;
    // public GameObject matchPrefabs;
    private enum GameMode
    {
        pvp, tower
  
    };
    
   
    
  
    public void Awake()
    {
        for (int i = 0; i < tabController.tabs.Count; i++)
        {
            // Lấy giá trị enum tương ứng với vị trí của i
            GameMode mode = (GameMode)i;

            // Chuyển giá trị enum thành chuỗi
            string modeString = mode.ToString();

            gameMode.Add(modeString);
            // Gán giá trị enum vào tabController.tabs
            tabController.tabs[i].Content.GetComponent<InitMatchView>().gameMode = modeString;
        }
        

    }

    public void Start()
    {
      
        // print("gameMode :  "  + gameMode);
        // for (int i = 1; i < tabController.tabs.Count; i++)
        // {
        //     // Lấy giá trị enum tương ứng với vị trí của i
        //     GameMode mode = (GameMode)i;
        //
        //     // Chuyển giá trị enum thành chuỗi
        //     string modeString = mode.ToString();
        //
        //     gameMode.Add(modeString);
        //     // Gán giá trị enum vào tabController.tabs
        //     tabController.tabs[i].Content.GetComponent<InitMatchView>().gameMode = modeString;
        // }

    }
    
    // private void Awake()
    // {
    //     tabController.OnTabSelect = OnTabSelectEvent;
    // }
    //
    // private void OnTabSelectEvent(int tabIndex)
    // {
    //     print("selected tab " + tabIndex);
    //
    //     switch (tabIndex)
    //     {
    //         case 0:
    //             gameMode = GameMode.arena.ToString();
    //             break;
    //         case 1:
    //             gameMode = GameMode.tower.ToString();
    //             break;
    //     }
    // }
    
}
