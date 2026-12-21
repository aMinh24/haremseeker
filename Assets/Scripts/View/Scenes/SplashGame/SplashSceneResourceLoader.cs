using System;
using System.Collections;
using System.Collections.Generic;
using Game;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

using NaughtyAttributes;
using UnityEngine.AddressableAssets;
using UnityEngine.ResourceManagement.AsyncOperations;

public partial class SplashScene : MonoBehaviour
{
    private readonly List<string> _addressableEntries = new List<string>()
    {
        "Assets/Prefabs/Subscenes/MysteriousCardReward(Mobile).prefab",
        "Assets/Images/BattleBg/map_tho_1_mobile.jpg",
        "Assets/Spines/Terrain/NenTho/NenTho_SkeletonData.asset",
        "Assets/Libraries/TuanAnh/Prefabs/TinhLinhFireIn.prefab",
        "Assets/Images/resourceIcons/R-42.png",
        "Assets/Spines/Roguelike/campfire/Campfire-anim_SkeletonData.asset",
        "Assets/Images/RougelikeMode/Events/bg_whisper-of-the-cursed.png",
        "Assets/Libraries/TuanAnh/Prefabs/280523/Shiva Effect.prefab",
        "Assets/Images/Runes/Unit Shard/UC-03.png",
        "Assets/Images/avatar/units/M-01.png",
        "Assets/Prefabs/Game/CellWolfTotem.prefab",
        "Assets/Images/RougelikeMode/Relics/RR-01.png",
        "Assets/Effect VFX/RuongDong.asset",
        "Assets/Spines/CharacterV2/Big Wolf/Armored Werewolf_SkeletonData.asset",
        "Assets/Spines/Building/Arena of Glory/Arena of Glory_SkeletonData.asset",
        "Assets/Images/avatar/units/U-17.png",
        "Assets/Spines/Effect/Effect Character-Card/Effect Damage/Spark_SkeletonData.asset",
        "Assets/Libraries/TuanAnh/Prefabs/280523/Laser Beam.prefab",
        "Assets/Images/avatar/users/avatar1.png",
        "Assets/Videos/intro-hq.mp4",
        "Assets/Images/RougelikeMode/Maps/Fairy Forest/Path/Duongdi1.png",
        "Assets/Images/Tutorial/Tutorial V2/Image-State-Tutorial/5-2-c.png",
        "Assets/Spines/Effect/Effect Skill/KhienBaoVe/SheildLight_SkeletonData.asset",
        "Assets/Images/RougelikeMode/Potions/RP-11.png",
        "Assets/Spines/Enemy/Assasin Goblin/Assassin Goblin_SkeletonData.asset",
        "Prefabs/Roguelike/Trap Bear"
    };

    private int _loadedEntryCounter = 0;
    private int _successEntryCounter = 0;
    private int _retryCounter = 0;

    // Hoai Nam: Load Asset Async to memory = 0% to 50% progress
    void OnAssetLoaded(AsyncOperationHandle<object> handle)
    {
        _loadedEntryCounter++;
        
        if (handle.Status == AsyncOperationStatus.Succeeded)
        {
            print($"Asset loaded: {handle.Result}");
            _successEntryCounter++;
        }
        else
        {
            print("Failed to load sprite: " + handle.OperationException);
        }

        var percentage = (float)_loadedEntryCounter / (float)_addressableEntries.Count * 0.5f;
        AuthenticateProgress(value: percentage, duration: .5f);
        if (_loadedEntryCounter != _addressableEntries.Count) return;
        
        if (_successEntryCounter == _loadedEntryCounter)
        {
            CheckForUpdate();
        }
        else
        {
            _retryCounter++;
                
            if (_retryCounter > 3)
            {
                ShowRetryDialog();
            }
            else
            {
                _loadedEntryCounter = 0;
                _successEntryCounter = 0;
                ListAllAddressableGroups();
                print($"Retry loaded addressable ({_retryCounter})");
            }
        }
    }

    void ListAllAddressableGroups()
    {
        LoadingSenceGame.Reset();

        LoadingSenceGame.loadingPrefix = $"{LanguageKeys.SplashSceneLoadingResourceTitle.Text()} ({_retryCounter+1}/3)";
        
        foreach (var address in _addressableEntries)
        {
            Addressables.LoadAssetAsync<object>(address).Completed += OnAssetLoaded;
        }
    }
}