using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using BaseTutorial;
using dnntung.Tutorial;
using Game;
using Game.Constants;
using Game.Rougelike;
using Game.Rougelike.Constants;
using Game.Rougelike.Entities;
using Game.TowerMode;
using Game.WaveDefense;
using Newtonsoft.Json;
using Newtonsoft.Json.Serialization;
using Unity.VisualScripting;
using UnityEngine;
using HaremSeeker.Contracts;

public class GameConfig
{
    public ISession Session;
    public string Email = null;
    public string AuthToken = null;
    public UserInfoData Owner = null;
    public readonly List<UnitConfig> Units;
    // public readonly QuestData Quests;
    
    private List<CardConfig> _accountCards;
    public List<CardConfig> AccountCards => _accountCards ??= Common.gameConfig.GameStorage.GetGameCards();
    
    private List<UnitConfig> _accountUnits;
    public List<UnitConfig> AccountUnits => _accountUnits ??= Common.gameConfig.GameStorage.GetGameUnits();
    
    public readonly List<ResourceDB> Resources;
    
    public readonly List<BuildingConfig> Buildings;
    public readonly List<UnitMPConfig> UnitMPs;
    public readonly List<RuneMPConfig> RuneMPs;
    public readonly List<BuildingMPConfig> BuildingMPs;
    public readonly List<HerosSkinMPConfig> HeroSkinMPs;
    public readonly List<EggMPConfig> EggMPs;
    public readonly List<ChestMPConfig> ChestMPs;

    public bool Debug = false;
    public bool AnimatedGameBg = false;
    public bool AutoTest = false;
    public const int GameInitDelay = 30;
    public const int GameCommandPhaseDelay = 20;
    public const int GameCommandPhaseDelayInCampaignMode = 40;
    public bool OriginalStatInPvP = false;

    // Base Building System
    public RougelikeJsonData RougelikeItems => Common.RougelikeItemsData;
    public readonly List<RpcResource> ServerResources = new List<RpcResource>();
    public readonly List<RpcResource> ServerBlueprint = new List<RpcResource>();
    public readonly List<RpcResource> ServerBuildings = new List<RpcResource>();
    public readonly Dictionary<int, RpcGearUpgrade> ServerGearUpgradeInfo = new Dictionary<int, RpcGearUpgrade>();
    public readonly Dictionary<string, UnitScript> ScriptsByUnitId = new Dictionary<string, UnitScript>();
    private TimeSpan _serverTimeSpan;
    public DateTime ServerTime => DateTime.Now.Add(_serverTimeSpan);

    public bool getGuideView(int groupIndex)
    {
        Common.gameConfig.GameStorage.isGuideView.TryGetValue(groupIndex.ToString(), out var value);

        return value;
    }

    public void setGuideView(int groupIndex, bool value)
    {
        if (!Common.gameConfig.GameStorage.isGuideView.TryAdd(groupIndex.ToString(), value))
        {
            Common.gameConfig.GameStorage.isGuideView[groupIndex.ToString()] = value;
            GameStorage.Save();
            Common.print($"setGuideView {groupIndex} > {value}");
        }
    }
    
    public void finishTutorial()
    {
        for (int i = 1; i <= Common.gameConfig.GameStorage.isGuideView.Count; i++)
        {
            setGuideView(i,true);
        }
    }
    
    public Resolution OriginalResolution;

    public bool isGameLoaded = false;
    
    private bool _dailyRewardModalOpen = true;

    public bool dailyRewardModalOpen
    {
        get => _dailyRewardModalOpen;
        set => _dailyRewardModalOpen = value;
    }

    public static readonly RoguelikeConfig Roguelike = new();
    public List<List<int>> AvailableResolution => Common.GetDeviceResolutions();
    public static readonly int MAX_UNIT_SELECTION = 3;
     public static readonly int MAX_WAVE_DEFENSE_CARD_POOL_COUNT = 100;
     public static readonly int MAX_WAVE_DEFENSE_CARD_PER_WAVE = 4;
    public static readonly int MAX_WAVE_DEFENSE_TICKET = 2;
    public static readonly int MAX_RUNE_SKULL = 3;
    public static readonly int MAX_ARENA_WATCHER = 50;
    public static readonly int RUNE_GACHA_COST = 200;
    public static readonly int GAME_MAX_SELECTABLE_CARDS_PER_TURN = 4;
    public static readonly float MOBILE_CUSTOM_MODAL_SCALE = 1.5f;
    public static readonly string LEADERBOARD_TOWER_MODE_ID = "tower-mode";
    public static readonly int MAX_TOWER_MODE_NEAR_PLAYER_COUNT = 30;
    public static readonly int MAX_ARENA_PLAYER = 2;
    public static readonly int ARENA_CHALLENGE_TIMEOUT_DURATION_IN_SEC = 10;
    public static bool ShouldSkipVisual = false;
    public static List<string> GeneratorPipelines = new List<string>();
    public static string GeneratorDomain;
    public static string HIGHLIGHT_COLOR = "#E88931";

    public static readonly List<int> MAX_ARENA_WATCHER_OPTIONS = new List<int>() { 10, 20, 50 };

    // public static readonly Dictionary<string, List<string>> RougelikeMapBlockNamesByTypes =
    //     new Dictionary<string, List<string>>()
    //     {
    //         {MapTerrainCellType.Size1x1.ToString(), new List<string>() {"1x1-1", "1x1-2", "1x1-3", "1x1-4", "1x1-5", "1x1-6", "1x1-7", "1x1-8", "1x1-9"}},
    //         {MapTerrainCellType.Size1x2.ToString(), new List<string>() {"1x2-1", "1x2-2", }},
    //         {MapTerrainCellType.Size2x1.ToString(), new List<string>() {"2x1-1", "2x1-2", }},
    //         {MapTerrainCellType.Size2x2.ToString(), new List<string>() {"2x2-1", "2x2-2", "2x2-3", "2x2-4"}},
    //         {"wall", new List<string>() {"wall-1x1-1", "wall-1x1-2", "wall-1x1-3", "wall-1x1-4"}},
    //         {"particle", new List<string>() {"Road 1", "Road 2", "Road 3", 
    //             // "Particles/Road 4",
    //             // "Particles/Road 5", 
    //             // "Particles/Road 6"
    //         }},
    //         {"plate", new List<string>() {"Base"}}   ,
    //         {"boss_plate", new List<string>() {"BossBase"}}
    //     };
    
    public readonly List<int> AvailableFps = new List<int>() {
             30,
             60,
             120,
             144,
             -1
    };
    public readonly List<AvatarInfoData> AvailableGameAvatars = new List<AvatarInfoData>();
    public readonly List<AvatarFrameInfoData> AvailableGameAvatarFrames = new List<AvatarFrameInfoData>();
    public string clientId;
    public GameStorage GameStorage = new GameStorage(true);
    public readonly GameActionHistory ActionHistory = new GameActionHistory();
    public readonly QuestManager QuestManager = new QuestManager();
    public readonly ChatController Chat = new ChatController();
    public readonly ArenaController Arena = new ArenaController();
    public readonly SimulationController Simulator = new SimulationController();
    public readonly CampaignController Campaign = new CampaignController();
    public readonly WaveDefenseController WaveDefense = new WaveDefenseController();
    public readonly RougelikeController Rougelike = new RougelikeController();
    public readonly TowerController Tower = new TowerController();
    public readonly LoginGuestController LoginGuest = new LoginGuestController();
    public readonly TutorialController Tutorial = new TutorialController();
    
    public readonly HeroLevelController HeroLevel = new HeroLevelController();
    public readonly AchievementController Achievement = new AchievementController();
    
    public string IsClaimCurrentDailyReward = "notcheck";
    public bool IsInBattle = false;
    public GameMode? PlayingMode = null;
    public List<string> latestDailyRewardList = new List<string>();
    // OPEN ALPHA - Set daily rewards threshold
    public int maximumDailyRewards = 7;
    public GameConfig()
    {
        clientId = Guid.NewGuid().ToString();
        Units = new List<UnitConfig>();
        Resources = new List<ResourceDB>();
        Buildings = new List<BuildingConfig>();
        UnitMPs = new List<UnitMPConfig>();
        RuneMPs = new List<RuneMPConfig>();
        BuildingMPs = new List<BuildingMPConfig>();
        HeroSkinMPs = new List<HerosSkinMPConfig>();
        EggMPs = new List<EggMPConfig>();
        ChestMPs = new List<ChestMPConfig>();

        foreach (var item in Common.unitInfoData.unitEnemyTroop)
        {
            var oneUnit = new UnitConfig(item);
            Units.Add(oneUnit);
        }
        
        Resources = Common.buildingInfoData.resources;
        // Quests = Common.questData;
       

        foreach (var item in Common.buildingInfoData.buildings)
        {
            var add = new BuildingConfig(item);
            Buildings.Add(add);
        }
        foreach (var item in Common.marketplaceInfoData.unitMPs)
        {
            var add = new UnitMPConfig(item);
            UnitMPs.Add(add);
        }

        foreach (var item in Common.marketplaceInfoData.runeMPs)
        {
            var add = new RuneMPConfig(item);
            RuneMPs.Add(add);
        }

        foreach (var item in Common.marketplaceInfoData.buildingMPs)
        {
            var add = new BuildingMPConfig(item);
            BuildingMPs.Add(add);
        }
        foreach (var item in Common.marketplaceInfoData.herosSkinMPs)
        {
            var add = new HerosSkinMPConfig(item);
            HeroSkinMPs.Add(add);
        }

        foreach (var item in Common.marketplaceInfoData.eggMPs)
        {
            var add = new EggMPConfig(item);
            EggMPs.Add(add);
        }

        foreach (var item in Common.marketplaceInfoData.chestMPs)
        {
            var add = new ChestMPConfig(item);
            ChestMPs.Add(add);
        }

        GetAvatars();
        GetAvatarFrames();

        Common.print("GameConfig Init Done");
    }

    private void GetAvatars()
    {
        for (int i = 0; i < 41; i++)
        {
            AvailableGameAvatars.Add(new AvatarInfoData
            {
                id = i,
                imgUri = $"battle/avatar{i + 1}.png" 
            });
        }
    }
    
    private void GetAvatarFrames()
    {
        for (int i = 0; i < 13; i++)
        {
            AvailableGameAvatarFrames.Add(new AvatarFrameInfoData
            {
                id = i,
                imgUri = ""
            });
        }
    }
    
    
    public static bool IsMe(string userId)
    {
        return Common.gameConfig?.Owner?.id == userId;
    }

    public void UpdateServerTime(RpcServerInfo serverInfo)
    {
        var dateTime = new DateTime(1970, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc);
        var date = dateTime.AddSeconds( serverInfo.Timestamp/1000/1000/1000 ).ToLocalTime();
        _serverTimeSpan = date.Subtract(DateTime.Now);
    }
    
    
    #region init reload resource events
    
    public void RefreshDataEvent(List<ResourceCategories> categories)
    {
        Common.print($"GameConfig > RefreshDataEvent > {string.Join(",", categories)}");
        
        if(categories.Contains(ResourceCategories.Card)) _accountCards = Common.gameConfig.GameStorage.GetGameCards();
        if(categories.Contains(ResourceCategories.Unit)) _accountUnits = Common.gameConfig.GameStorage.GetGameUnits();
        if(categories.Contains(ResourceCategories.Unit) || categories.Contains(ResourceCategories.Card)) GameStorage.ReimportCards();
    }
    
    public static async Task GetGameResources() {
        Common.gameConfig.ServerResources.Clear();
        Common.gameConfig.ServerBlueprint.Clear();
        Common.gameConfig.ServerBuildings.Clear();
        Common.gameConfig.ServerGearUpgradeInfo.Clear();
        
        Common.gameConfig.ServerResources.AddRange((await ServerController.Instance.RpcClient.ListGameResource(Common.gameConfig.Session, "resource")).ToList());
        Common.gameConfig.ServerBlueprint.AddRange((await ServerController.Instance.RpcClient.ListGameResource(Common.gameConfig.Session, "blueprint")).ToList());
        Common.gameConfig.ServerBuildings.AddRange((await ServerController.Instance.RpcClient.ListGameResource(Common.gameConfig.Session, "building")).ToList());
        Common.gameConfig.ServerGearUpgradeInfo.AddRange(await ServerController.Instance.RpcClient.GetGearConfig(Common.gameConfig.Session));
        
        Common.campaignData.unitScripts.ForEach(item =>
        {
            Common.gameConfig.ScriptsByUnitId.ForceAdd(item.id, item);
        });
        LoadItemsLocale();
    }

    public static void LoadItemsLocale()
    {
        // CAUTION: The elements is called in the order of their dependencies
        // Status Fxs
        
        foreach (var item in Common.unitInfoData.status)
        {
            item.LocaleData.ForceAdd("en", new()
            {
                name = item.name,
                desc = item.desc.ToFormattedItemDescription(new Dictionary<string, string>()
                {
                  
                }, "en")
            },shouldReplace:true);
            item.LocaleData.ForceAdd("vi", new()
            {
                name = item.nameVi,
                desc = item.descVi.ToFormattedItemDescription(new Dictionary<string, string>(), "vi")
            },shouldReplace:true);
            item.LocaleData.ForceAdd("es", new()
            {
                name = item.nameEs,
                desc = item.descEs.ToFormattedItemDescription(new Dictionary<string, string>(), "es")
            },shouldReplace:true);
            item.LocaleData.ForceAdd("fr", new()
            {
                name = item.nameFr,
                desc = item.descFr.ToFormattedItemDescription(new Dictionary<string, string>(), "fr")
            },shouldReplace:true);
            item.LocaleData.ForceAdd("ru", new()
            {
                name = item.nameRu,
                desc = item.descRu.ToFormattedItemDescription(new Dictionary<string, string>(), "ru")
            },shouldReplace:true);
            item.LocaleData.ForceAdd("zh", new()
            {
                name = item.nameZh,
                desc = item.descZh.ToFormattedItemDescription(new Dictionary<string, string>(), "zh")
            },shouldReplace:true);
        }
        
        // Units       
        foreach (var item in Common.unitInfoData.unit)
        {
            item.LocaleData.ForceAdd("en", new DisplayData
            {
                name = item.name,
                desc = item.desc,
                story = item.story
            });
            item.LocaleData.ForceAdd("es", new DisplayData
            {
                name = item.name,
                desc = item.desc,
                story = item.story
            });
            item.LocaleData.ForceAdd("fr", new DisplayData
            {
                name = item.name,
                desc = item.desc,
                story = item.story
            });
            item.LocaleData.ForceAdd("ru", new DisplayData
            {
                name = item.name,
                desc = item.desc,
                story = item.story
            });
            item.LocaleData.ForceAdd("vi", new DisplayData
            {
                name = item.nameVi,
                desc = item.descVi,
                story = item.storyVi
            });
            item.LocaleData.ForceAdd("vi", new DisplayData
            {
                name = item.name,
                desc = item.desc,
                story = item.story
            });
        }
        // Enemies
        foreach (var item in Common.unitInfoData.enemy)
        {
            item.LocaleData.ForceAdd("en", new DisplayData
            {
                name = item.name,
                desc = item.desc,
                story = item.story
            });
            item.LocaleData.ForceAdd("es", new DisplayData
            {
                name = item.nameEs,
                desc = item.desc,
                story = item.story
            });
            item.LocaleData.ForceAdd("fr", new DisplayData
            {
                name = item.nameFr,
                desc = item.desc,
                story = item.story
            });
            item.LocaleData.ForceAdd("ru", new DisplayData
            {
                name = item.nameRu,
                desc = item.desc,
                story = item.story
            });
            item.LocaleData.ForceAdd("vi", new DisplayData
            {
                name = item.nameVi,
                desc = item.descVi,
                story = item.storyVi
            });
            item.LocaleData.ForceAdd("vi", new DisplayData
            {
                name = item.nameZh,
                desc = item.desc,
                story = item.story
            });
        }
        // Troops
        foreach (var item in Common.unitInfoData.troop)
        {
            item.LocaleData.ForceAdd("en", new DisplayData
            {
                name = item.name,
                desc = item.desc,
                story = item.story
            });
            item.LocaleData.ForceAdd("es", new DisplayData
            {
                name = item.nameEs,
                desc = item.desc,
                story = item.story
            });
            item.LocaleData.ForceAdd("fr", new DisplayData
            {
                name = item.nameFr,
                desc = item.desc,
                story = item.story
            });
            item.LocaleData.ForceAdd("ru", new DisplayData
            {
                name = item.nameRu,
                desc = item.desc,
                story = item.story
            });
            item.LocaleData.ForceAdd("vi", new DisplayData
            {
                name = item.nameVi,
                desc = item.descVi,
                story = item.storyVi
            });
            item.LocaleData.ForceAdd("vi", new DisplayData
            {
                name = item.nameZh,
                desc = item.desc,
                story = item.story
            });
        }

        
        foreach (var item in Common.unitInfoData.unitSkills)
        {
            item.LocaleData.ForceAdd("en", new()
            {
                name = item.name,
                desc = item.desc.ToFormattedItemDescription(new Dictionary<string, string>()
                {
                    {"pA", item.pA1.ToString()},
                    {"pB", item.pB1.ToString()},
                    {"pC", item.pC1.ToString()},
                })
            });
            item.LocaleData.ForceAdd("vi", new()
            {
                name = item.nameVi,
                desc = item.descVi.ToFormattedItemDescription(new Dictionary<string, string>()
                {
                    {"pA", item.pA1.ToString()},
                    {"pB", item.pB1.ToString()},
                    {"pC", item.pC1.ToString()},
                }, "vi")
                
            });
            item.LocaleData.ForceAdd("es", new()
            {
                name = item.nameEs,
                desc = item.descEs.ToFormattedItemDescription(new Dictionary<string, string>()
                {
                    {"pA", item.pA1.ToString()},
                    {"pB", item.pB1.ToString()},
                    {"pC", item.pC1.ToString()},
                }, "es")
                
            });
            item.LocaleData.ForceAdd("fr", new()
            {
                name = item.nameFr,
                desc = item.descFr.ToFormattedItemDescription(new Dictionary<string, string>()
                {
                    {"pA", item.pA1.ToString()},
                    {"pB", item.pB1.ToString()},
                    {"pC", item.pC1.ToString()},
                }, "fr")
                
            });
            item.LocaleData.ForceAdd("ru", new()
            {
                name = item.nameRu,
                desc = item.descRu.ToFormattedItemDescription(new Dictionary<string, string>()
                {
                    {"pA", item.pA1.ToString()},
                    {"pB", item.pB1.ToString()},
                    {"pC", item.pC1.ToString()},
                }, "ru")
                
            });
            item.LocaleData.ForceAdd("zh", new()
            {
                name = item.nameZh,
                desc = item.descZh.ToFormattedItemDescription(new Dictionary<string, string>()
                {
                    {"pA", item.pA1.ToString()},
                    {"pB", item.pB1.ToString()},
                    {"pC", item.pC1.ToString()},
                }, "zh")
                
            });
        }
        
        // Roguelike Stories
        Common.RougelikeItemsData.Stories.ForEach(item =>
        {
            item.scenes.ForEach(scene =>
            {
                scene.LocaleData.ForceAdd("en", new DisplayData
                {
                    name = scene.title,
                    desc = scene.desc
                });
                scene.LocaleData.ForceAdd("vi", new DisplayData
                {
                    name = scene.titleVi,
                    desc = scene.descVi
                });
                scene.LocaleData.ForceAdd("es", new DisplayData
                {
                    name = scene.titleEs,
                    desc = scene.descEs
                });
                scene.LocaleData.ForceAdd("fr", new DisplayData
                {
                    name = scene.titleFr,
                    desc = scene.descFr
                });
                scene.LocaleData.ForceAdd("ru", new DisplayData
                {
                    name = scene.titleRu,
                    desc = scene.descRu
                });
                scene.LocaleData.ForceAdd("zh", new DisplayData
                {
                    name = scene.titleZh,
                    desc = scene.descZh
                });
                
                scene.options.ForEach(option =>
                {
                    option.LocaleData.ForceAdd("en", new DisplayData
                    {
                        name = option.title,
                        confirmMsg = option.confirmMessage
                    });
                    option.LocaleData.ForceAdd("vi", new DisplayData
                    {
                        name = option.titleVi,
                        confirmMsg = option.confirmMessageVi
                    });
                    option.LocaleData.ForceAdd("es", new DisplayData
                    {
                        name = option.titleEs,
                        confirmMsg = option.confirmMessageEs
                    });
                    option.LocaleData.ForceAdd("fr", new DisplayData
                    {
                        name = option.titleFr,
                        confirmMsg = option.confirmMessageFr
                    });
                    option.LocaleData.ForceAdd("ru", new DisplayData
                    {
                        name = option.titleRu,
                        confirmMsg = option.confirmMessageRu
                    });
                    option.LocaleData.ForceAdd("zh", new DisplayData
                    {
                        name = option.titleZh,
                        confirmMsg = option.confirmMessageZh
                    });
                });
            });
        });
        
        
        // Rougelike potions
        Common.RougelikeItemsData.Potions.ForEach(item =>
        {
            item.LocaleData.ForceAdd("en", new DisplayData
            {
                name = item.name,
                desc = item.desc.ToFormattedItemDescription(new Dictionary<string, string>()
                {
                    {"pA", item.pA.ToString()},
                    {"pB", item.pB.ToString()},
                })
            });
            item.LocaleData.ForceAdd("vi", new DisplayData
            {
                name = item.nameVi,
                desc = item.descVi.ToFormattedItemDescription(new Dictionary<string, string>()
                {
                    {"pA", item.pA.ToString()},
                    {"pB", item.pB.ToString()},
                }, "vi")
            });
            item.LocaleData.ForceAdd("es", new DisplayData
            {
                name = item.nameEs,
                desc = item.descEs.ToFormattedItemDescription(new Dictionary<string, string>()
                {
                    {"pA", item.pA.ToString()},
                    {"pB", item.pB.ToString()},
                }, "es")
            });
            item.LocaleData.ForceAdd("fr", new DisplayData
            {
                name = item.nameFr,
                desc = item.descFr.ToFormattedItemDescription(new Dictionary<string, string>()
                {
                    {"pA", item.pA.ToString()},
                    {"pB", item.pB.ToString()},
                }, "fr")
            });
            item.LocaleData.ForceAdd("ru", new DisplayData
            {
                name = item.nameRu,
                desc = item.descRu.ToFormattedItemDescription(new Dictionary<string, string>()
                {
                    {"pA", item.pA.ToString()},
                    {"pB", item.pB.ToString()},
                }, "ru")
            });
            item.LocaleData.ForceAdd("zh", new DisplayData
            {
                name = item.nameZh,
                desc = item.descZh.ToFormattedItemDescription(new Dictionary<string, string>()
                {
                    {"pA", item.pA.ToString()},
                    {"pB", item.pB.ToString()},
                }, "zh")
            });
        });
        
        
        // Rougelike relics
        Common.RougelikeItemsData.Relics.ForEach(item =>
        {
            item.LocaleData.ForceAdd("en", new DisplayData
            {
                name = item.name,
                desc = item.desc.ToFormattedItemDescription(new Dictionary<string, string>()
                {
                    {"pA", item.pA.ToString()},
                    {"pB", item.pB.ToString()},
                })
            });
            item.LocaleData.ForceAdd("vi", new DisplayData
            {
                name = item.nameVi,
                desc = item.descVi.ToFormattedItemDescription(new Dictionary<string, string>()
                {
                    {"pA", item.pA.ToString()},
                    {"pB", item.pB.ToString()},
                }, "vi")
            });
            item.LocaleData.ForceAdd("es", new DisplayData
            {
                name = item.nameEs,
                desc = item.descEs.ToFormattedItemDescription(new Dictionary<string, string>()
                {
                    {"pA", item.pA.ToString()},
                    {"pB", item.pB.ToString()},
                }, "es")
            });
            item.LocaleData.ForceAdd("fr", new DisplayData
            {
                name = item.nameFr,
                desc = item.descFr.ToFormattedItemDescription(new Dictionary<string, string>()
                {
                    {"pA", item.pA.ToString()},
                    {"pB", item.pB.ToString()},
                }, "fr")
            });
            item.LocaleData.ForceAdd("ru", new DisplayData
            {
                name = item.nameRu,
                desc = item.descRu.ToFormattedItemDescription(new Dictionary<string, string>()
                {
                    {"pA", item.pA.ToString()},
                    {"pB", item.pB.ToString()},
                }, "ru")
            });
            item.LocaleData.ForceAdd("zh", new DisplayData
            {
                name = item.nameZh,
                desc = item.descZh.ToFormattedItemDescription(new Dictionary<string, string>()
                {
                    {"pA", item.pA.ToString()},
                    {"pB", item.pB.ToString()},
                }, "zh")
            });
        });
        
        // Rougelike traps
        Common.RougelikeItemsData.Traps.ForEach(item =>
        {
            item.LocaleData.ForceAdd("en", new()
            {
                name = item.name,
                desc = item.desc.ToFormattedItemDescription(new Dictionary<string, string>()
                {
                    {"var", item.var.ToString()},
                })
            });
            item.LocaleData.ForceAdd("vi", new()
            {
                name = item.nameVi,
                desc = item.descVi.ToFormattedItemDescription(new Dictionary<string, string>()
                {
                    {"var", item.var.ToString()},
                }, "vi")
            });
            item.LocaleData.ForceAdd("es", new()
            {
                name = item.nameEs,
                desc = item.descEs.ToFormattedItemDescription(new Dictionary<string, string>()
                {
                    {"var", item.var.ToString()},
                }, "es")
            });
            item.LocaleData.ForceAdd("fr", new()
            {
                name = item.nameFr,
                desc = item.descFr.ToFormattedItemDescription(new Dictionary<string, string>()
                {
                    {"var", item.var.ToString()},
                }, "fr")
            });
            item.LocaleData.ForceAdd("ru", new()
            {
                name = item.nameRu,
                desc = item.descRu.ToFormattedItemDescription(new Dictionary<string, string>()
                {
                    {"var", item.var.ToString()},
                }, "ru")
            });
            item.LocaleData.ForceAdd("zh", new()
            {
                name = item.nameZh,
                desc = item.descZh.ToFormattedItemDescription(new Dictionary<string, string>()
                {
                    {"var", item.var.ToString()},
                }, "zh")
            });
        });
        
        // Rougelike GateQuests
        Common.RougelikeItemsData.GateQuests.ForEach(item =>
        {
            item.LocaleData.ForceAdd("en", new()
            {
                name = item.name,
                desc = item.desc.ToFormattedItemDescription(new Dictionary<string, string>())
            });
            item.LocaleData.ForceAdd("vi", new()
            {
                name = item.nameVi,
                desc = item.descVi.ToFormattedItemDescription(new Dictionary<string, string>(), "vi")
            });
            item.LocaleData.ForceAdd("es", new()
            {
                name = item.nameEs,
                desc = item.descEs.ToFormattedItemDescription(new Dictionary<string, string>(), "es")
            });
            item.LocaleData.ForceAdd("fr", new()
            {
                name = item.nameFr,
                desc = item.descFr.ToFormattedItemDescription(new Dictionary<string, string>(), "fr")
            });
            item.LocaleData.ForceAdd("ru", new()
            {
                name = item.nameRu,
                desc = item.descRu.ToFormattedItemDescription(new Dictionary<string, string>(), "ru")
            });
            item.LocaleData.ForceAdd("zh", new()
            {
                name = item.nameZh,
                desc = item.descZh.ToFormattedItemDescription(new Dictionary<string, string>(), "zh")
            });
        });
        
        // Rougelike ScoringCriteria
        Common.RougelikeItemsData.ScoringCriteria.ForEach(item =>
        {
            item.LocaleData.ForceAdd("en", new()
            {
                name = item.name,
                desc = item.description.ToFormattedItemDescription(new Dictionary<string, string>())
            });
            item.LocaleData.ForceAdd("vi", new()
            {
                name = item.nameVi,
                desc = item.descriptionVi.ToFormattedItemDescription(new Dictionary<string, string>(), "vi")
            });
            item.LocaleData.ForceAdd("es", new()
            {
                name = item.nameEs,
                desc = item.descriptionEs.ToFormattedItemDescription(new Dictionary<string, string>(), "es")
            });
            item.LocaleData.ForceAdd("fr", new()
            {
                name = item.nameFr,
                desc = item.descriptionFr.ToFormattedItemDescription(new Dictionary<string, string>(), "fr")
            });
            item.LocaleData.ForceAdd("ru", new()
            {
                name = item.nameRu,
                desc = item.descriptionRu.ToFormattedItemDescription(new Dictionary<string, string>(), "ru")
            });
            item.LocaleData.ForceAdd("zh", new()
            {
                name = item.nameZh,
                desc = item.descriptionZh.ToFormattedItemDescription(new Dictionary<string, string>(), "zh")
            });
        });
        
        // Runes
        foreach (var item in Common.RuneInfoData.terrainShards)
        {
            var dataRs = item.desc.ToFormattedItemDescription(false, new Dictionary<string, string>()
            {
                {"pA", item.pA.ToString()},
                {"pB", item.pB.ToString()},
                {"pC", item.pC.ToString()},
            }, "en");
            item.LocaleData.ForceAdd("en", new()
            {
                name = item.name,
                desc = dataRs.Item1
            });
            item.LocaleData.ForceAdd("vi", new()
            {
                name = item.nameVi,
                desc = item.descVi.ToFormattedItemDescription(new Dictionary<string, string>()
                {
                    {"pA", item.pA.ToString()},
                    {"pB", item.pB.ToString()},
                    {"pC", item.pC.ToString()},
                }, "vi")
            });
            item.LocaleData.ForceAdd("es", new DisplayData
            {
                name = item.nameEs,
                desc = item.descEs.ToFormattedItemDescription(new Dictionary<string, string>()
                {
                    {"pA", item.pA.ToString()},
                    {"pB", item.pB.ToString()},
                    {"pC", item.pC.ToString()},
                }, "es")
            });
            item.LocaleData.ForceAdd("fr", new DisplayData
            {
                name = item.nameFr,
                desc = item.descFr.ToFormattedItemDescription(new Dictionary<string, string>()
                {
                    {"pA", item.pA.ToString()},
                    {"pB", item.pB.ToString()},
                    {"pC", item.pC.ToString()},
                }, "fr")
            });
            item.LocaleData.ForceAdd("ru", new DisplayData
            {
                name = item.nameRu,
                desc = item.descRu.ToFormattedItemDescription(new Dictionary<string, string>()
                {
                    {"pA", item.pA.ToString()},
                    {"pB", item.pB.ToString()},
                    {"pC", item.pC.ToString()},
                }, "ru")
            });
            item.LocaleData.ForceAdd("zh", new DisplayData
            {
                name = item.nameZh,
                desc = item.descZh.ToFormattedItemDescription(new Dictionary<string, string>()
                {
                    {"pA", item.pA.ToString()},
                    {"pB", item.pB.ToString()},
                    {"pC", item.pC.ToString()},
                }, "zh")
            });
            
            item.statusDetails = JsonConvert.DeserializeObject < List<UnitStatus>>(JsonConvert.SerializeObject(dataRs.Item2["statusFxs"]));
        }
        
        foreach (var item in Common.RuneInfoData.unitShards)
        {
            var dataRs = item.desc.ToFormattedItemDescription(false, new Dictionary<string, string>()
            {
                {"pA", item.pA.ToString()},
                {"pB", item.pB.ToString()},
                {"pC", item.pC.ToString()},
            });
            item.LocaleData.ForceAdd("en", new()
            {
                name = item.name,
                desc = dataRs.Item1
            });
            item.LocaleData.ForceAdd("vi", new()
            {
                name = item.nameVi,
                desc = item.descVi.ToFormattedItemDescription(new Dictionary<string, string>()
                {
                    {"pA", item.pA.ToString()},
                    {"pB", item.pB.ToString()},
                    {"pC", item.pC.ToString()},
                }, "vi")
            });
            item.LocaleData.ForceAdd("es", new DisplayData
            {
                name = item.nameEs,
                desc = item.descEs.ToFormattedItemDescription(new Dictionary<string, string>()
                {
                    {"pA", item.pA.ToString()},
                    {"pB", item.pB.ToString()},
                    {"pC", item.pC.ToString()},
                }, "es")
            });
            item.LocaleData.ForceAdd("fr", new DisplayData
            {
                name = item.nameFr,
                desc = item.descFr.ToFormattedItemDescription(new Dictionary<string, string>()
                {
                    {"pA", item.pA.ToString()},
                    {"pB", item.pB.ToString()},
                    {"pC", item.pC.ToString()},
                }, "fr")
            });
            item.LocaleData.ForceAdd("ru", new DisplayData
            {
                name = item.nameRu,
                desc = item.descRu.ToFormattedItemDescription(new Dictionary<string, string>()
                {
                    {"pA", item.pA.ToString()},
                    {"pB", item.pB.ToString()},
                    {"pC", item.pC.ToString()},
                }, "ru")
            });
            item.LocaleData.ForceAdd("zh", new DisplayData
            {
                name = item.nameZh,
                desc = item.descZh.ToFormattedItemDescription(new Dictionary<string, string>()
                {
                    {"pA", item.pA.ToString()},
                    {"pB", item.pB.ToString()},
                    {"pC", item.pC.ToString()},
                }, "zh")
            });
            
            item.statusDetails = JsonConvert.DeserializeObject < List<UnitStatus>>(JsonConvert.SerializeObject(dataRs.Item2["statusFxs"]));
        }

        // rune effect desc
        {
            // terrain effects
            foreach (var item in Common.RuneEffectDescription.terrainEffects)
            {
                item.LocaleData.ForceAdd("en", new DisplayData
                {
                    name = item.name,
                    desc = item.desc.ToFormattedItemDescription(null, "en")
                });
                item.LocaleData.ForceAdd("vi", new DisplayData
                {
                    name = item.nameVi,
                    desc = item.descVi.ToFormattedItemDescription(null, "vi")
                });
                item.LocaleData.ForceAdd("fr", new DisplayData
                {
                    name = item.nameFr,
                    desc = item.descFr.ToFormattedItemDescription(null, "fr")
                });
                item.LocaleData.ForceAdd("es", new DisplayData
                {
                    name = item.nameEs,
                    desc = item.descEs.ToFormattedItemDescription(null, "es")
                });
                item.LocaleData.ForceAdd("ru", new DisplayData
                {
                    name = item.nameRu,
                    desc = item.descRu.ToFormattedItemDescription(null, "ru")
                });
                item.LocaleData.ForceAdd("zh", new DisplayData
                {
                    name = item.nameZh,
                    desc = item.descZh.ToFormattedItemDescription(null, "zh")
                });
            }
        }


        //campaign map
        foreach (var item in Common.campaignData.mapsV2)
        {
            item.LocaleData.ForceAdd("en", new DisplayData { name = item.name });
            item.LocaleData.ForceAdd("vi", new DisplayData { name = item.nameVi });
            item.LocaleData.ForceAdd("fr", new DisplayData { name = item.nameFr });
            item.LocaleData.ForceAdd("es", new DisplayData { name = item.nameEs });
            item.LocaleData.ForceAdd("ru", new DisplayData { name = item.nameRu });
            item.LocaleData.ForceAdd("zh", new DisplayData { name = item.nameZh });

        }
        //campaign litle map
        foreach (var mapv2 in Common.campaignData.mapsV2)
        {
            foreach (var campaignMap in mapv2.stages)
            {
                campaignMap.LocaleData.ForceAdd("en", new DisplayData { name = campaignMap.name });
                campaignMap.LocaleData.ForceAdd("vi", new DisplayData { name = campaignMap.nameVi });
                campaignMap.LocaleData.ForceAdd("fr", new DisplayData { name = campaignMap.nameFr });
                campaignMap.LocaleData.ForceAdd("es", new DisplayData { name = campaignMap.nameEs });
                campaignMap.LocaleData.ForceAdd("ru", new DisplayData { name = campaignMap.nameRu });
                campaignMap.LocaleData.ForceAdd("zh", new DisplayData { name = campaignMap.nameZh });
            }
        }
        //campaign díe scrip
        foreach (var item in Common.campaignData.unitScripts)
        {
            item.LocaleData.ForceAdd("en", new DisplayData
            {
                dieScripts = item.dieScripts,
             
            });
            item.LocaleData.ForceAdd("vi", new DisplayData
            {
                dieScripts = item.dieScripts_vi,
            });
            item.LocaleData.ForceAdd("es", new DisplayData
            {
                dieScripts = item.dieScripts_es,
            });
            item.LocaleData.ForceAdd("fr", new DisplayData
            {
                dieScripts = item.dieScripts_fr,
            });
            item.LocaleData.ForceAdd("ru", new DisplayData
            {
                dieScripts = item.dieScripts_ru,
            });
            item.LocaleData.ForceAdd("zh", new DisplayData
            {
                dieScripts = item.dieScripts_zh,
            });
        }

    }
    
    #endregion
    
    public void ResetAccountCard()
    {
        Common.gameConfig._accountCards = null;
    }
    
    // Tutorial Feature
    public List<string> GameFeatureUnlockList = new()
    {
        Capacity = 0
    };

    public void AddGameFeatureToList(string gameFeatureId)
    {
        Logger.Info("gamefeature", "add " + gameFeatureId);

        GameFeatureUnlockList.Add(gameFeatureId);
    }
    
    public void UnlockGameFeature(GameFeature gameFeature)
    {
        Logger.Info("gamefeature", "unlock " + gameFeature.Id);

        var targetGameFeatureId = GameFeatureUnlockList.FirstOrDefault(gameFeatureId => gameFeatureId == gameFeature.Id);
        if (targetGameFeatureId == null) return;
        
        gameFeature.SetLocker(true,true);
        
        GameFeatureUnlockList.Remove(targetGameFeatureId);
    }
    
    // 
}
