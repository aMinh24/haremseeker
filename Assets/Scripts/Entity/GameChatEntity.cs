using System.Collections.Generic;

namespace GameChat
{
    public class UnseenMessageNotificationData {
        public string username;
    }
    public class FriendRequestData {
        public string username;
    }
    public class ChatMessageData {
        public string id;
        public UserInfoData user;
        public ChatMessageContent content= new ChatMessageContent {} ; 
    }
    public class ChatChannelData {
        public List<UserInfoData> users = new List<UserInfoData>();
        public string channelId; // chat channel id (API returned)
        public string roomId; // Client returned
        public bool isJoin;
        public List<ChatMessageData> messages = new List<ChatMessageData>();
    }
    public class ChatAction
    {
        public ChatCode code = ChatCode.MESSAGE;
        public ChatChallengeContent challenge = null;
        public ChatMessageContent message = null;
    }

    public class ChatChallengeContent
    {
        public string id;
        public string key;
    }

    public class ChatMessageContent
    {
        public string content = "";
    }

    public enum ChatCode
    {
        MESSAGE = 0,
        BLOCK = 1,
        CHALLENGE = 2
    }
}