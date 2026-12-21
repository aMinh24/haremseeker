using UnityEngine;
using TMPro;
using System.Collections.Generic;
using System;
using UnityEngine.UI;
using System.Linq;

namespace GameChat
{
    
    public class FriendPopupGroup : MonoBehaviour {
        public enum StatePopUpChat
        {
            Online,
            Blocked
        }
        public StatePopUpChat statePopUp;
        public TextMeshProUGUI title;
        public TextMeshProUGUI counter;
        public RectTransform listRTF;
        public FriendPopupTile friendTileTemplate;
        public RectTransform frameArrow;
   
        public event Action OnUpdate = null;
        public event Action<UserInfoData> OnSelect = null;
        // >>>>>>> 
        private bool _isCollapsed = true;
        private VerticalLayoutGroup _listLayout = null;
        private ContentFitterRefresh _listSizeRefresher = null;
        public Dictionary<string, FriendPopupTile> SavingTile = new Dictionary<string, FriendPopupTile>();
        private void Awake() {
            _listLayout = listRTF.GetComponent<VerticalLayoutGroup>();
;            _listSizeRefresher = GetComponent<ContentFitterRefresh>();
        }
     public void RenderTiles(List<UserInfoData> users)
{
    // Cập nhật counter
     Collapse(true);
    if (counter != null) counter.text = users.Count.ToString();

    HashSet<string> userIds = new HashSet<string>(users.Select(u => u.id));


    var unusedKeys = SavingTile.Keys.Where(key => !userIds.Contains(key)).ToList();
    foreach(var unusedKey in unusedKeys)
    {
        if(SavingTile.TryGetValue(unusedKey, out FriendPopupTile tile))
        {
            Destroy(tile.gameObject);
            SavingTile.Remove(unusedKey);
        }
    }

    foreach(var user in users)
    {
        if(!SavingTile.ContainsKey(user.id))
        {
            var tileGO = Instantiate(friendTileTemplate.gameObject, listRTF);
            var tile = tileGO.GetComponent<FriendPopupTile>();
            tile.gameObject.SetActive(true);
            tile.OnSelect = OnSelect;
            tile.RenderFriend(user);
            SavingTile.Add(user.id, tile);
        }
        else 
        {
            SavingTile[user.id].RenderFriend(user);
        }
    }

   
    OnUpdate?.Invoke();
}

        
        public void Toggle() {
             Collapse(!_isCollapsed);
             
             if(_listSizeRefresher==null) _listSizeRefresher = GetComponent<ContentFitterRefresh>();
             _listSizeRefresher.RefreshContentFitters();
        }
        
        public void Collapse(bool status) {
            _isCollapsed = status;
            listRTF?.gameObject?.SetActive(_isCollapsed);
            
            if (status)
            {
                frameArrow.localRotation = Quaternion.Euler(0, 0, 180f);
            }
            else
            {
                frameArrow.localRotation = Quaternion.Euler(0, 0, 90f);
            }
        }
}
}
