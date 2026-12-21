using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Newtonsoft.Json.Linq;
using UnityEngine;

public partial class GQLController
{
    public async Task<UserInfoData> GetUser(string userId)
    {
        try
        {
            var result = await ServerController.Instance.Client.GetUsersAsync(Common.gameConfig.Session, new[] { userId });
            var user = result.Users.FirstOrDefault();
            if (user == null) return null;
            return UserInfoData.FromIApiUser(user);
        }
        catch (Exception e)
        {
            throw e;
        }
    }
    public async Task<List<UserInfoData>> GetOnlineUsers()
    {
        try
        {
            // var rs = await ServerController.Instance.CallRpcFunc(Common.gameConfig.session, "getidsrandom", new JObject
            // {
            //     ["count"] = 50
            // }.ToString());
            // var result = await ServerController.Instance.Client.GetUsersAsync(Common.gameConfig.session, rs.Data);

            var rs = await ServerController.Instance.Rpc.GetIdsRandom(Common.gameConfig.Session, 50);
            var result = await ServerController.Instance.Client.GetUsersAsync(Common.gameConfig.Session, rs.ids);
            
            var users = new List<UserInfoData>();
            foreach (var user in result.Users)
            {
                Debug.Log($"<color='yellow'>UserController/GetOnlineUsers</color>()=> user:"+user.ToString());
                users.Add(UserInfoData.FromIApiUser(user));
            }
            return users;
        }
        catch (Exception e)
        {
            throw e;
        }
    }
}