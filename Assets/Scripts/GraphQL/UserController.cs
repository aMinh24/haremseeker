using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using HaremSeeker.Offline;

public partial class GQLController
{
    public async Task<UserInfoData> GetUser(string userId)
    {
        var result = await ServerController.Instance.Client.GetUsersAsync(Common.gameConfig.Session, new[] { userId });
        var user = result?.Users?.FirstOrDefault();
        return user == null ? null : UserInfoData.FromIApiUser(user);
    }

    public Task<List<UserInfoData>> GetOnlineUsers()
    {
        OfflineNetworkGuard.Default.RecordStubbed("GQLController.GetOnlineUsers");
        return Task.FromResult(new List<UserInfoData>());
    }
}
