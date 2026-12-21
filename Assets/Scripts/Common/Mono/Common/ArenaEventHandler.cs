using System;
using Constants;
using NaughtyAttributes;
using UnityEngine;

public class ArenaEventHandler : MonoBehaviour
{
    private void Start()
    {
        global::Common.gameConfig.Arena.RoomNavigationNotifier += HandleRoomNavigation;
    }

    [Button]
    private void TestRoomNavigation()
    {
        HandleRoomNavigation(true, GameScenes.Mobile_ArenaModeScene);
    }
    
    public void HandleRoomNavigation(bool success, GameScenes scene, object data = null)
    {
        switch (scene)
        {
            case GameScenes.Mobile_ArenaModeScene when success:
                Common.LoadScene(GameScenes.BaseScene, new RSLoadSceneData()
                {
                    initSceneData = new RSInitSceneData()
                    {
                        action = SceneActions.OpenArenaModal
                    }
                }, forceRestartScene: false);
                break;
            case GameScenes.Game01 when success:
                Common.LoadScene(GameScenes.Game01, forceRestartScene: true);
                break;
        }
    }
}