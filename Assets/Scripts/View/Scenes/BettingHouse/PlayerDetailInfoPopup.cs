using System;
using System.Collections;
using System.Collections.Generic;
using Game.Modals.BrokkrForge;
using UnityEngine;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using Unity.VisualScripting;
using UnityEngine;
using UnityEngine.UI;
using NaughtyAttributes;
using Newtonsoft.Json;
using HaremSeeker.Contracts;

public class PlayerDetailInfoPopup : MonoBehaviour
{
    public GameObject blurLayer;
    public Transform tranformSlot;
    public GameObject prefabsSlot;

    public List<GameObject> inactiveObjects;

    public void Open(RpcResponseOpponentData opponentData)
    {
        
        SetPlayerDetailInfo(opponentData);
    }

    public void SetPlayerDetailInfo(RpcResponseOpponentData opponentData)
    {
        inactiveObjects.Clear();

        var unitList = opponentData.Units.ToList();

        int numberOfItemsToTake = Math.Min(3, unitList.Count);
        for (int i = 0; i < numberOfItemsToTake; i++)
        {
            var slotInfoUnit = Instantiate(prefabsSlot, tranformSlot).GetComponent<SlotInfoUnit>();
            slotInfoUnit.gameObject.SetActive(true);
            slotInfoUnit.unitIndex = i;
            var unitCardList = opponentData.UnitCards.ToList().FindAll(card => card.UnitResourceId == unitList[i].Id);
            var upgradedGearList = opponentData.GearLevels.ToList().FindAll(gear => gear.Id == unitList[i].Id);

            slotInfoUnit.SetData(
                unitList[i],
                unitCardList,
                upgradedGearList
            );

            inactiveObjects.Add(slotInfoUnit.gameObject);
        }
    }

    public void Back()
    {
        // foreach (var item in inactiveObjects)
        // {
        //     Destroy(item.gameObject);
        // }

        ModalController.Instance.CloseModal();
    }
}
