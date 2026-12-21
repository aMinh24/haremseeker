using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Game.WaveDefense.Entities;
using HaremSeeker.Offline;
using Newtonsoft.Json;
using TMPro;
using UnityEngine;
using UnityEngine.Serialization;
using UnityEngine.UI;

public class UnitPlayer : MonoBehaviour
{
    public Image imgAvatarUnit;
    public Image blurImgAvater;
    public void SetDataUnit(string resource_id, float hp)
    {
        print("UnitPlayer: " +  resource_id);
        blurImgAvater.gameObject.SetActive(hp == 0);
        StartCoroutine(Common.RenderUnitAvatar(resource_id, imgAvatarUnit));
    }

    

}
