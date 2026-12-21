using System;
using UnityEngine;

public class FallenSacramentoModal : MonoBehaviour
{

    public HeaderController headerController;
    private bool _tabSelected = false;

    //   public GameObject Loader;

    public ProductionBuildingController productionBuildingController;
    public RuneManifestation runeManifestation;

    public GameObject Loader;

    private void Awake()
    {
        Common.SetSortingLayer(Loader.gameObject,"Modals",10);
    }
    

    public void Close()
    {
        Common.LoadScene(GameScenes.BaseScene);
    }

}