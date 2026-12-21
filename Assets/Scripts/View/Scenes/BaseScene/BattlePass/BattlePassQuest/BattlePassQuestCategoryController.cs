using System.Collections;
using System.Collections.Generic;
using System.Threading.Tasks;
using UnityEngine;

public class BattlePassQuestCategoryController : MonoBehaviour
{
    public List<BattlePassQuestController> questCategoryList = new List<BattlePassQuestController>();

    public async Task Init()
    {
        questCategoryList.ForEach(async (questCategory) =>
        {
            if (questCategory.gameObject.activeSelf)
            {
                await questCategory.Reload();
            }
        });
    }
}
