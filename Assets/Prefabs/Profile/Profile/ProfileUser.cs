using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Newtonsoft.Json;
using UnityEngine;
using UnityEngine.UI;
using TMPro;
using HaremSeeker.Contracts;
public class ProfileUser : MonoBehaviour
{
    public TextMeshProUGUI namePlayerTextMeshProUGUI;
    public PlayerAvatarLevel PlayerAvatarLevel;
    public GameObject prefabsUnit, tranformUnit;
    
    public bool isEnemy;
    public List<MatchHistoryEntity.InforUnitHistory> listEnemyUnit;
    public List<MatchHistoryEntity.InforUnitHistory> listUnit;

    public RpcUserInfo PlayerInfo;

    public void OnEnable()
    {
        
        if (isEnemy)
        {
            return;
        }
        else
        {
            PlayerAvatarLevel.playerAvatar.RenderAvatar(
                Common.gameConfig.Owner.avatarGame,
                Common.gameConfig.Owner.avatarFrame);
        }
    }
    private bool isDestroyed = false;

    private void OnDestroy()
    {
        isDestroyed = true; // Đánh dấu đối tượng đã bị hủy
    }

    public  async Task SetDataUser(string userId )
    {
        
        if (isDestroyed) return;
        var usersRs = await GetPlayerInfo(userId);
        
        if (usersRs != null && usersRs.Count > 0)
        {
            
            print("User rs : "  + usersRs);
            PlayerInfo = usersRs[0];
            if (PlayerInfo == null) return;
            
            try
            {
                if (isEnemy)
                {

                    int indexAvatar = 0;
                    int indexFrame = 0;
                    if (!string.IsNullOrEmpty(PlayerInfo.AvatarUrl) && int.TryParse(PlayerInfo.AvatarUrl,out var indexTemp1))
                    {
                        indexAvatar = indexTemp1;
                    }
                    if (!string.IsNullOrEmpty(PlayerInfo.AvatarFrameUrl) && int.TryParse(PlayerInfo.AvatarFrameUrl,out var indexTemp2))
                    {
                        indexFrame = indexTemp2;
                    }
                    
                    
                    PlayerAvatarLevel.playerAvatar.RenderAvatar(
                       indexAvatar,indexFrame
                    );
                    
                    if (listEnemyUnit != null)
                    {
                        foreach (var inforUnitHistory in listEnemyUnit.ToList())
                        {
                            if (inforUnitHistory == null || prefabsUnit == null || tranformUnit == null) continue;
                            print("rs id : enemy unit " + inforUnitHistory.resource_id);
                            var unitPlayerObj = Instantiate(prefabsUnit, tranformUnit.transform);
                            if (unitPlayerObj == null) return;
                            UnitPlayer unitPlayer=unitPlayerObj.GetComponent<UnitPlayer>();
                            unitPlayer.gameObject.SetActive(true);
                            unitPlayer.SetDataUnit(inforUnitHistory.resource_id, inforUnitHistory.hp_percentage_left);
                        }
                    }

                }
                else
                {
                    try
                    {
                        PlayerAvatarLevel.playerAvatar.RenderAvatar(
                            Common.gameConfig.Owner.avatarGame,
                            Common.gameConfig.Owner.avatarFrame);
                    }
                    catch (Exception e)
                    {
                       Debug.LogError(e.Message);
                    }
                    
                    if (listUnit != null)
                    {
                        foreach (var inforUnitHistory in listUnit.ToList())
                        {
                            if (inforUnitHistory == null || prefabsUnit == null || tranformUnit == null) continue;
                            print("rs id unit: " + inforUnitHistory.resource_id);
                            var unitPlayerObj = Instantiate(prefabsUnit, tranformUnit.transform);
                            if (unitPlayerObj == null) return;
                            UnitPlayer unitPlayer=unitPlayerObj.GetComponent<UnitPlayer>();
                           
                            unitPlayer.gameObject.SetActive(true);
                            unitPlayer.SetDataUnit(inforUnitHistory.resource_id, inforUnitHistory.hp_percentage_left);

                        }
                    }

                }

                if (prefabsUnit != null) prefabsUnit.SetActive(false);
            }
            catch(Exception e)
            {
                Debug.LogError(e.Message);
            }
            // PlayerAvatarLevel.playerAvatar.RenderAvatar(string.IsNullOrEmpty(PlayerInfo.AvatarUrl) ? 0 : int.Parse(PlayerInfo.AvatarUrl),
            //     string.IsNullOrEmpty(PlayerInfo.AvatarFrameUrl) ? 0 : int.Parse(PlayerInfo.AvatarFrameUrl));

            namePlayerTextMeshProUGUI.text = PlayerInfo.DisplayName;
            PlayerAvatarLevel.level = PlayerInfo.Level;
        
         

        }
    }
    
    public async Task<List<RpcUserInfo>> GetPlayerInfo(string userId)
    {
        try
        {
            var rs = await ServerController.Instance.RpcClient.GetUsersInfo(Common.gameConfig.Session, new []{userId}
                );
            return rs?.ToList();
        }
        catch (Exception e)
        {
            Logger.Exception(e);
        }

        return null;
    }
    // public async Task<IApiUsers> GetPlayerInfo(string userId)
    // {
    //     try
    //     {
    //         var rs = await ServerController.Instance.Client.GetUsersAsync(Common.gameConfig.Session, new List<string>() { userId });
    //         return rs;
    //     }
    //     catch (Exception e)
    //     {
    //         Logger.Exception(e);
    //     }
    //
    //     return null;
    // }
}
