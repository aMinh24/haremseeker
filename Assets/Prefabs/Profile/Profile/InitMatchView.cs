using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class InitMatchView : MonoBehaviour
{
    
    public string gameMode;
    public GameObject matchViewPrefabs;
    public GameObject Loader;
    public void Start()
    {
        Loader.SetActive(true);
        print("gameMode :  "  + gameMode);
        var matchHistoryController = Instantiate(matchViewPrefabs, transform).GetComponent<MatchHistoryController>();
        matchHistoryController.Loader = Loader;
        matchHistoryController.gameMode = gameMode;
        matchHistoryController.GetMatches();
        matchHistoryController.gameObject.SetActive(true);
        Loader.SetActive(false);
    }
  
}
