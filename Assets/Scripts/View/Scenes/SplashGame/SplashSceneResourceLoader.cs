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

    private readonly List<AsyncOperationHandle<object>> _preloadHandles = new List<AsyncOperationHandle<object>>();
    private int _loadedEntryCounter = 0;
    private int _successEntryCounter = 0;
    private int _retryCounter = 0;
    private SplashPreloadCleanup _preloadCleanupHook;

    [DisallowMultipleComponent]
    private sealed class SplashPreloadCleanup : MonoBehaviour
    {
        public SplashScene Owner;

        private void OnDestroy()
        {
            Owner?.ReleasePreloadHandles();
            Owner = null;
        }
    }

    public void ReleasePreloadHandles()
    {
        for (var i = _preloadHandles.Count - 1; i >= 0; i--)
        {
            var handle = _preloadHandles[i];
            if (!handle.IsValid()) continue;
            handle.Completed -= OnAssetLoaded;
            Addressables.Release(handle);
        }
        _preloadHandles.Clear();
    }

    private void EnsurePreloadCleanupHook()
    {
        if (_preloadCleanupHook != null) return;
        _preloadCleanupHook = GetComponent<SplashPreloadCleanup>();
        if (_preloadCleanupHook == null)
        {
            _preloadCleanupHook = gameObject.AddComponent<SplashPreloadCleanup>();
        }
        _preloadCleanupHook.Owner = this;
    }

    // Hoai Nam: Load Asset Async to memory = 0% to 50% progress
    void OnAssetLoaded(AsyncOperationHandle<object> handle)
    {
        if (this == null) return;

        _loadedEntryCounter++;

        if (handle.Status == AsyncOperationStatus.Succeeded)
        {
            if (Logger.EnableVerboseLogs) print($"Asset loaded: {handle.Result}");
            _successEntryCounter++;
        }
        else
        {
            if (Logger.EnableVerboseLogs) print("Failed to load sprite: " + handle.OperationException);
        }

        if (_addressableEntries.Count == 0) return;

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
                if (Logger.EnableVerboseLogs) print($"Retry loaded addressable ({_retryCounter})");
            }
        }
    }

    void ListAllAddressableGroups()
    {
        ReleasePreloadHandles();
        EnsurePreloadCleanupHook();

        LoadingSenceGame.Reset();

        LoadingSenceGame.loadingPrefix = $"{LanguageKeys.SplashSceneLoadingResourceTitle.Text()} ({_retryCounter+1}/3)";

        foreach (var address in _addressableEntries)
        {
            var handle = Addressables.LoadAssetAsync<object>(address);
            _preloadHandles.Add(handle);
            handle.Completed += OnAssetLoaded;
        }
    }
}