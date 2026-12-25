# 08 — UI Prefab Modularization Audit

- Generated: `2026-12-25 00:50:14`
- Unity: `6000.3.22f1`
- Target Prefabs Audited: **140** (modified: **19**)
- Total Inline Prefab Size: **43.00 MB -> 41.62 MB**
- Total Inline GameObjects: **14,393 -> 14,211** (`-182`)
- Extracted Sub-Prefabs: **2** (`ModalLazyTabs` group entries: **9**, `PackSeparately`)
- Dropdowns Converted to Dynamic Prefab: **0**
- Dead Inactive GameObjects Removed: **73** (1 subtrees)
- Unnecessary `raycastTarget`s Disabled: **716**
- Missing Scripts (modified prefabs re-open check): **0**
- Broken `ModalLazyTabs` Addressable GUIDs: **0**
- Warnings: **15**
- Errors: **0**

## Warnings (Skipped Saves With Pre-Existing Missing Scripts)

- `[UI-DECOMPOSE] Skipping save for prefab with 2 pre-existing missing script(s): Assets/Prefabs/MarketPlaceV2/Button-Exchange.prefab`
- `[UI-DECOMPOSE] Skipping save for prefab with 5 pre-existing missing script(s): Assets/Prefabs/MarketPlaceV2/Frame Popup MarketPlace.prefab`
- `[UI-DECOMPOSE] Skipping save for prefab with 3 pre-existing missing script(s): Assets/Prefabs/MarketPlaceV2/ModalMarketPlace-Demo.prefab`
- `[UI-DECOMPOSE] Skipping save for prefab with 2 pre-existing missing script(s): Assets/Prefabs/MarketPlaceV2/Popup-Change-resource.prefab`
- `[UI-DECOMPOSE] Skipping save for prefab with 1 pre-existing missing script(s): Assets/Prefabs/Modals/ArenaLeaderboardModal.prefab`
- `[UI-DECOMPOSE] Skipping save for prefab with 1 pre-existing missing script(s): Assets/Prefabs/Modals/BaseBuildingSystem/FallenSacramento/FallenSacramento(Mobile).prefab`
- `[UI-DECOMPOSE] Skipping save for prefab with 1 pre-existing missing script(s): Assets/Prefabs/Modals/BaseBuildingSystem/HatchingEgg/HatchingEggModal.prefab`
- `[UI-DECOMPOSE] Skipping save for prefab with 1 pre-existing missing script(s): Assets/Prefabs/Modals/BaseBuildingSystem/IronManufacturer/IronManufactureModal(Mobile).prefab`
- `[UI-DECOMPOSE] Skipping save for prefab with 1 pre-existing missing script(s): Assets/Prefabs/Modals/BaseBuildingSystem/OvergeardBlackSmith/OvergearedBlacksmithModal(Mobile).prefab`
- `[UI-DECOMPOSE] Skipping save for prefab with 7 pre-existing missing script(s): Assets/Prefabs/Modals/BaseBuildingSystem/WarfareBarrack/WarfareBarracksModal.prefab`
- `[UI-DECOMPOSE] Skipping save for prefab with 1 pre-existing missing script(s): Assets/Prefabs/Modals/BattlePass.prefab`
- `[UI-DECOMPOSE] Skipping save for prefab with 1 pre-existing missing script(s): Assets/Prefabs/Modals/GeneralLeaderboardModal.prefab`
- `[UI-DECOMPOSE] Skipping save for prefab with 1 pre-existing missing script(s): Assets/Prefabs/Modals/Mobile_WaveDefenseLeaderboardModal.prefab`
- `[UI-DECOMPOSE] Skipping save for prefab with 6 pre-existing missing script(s): Assets/Prefabs/Modals/Quest/QuestModal.prefab`
- `[UI-DECOMPOSE] Skipping save for prefab with 1 pre-existing missing script(s): Assets/Prefabs/Modals/Rougelike/RougelikeStatViewer.prefab`

## Before / After Summary Table

| Prefab | BaseScene | Nested | Size KB (Before→After) | GOs (Before→After) | Tabs Ext. | DD Conv. | Dead GOs | Raycasts Off | Missing (B→A) | Notes |
| --- | :---: | :---: | ---: | ---: | ---: | ---: | ---: | ---: | :---: | --- |
| `Assets/Prefabs/Modals/ArenaMode/Frame Popup - ArenaMode 1.prefab` | Yes | No | 3796 → 3796 | 528 → 528 | 0 | 0 | 0 | 0 | 0 → 0 |  |
| `Assets/Prefabs/Modals/ModalMissonReward.prefab` | No | No | 2812 → 2812 | 120 → 120 | 0 | 0 | 0 | 0 | 0 → 0 |  |
| `Assets/Prefabs/Modals/LazyTabs/CivicCentreModal_Mobile/Tab_0_CivicCentreLevel.prefab` | No | No | 2613 → 1620 | 169 → 96 | 0 | 0 | 73 | 11 | 0 → 0 |  |
| `Assets/Prefabs/Modals/Quest/QuestModal.prefab` | No | No | 1677 → 1677 | 452 → 452 | 0 | 0 | 0 | 0 | 6 → 6 | skipped-save (6 pre-existing missing script(s)) |
| `Assets/Prefabs/WaveDefense/Frame Popup - WaveDefense.prefab` | Yes | No | 1454 → 1454 | 213 → 213 | 0 | 0 | 0 | 0 | 0 → 0 |  |
| `Assets/Prefabs/Modals/ArenaMode/Frame Popup - ArenaMode.prefab` | No | No | 1184 → 1184 | 414 → 414 | 0 | 0 | 0 | 0 | 0 → 0 |  |
| `Assets/Prefabs/Modals/ArenaMode/ArenaModal-Mobile.prefab` | No | No | 758 → 758 | 385 → 385 | 0 | 0 | 0 | 0 | 0 → 0 |  |
| `Assets/Prefabs/Subscenes/MysteriousCardReward(Mobile).prefab` | Yes | No | 667 → 667 | 35 → 35 | 0 | 0 | 0 | 0 | 0 → 0 |  |
| `Assets/Prefabs/Modals/BaseBuildingSystem/BrokkrForge/Frame Popup - Brokk.prefab` | Yes | Yes | 613 → 594 | 211 → 211 | 0 | 0 | 0 | 77 | 0 → 0 | RuleD skipped (nested inside another prefab) |
| `Assets/Prefabs/Modals/LazyTabs/Library/LibraryTab_Stat.prefab` | No | Yes | 602 → 602 | 174 → 174 | 0 | 0 | 0 | 0 | 0 → 0 | RuleD skipped (nested inside another prefab) |
| `Assets/Prefabs/Modals/CardDesk/CardDeskModal(M2).prefab` | Yes | No | 588 → 588 | 338 → 338 | 0 | 0 | 0 | 0 | 0 → 0 |  |
| `Assets/Prefabs/Modals/LazyTabs/Library/LibraryTab_Arena.prefab` | No | Yes | 584 → 584 | 175 → 175 | 0 | 0 | 0 | 0 | 0 → 0 | RuleD skipped (nested inside another prefab) |
| `Assets/Prefabs/Modals/BaseBuildingSystem/BrokkrForge/BrokkrForgeModal(MOBILE) -FullScene.prefab` | No | No | 574 → 557 | 199 → 199 | 0 | 0 | 0 | 73 | 0 → 0 |  |
| `Assets/Prefabs/Modals/BaseBuildingSystem/ArtworkConstruction/ArtworkConstructionMobile(M2)).prefab` | Yes | Yes | 574 → 574 | 226 → 226 | 0 | 0 | 0 | 0 | 0 → 0 | RuleD skipped (nested inside another prefab) |
| `Assets/Prefabs/Modals/BaseBuildingSystem/ArtworkConstruction/ArtworkConstructionMobile.prefab` | No | No | 558 → 450 | 227 → 191 | 1 | 0 | 0 | 63 | 0 → 0 |  |
| `Assets/Prefabs/MarketPlaceV2/Popup-Change-resource.prefab` | No | Yes | 553 → 553 | 26 → 26 | 0 | 0 | 0 | 0 | 2 → 2 | skipped-save (2 pre-existing missing script(s)) |
| `Assets/Prefabs/Modals/BaseBuildingSystem/CivicCentre/LandInformation.prefab` | No | No | 552 → 539 | 194 → 194 | 0 | 0 | 0 | 43 | 0 → 0 |  |
| `Assets/Prefabs/Modals/BaseBuildingSystem/HatchingEgg/HatchingEggModalMobile(M2).prefab` | No | Yes | 545 → 538 | 226 → 226 | 0 | 0 | 0 | 63 | 0 → 0 | RuleD skipped (nested inside another prefab) |
| `Assets/Prefabs/Modals/BaseBuildingSystem/BrokkrForge/BrokkrForgeModal.prefab` | No | No | 533 → 533 | 193 → 193 | 0 | 0 | 0 | 0 | 0 → 0 |  |
| `Assets/Prefabs/Modals/BaseBuildingSystem/HatchingEgg/HatchingEggModal.prefab` | No | No | 531 → 531 | 215 → 215 | 0 | 0 | 0 | 0 | 1 → 1 | skipped-save (1 pre-existing missing script(s)) |
| `Assets/Prefabs/Modals/BaseBuildingSystem/CivicCentre/LandInformation/LandInformationTableRow.prefab` | No | Yes | 530 → 512 | 27 → 27 | 0 | 0 | 0 | 9 | 0 → 0 | RuleD skipped (nested inside another prefab) |
| `Assets/Prefabs/Modals/FriendList/FriendListPopUp(Mobile)-new.prefab` | Yes | No | 528 → 528 | 173 → 173 | 0 | 0 | 0 | 0 | 0 → 0 |  |
| `Assets/Scenes/Mobile/LeaderBoard/LeaderBoard-Mobile.prefab` | No | Yes | 520 → 513 | 245 → 245 | 0 | 0 | 0 | 70 | 0 → 0 | RuleD skipped (nested inside another prefab) |
| `Assets/Prefabs/Modals/LazyTabs/Library/LibraryTab_Base.prefab` | No | Yes | 511 → 511 | 144 → 144 | 0 | 0 | 0 | 0 | 0 → 0 | RuleD skipped (nested inside another prefab) |
| `Assets/Prefabs/MarketPlaceV2/Button-Exchange.prefab` | No | Yes | 496 → 496 | 9 → 9 | 0 | 0 | 0 | 0 | 2 → 2 | skipped-save (2 pre-existing missing script(s)) |
| `Assets/Prefabs/Modals/Quest/QuestRewardCheckPoint.prefab` | No | Yes | 490 → 490 | 7 → 7 | 0 | 0 | 0 | 0 | 0 → 0 | RuleD skipped (nested inside another prefab) |
| `Assets/Prefabs/Modals/BaseBuildingSystem/WarfareBarrack/WarfareBarracksModal.prefab` | No | No | 464 → 464 | 172 → 172 | 0 | 0 | 0 | 0 | 7 → 7 | skipped-save (7 pre-existing missing script(s)) |
| `Assets/Prefabs/Modals/BattlePassMobile.prefab` | Yes | No | 462 → 454 | 250 → 250 | 0 | 0 | 0 | 53 | 0 → 0 |  |
| `Assets/Prefabs/Modals/GeneralLeaderboardModal.prefab` | No | No | 421 → 421 | 282 → 282 | 0 | 0 | 0 | 0 | 1 → 1 | skipped-save (1 pre-existing missing script(s)) |
| `Assets/Prefabs/Modals/WaveDefenseModal-Mobile.prefab` | No | No | 398 → 398 | 196 → 196 | 0 | 0 | 0 | 0 | 0 → 0 |  |
| `Assets/Prefabs/Profile/Mobile/ProfileModal-Mobile.prefab` | No | Yes | 392 → 392 | 148 → 148 | 0 | 0 | 0 | 0 | 0 → 0 | RuleD skipped (nested inside another prefab) |
| `Assets/Prefabs/TowerMode/Frame Popup - TowerMode.prefab` | Yes | No | 383 → 383 | 133 → 133 | 0 | 0 | 0 | 0 | 0 → 0 |  |
| `Assets/Prefabs/Modals/Rougelike/Roguelike Version 23/Frame Popup - Roguelike.prefab` | Yes | No | 382 → 382 | 190 → 190 | 0 | 0 | 0 | 0 | 0 → 0 |  |
| `Assets/Prefabs/Modals/BaseBuildingSystem/ObtainableItemPopup.prefab` | No | Yes | 346 → 336 | 160 → 160 | 0 | 0 | 0 | 73 | 0 → 0 | RuleD skipped (nested inside another prefab) |
| `Assets/Prefabs/Modals/Rougelike/Mobile_RoguelikeBattleModal.prefab` | No | No | 341 → 341 | 80 → 80 | 0 | 0 | 0 | 0 | 0 → 0 |  |
| `Assets/Prefabs/Modals/Frame Popup - Library.prefab` | No | No | 338 → 338 | 118 → 118 | 0 | 0 | 0 | 0 | 0 → 0 |  |
| `Assets/NewLibrary/Frame Popup - Library2.prefab` | Yes | No | 332 → 121 | 104 → 31 | 1 | 0 | 0 | 0 | 0 → 0 |  |
| `Assets/Prefabs/Modals/BattlePass.prefab` | No | No | 325 → 325 | 126 → 126 | 0 | 0 | 0 | 0 | 1 → 1 | skipped-save (1 pre-existing missing script(s)) |
| `Assets/Prefabs/Modals/Mobile_WaveDefenseLeaderboardModal.prefab` | No | Yes | 316 → 316 | 170 → 170 | 0 | 0 | 0 | 0 | 1 → 1 | skipped-save (1 pre-existing missing script(s)) |
| `Assets/Prefabs/Modals/FriendList/FriendListPopUp(Mobile) - Block -Report.prefab` | No | No | 310 → 310 | 108 → 108 | 0 | 0 | 0 | 0 | 0 → 0 |  |
| `Assets/Prefabs/Modals/Quest/QuestModal(M2).prefab` | Yes | No | 309 → 309 | 395 → 395 | 0 | 0 | 0 | 0 | 0 → 0 |  |
| `Assets/Prefabs/Modals/Setting/AccountSettingsModal(Mobile).prefab` | No | No | 288 → 288 | 94 → 94 | 0 | 0 | 0 | 0 | 0 → 0 |  |
| `Assets/Prefabs/Modals/FriendList/FriendListPopUp(Mobile).prefab` | No | No | 285 → 285 | 101 → 101 | 0 | 0 | 0 | 0 | 0 → 0 |  |
| `Assets/Prefabs/TowerMode/TowerModeModal-Mobile.prefab` | No | No | 281 → 281 | 128 → 128 | 0 | 0 | 0 | 0 | 0 → 0 |  |
| `Assets/Prefabs/Modals/Setting/Modal GeneralSetting (new UI).prefab` | Yes | No | 274 → 274 | 85 → 85 | 0 | 0 | 0 | 0 | 0 → 0 |  |
| `Assets/Prefabs/Modals/BaseBuildingSystem/BuildingReview/BuildingReviewModal.prefab` | No | No | 272 → 267 | 114 → 114 | 0 | 0 | 0 | 42 | 0 → 0 |  |
| `Assets/Prefabs/Modals/Rougelike/Mobile_RoguelikeShopModal.prefab` | No | No | 265 → 265 | 136 → 136 | 0 | 0 | 0 | 0 | 0 → 0 |  |
| `Assets/Prefabs/Modals/FriendList/Controller_Friend_Chat.prefab` | No | No | 255 → 255 | 90 → 90 | 0 | 0 | 0 | 0 | 0 → 0 |  |
| `Assets/Prefabs/Modals/BaseBuildingSystem/RefinedWorkshop/RefinedWorkshopModal.prefab` | No | No | 254 → 249 | 105 → 105 | 0 | 0 | 0 | 25 | 0 → 0 |  |
| `Assets/Prefabs/Modals/Rougelike/Roguelike Version 23/RoguelikeInitModal-Mobile.prefab` | No | Yes | 252 → 252 | 183 → 183 | 0 | 0 | 0 | 0 | 0 → 0 | RuleD skipped (nested inside another prefab) |
| `Assets/Prefabs/Modals/BaseBuildingSystem/CivicCentre/CivicCentreModal(Mobile).prefab` | No | Yes | 250 → 250 | 93 → 93 | 0 | 0 | 0 | 0 | 0 → 0 | RuleD skipped (nested inside another prefab) |
| `Assets/Prefabs/Modals/WaveDefendInitModal.prefab` | No | No | 250 → 250 | 118 → 118 | 0 | 0 | 0 | 0 | 0 → 0 |  |
| `Assets/Prefabs/Modals/MarketplaceModal.prefab` | No | No | 248 → 248 | 91 → 91 | 0 | 0 | 0 | 0 | 0 → 0 |  |
| `Assets/Prefabs/Modals/RougelikeInitModal.prefab` | No | No | 238 → 238 | 118 → 118 | 0 | 0 | 0 | 0 | 0 → 0 |  |
| `Assets/Prefabs/Modals/LazyTabs/Library/LibraryTab_Hero.prefab` | No | Yes | 237 → 237 | 83 → 83 | 0 | 0 | 0 | 17 | 0 → 0 | RuleD skipped (nested inside another prefab) |
| `Assets/Prefabs/Modals/FriendList/FriendListPopup.prefab` | No | No | 236 → 236 | 83 → 83 | 0 | 0 | 0 | 0 | 0 → 0 |  |
| `Assets/Prefabs/Modals/Setting/AccountSettingsModal.prefab` | No | No | 235 → 235 | 76 → 76 | 0 | 0 | 0 | 0 | 0 → 0 |  |
| `Assets/Prefabs/Modals/Rougelike/RougelikeBattleInitModal.prefab` | No | Yes | 231 → 231 | 84 → 84 | 0 | 0 | 0 | 0 | 0 → 0 | RuleD skipped (nested inside another prefab) |
| `Assets/Prefabs/BettingHouse/BettingHouseModal-Mobile.prefab` | No | Yes | 229 → 229 | 79 → 79 | 0 | 0 | 0 | 0 | 0 → 0 | RuleD skipped (nested inside another prefab) |
| `Assets/Prefabs/Modals/Quest/Daily.prefab` | No | No | 219 → 219 | 90 → 90 | 0 | 0 | 0 | 0 | 0 → 0 |  |
| `Assets/Prefabs/Modals/LazyTabs/Library/LibraryTab_Runes.prefab` | No | No | 211 → 211 | 73 → 73 | 0 | 0 | 0 | 0 | 0 → 0 |  |
| `Assets/Prefabs/Modals/BaseBuildingSystem/IronManufacturer/IronManufactureModal(Mobile).prefab` | No | No | 210 → 210 | 143 → 143 | 0 | 0 | 0 | 0 | 1 → 1 | skipped-save (1 pre-existing missing script(s)) |
| `Assets/Prefabs/Modals/Tablet_CampaignStageModal.prefab` | No | No | 205 → 205 | 134 → 134 | 0 | 0 | 0 | 0 | 0 → 0 |  |
| `Assets/Prefabs/Profile/Mobile/Frame Popup - Profile.prefab` | Yes | Yes | 204 → 204 | 158 → 158 | 0 | 0 | 0 | 0 | 0 → 0 | RuleD skipped (nested inside another prefab) |
| `Assets/Prefabs/Modals/Rougelike/RougelikeStatViewer.prefab` | No | No | 204 → 204 | 74 → 74 | 0 | 0 | 0 | 0 | 1 → 1 | skipped-save (1 pre-existing missing script(s)) |
| `Assets/Prefabs/MarketPlaceV2/ModalMarketPlace-Demo.prefab` | No | No | 195 → 195 | 52 → 52 | 0 | 0 | 0 | 0 | 3 → 3 | skipped-save (3 pre-existing missing script(s)) |
| `Assets/Prefabs/Modals/BaseBuildingSystem/OvergeardBlackSmith/OvergearedBlacksmithModal(Mobile).prefab` | No | No | 189 → 189 | 146 → 146 | 0 | 0 | 0 | 0 | 1 → 1 | skipped-save (1 pre-existing missing script(s)) |
| `Assets/Prefabs/Modals/SkipProgress/SkipProductionProgressModal.prefab` | Yes | Yes | 181 → 181 | 50 → 50 | 0 | 0 | 0 | 0 | 0 → 0 | RuleD skipped (nested inside another prefab) |
| `Assets/Prefabs/Modals/BaseBuildingSystem/FallenSacramento/FallenSacramento(Mobile).prefab` | No | No | 180 → 180 | 127 → 127 | 0 | 0 | 0 | 0 | 1 → 1 | skipped-save (1 pre-existing missing script(s)) |
| `Assets/Prefabs/Modals/ArenaLeaderboardModal.prefab` | No | No | 178 → 178 | 106 → 106 | 0 | 0 | 0 | 0 | 1 → 1 | skipped-save (1 pre-existing missing script(s)) |
| `Assets/Prefabs/Modals/Tablet_RoguelikeBattleInitModal.prefab` | No | Yes | 172 → 172 | 61 → 61 | 0 | 0 | 0 | 0 | 0 → 0 | RuleD skipped (nested inside another prefab) |
| `Assets/Prefabs/Modals/inviteOpponentModal.prefab` | No | No | 170 → 170 | 58 → 58 | 0 | 0 | 0 | 0 | 0 → 0 |  |
| `Assets/Prefabs/Modals/Quest/QuestPopup.prefab` | No | No | 168 → 168 | 60 → 60 | 0 | 0 | 0 | 0 | 0 → 0 |  |
| `Assets/Prefabs/GameModeModal.prefab` | Yes | No | 167 → 167 | 48 → 48 | 0 | 0 | 0 | 0 | 0 → 0 |  |
| `Assets/Scenes/Mobile/LeaderBoard/Frame Popup-LeaderBoard.prefab` | Yes | No | 166 → 166 | 267 → 267 | 0 | 0 | 0 | 0 | 0 → 0 |  |
| `Assets/Prefabs/Modals/BaseBuildingSystem/Inventory/InventoryModal(Mobile).prefab` | No | Yes | 165 → 162 | 71 → 71 | 0 | 0 | 0 | 32 | 0 → 0 | RuleD skipped (nested inside another prefab) |
| `Assets/Prefabs/Modals/AddFriendModal.prefab` | No | Yes | 165 → 165 | 56 → 56 | 0 | 0 | 0 | 0 | 0 → 0 | RuleD skipped (nested inside another prefab) |
| `Assets/Prefabs/Modals/ModalTowerRewards.prefab` | Yes | Yes | 164 → 164 | 66 → 66 | 0 | 0 | 0 | 0 | 0 → 0 | RuleD skipped (nested inside another prefab) |
| `Assets/Prefabs/Modals/GearUpgradeModal.prefab` | No | Yes | 160 → 160 | 68 → 68 | 0 | 0 | 0 | 0 | 0 → 0 | RuleD skipped (nested inside another prefab) |
| `Assets/Prefabs/Modals/Setting/GeneralSettingsModal.prefab` | No | No | 152 → 152 | 61 → 61 | 0 | 0 | 0 | 0 | 0 → 0 |  |
| `Assets/Prefabs/Modals/Setting/GeneralSettingsModal(Mobile).prefab` | No | No | 150 → 150 | 60 → 60 | 0 | 0 | 0 | 0 | 0 → 0 |  |
| `Assets/Prefabs/MarketPlaceV2/Frame Popup MarketPlace.prefab` | Yes | No | 148 → 148 | 44 → 44 | 0 | 0 | 0 | 0 | 5 → 5 | skipped-save (5 pre-existing missing script(s)) |
| `Assets/Prefabs/Modals/FindChallengersModal.prefab` | No | No | 140 → 140 | 59 → 59 | 0 | 0 | 0 | 0 | 0 → 0 |  |
| `Assets/Prefabs/Modals/Rougelike/Mobile_RoguelikeShopRemoveRunesModal.prefab` | No | Yes | 137 → 137 | 83 → 83 | 0 | 0 | 0 | 0 | 0 → 0 | RuleD skipped (nested inside another prefab) |
| `Assets/Prefabs/Modals/Rougelike/Mobile_RoguelikePrioritizeRunesModal.prefab` | No | No | 137 → 137 | 82 → 82 | 0 | 0 | 0 | 0 | 0 → 0 |  |
| `Assets/Prefabs/Modals/Rougelike/Mobile_RoguelikeDuplicateRunesModal.prefab` | No | No | 136 → 136 | 82 → 82 | 0 | 0 | 0 | 0 | 0 → 0 |  |
| `Assets/Prefabs/Modals/Mobile_CampaignStageModal.prefab` | No | No | 134 → 134 | 136 → 136 | 0 | 0 | 0 | 0 | 0 → 0 |  |
| `Assets/Prefabs/Modals/BettingHouseViewDetail.prefab` | No | No | 134 → 134 | 66 → 66 | 0 | 0 | 0 | 0 | 0 → 0 |  |
| `Assets/Prefabs/Modals/Rougelike/Mobile_RoguelikeBonfireRemoveRunesModal.prefab` | No | Yes | 133 → 133 | 82 → 82 | 0 | 0 | 0 | 0 | 0 → 0 | RuleD skipped (nested inside another prefab) |
| `Assets/Prefabs/Modals/Rougelike/Mobile_RoguelikeRunesModal.prefab` | No | No | 122 → 122 | 76 → 76 | 0 | 0 | 0 | 0 | 0 → 0 |  |
| `Assets/Prefabs/Modals/ModalArenaRewardInformation.prefab` | No | Yes | 116 → 116 | 42 → 42 | 0 | 0 | 0 | 0 | 0 → 0 | RuleD skipped (nested inside another prefab) |
| `Assets/Prefabs/Modals/BaseBuildingSystem/FallenSacramento/FallenSacramentoMobile(M2).prefab` | No | Yes | 114 → 117 | 112 → 112 | 0 | 0 | 0 | 27 | 0 → 0 | RuleD skipped (nested inside another prefab) |
| `Assets/Prefabs/Modals/BaseBuildingSystem/BuildingActionPopup.prefab` | No | No | 111 → 111 | 39 → 39 | 0 | 0 | 0 | 0 | 0 → 0 |  |
| `Assets/Prefabs/Modals/Rougelike/RougelikeShopRuneRemovalModal.prefab` | No | Yes | 109 → 109 | 68 → 68 | 0 | 0 | 0 | 0 | 0 → 0 | RuleD skipped (nested inside another prefab) |
| `Assets/Prefabs/Modals/Rougelike/Mobile_RoguelikeRelicsModal.prefab` | No | No | 108 → 108 | 37 → 37 | 0 | 0 | 0 | 0 | 0 → 0 |  |
| `Assets/Prefabs/Modals/BaseBuildingSystem/OvergeardBlackSmith/OvergearedBlacksmithModalMobile(M2).prefab` | No | Yes | 104 → 109 | 98 → 98 | 0 | 0 | 0 | 34 | 0 → 0 | RuleD skipped (nested inside another prefab) |
| `Assets/Prefabs/Modals/Rougelike/RougelikeRuneDuplicationModal.prefab` | No | No | 104 → 104 | 68 → 68 | 0 | 0 | 0 | 0 | 0 → 0 |  |
| `Assets/Prefabs/Modals/Rougelike/RougelikeRunePrioritizeModal.prefab` | No | No | 104 → 104 | 68 → 68 | 0 | 0 | 0 | 0 | 0 → 0 |  |
| `Assets/Prefabs/Modals/Rougelike/RougelikeBonfireRuneRemovalModal.prefab` | No | Yes | 104 → 104 | 68 → 68 | 0 | 0 | 0 | 0 | 0 → 0 | RuleD skipped (nested inside another prefab) |
| `Assets/Prefabs/Modals/ChallengeInvitationModal.prefab` | No | No | 97 → 97 | 42 → 42 | 0 | 0 | 0 | 0 | 0 → 0 |  |
| `Assets/Prefabs/Modals/LazyTabs/ArtworkConstructionMobile/Tab_2_Merge.prefab` | No | No | 97 → 97 | 36 → 36 | 0 | 0 | 0 | 3 | 0 → 0 |  |
| `Assets/Prefabs/Profile/Profile/MatchView.prefab` | No | Yes | 96 → 96 | 44 → 44 | 0 | 0 | 0 | 0 | 0 → 0 | RuleD skipped (nested inside another prefab) |
| `Assets/Prefabs/Modals/Mobile_ChallengeInvitationModal.prefab` | No | Yes | 96 → 96 | 40 → 40 | 0 | 0 | 0 | 0 | 0 → 0 | RuleD skipped (nested inside another prefab) |
| `Assets/Prefabs/Modals/BaseBuildingSystem/Inventory/InventoryModal.prefab` | No | No | 95 → 95 | 41 → 41 | 0 | 0 | 0 | 0 | 0 → 0 |  |
| `Assets/Prefabs/Modals/ArenaMode/Mobile_ArenaInvitePlayerModal.prefab` | No | Yes | 94 → 94 | 30 → 30 | 0 | 0 | 0 | 0 | 0 → 0 | RuleD skipped (nested inside another prefab) |
| `Assets/Prefabs/Modals/Rougelike/Mobile_RoguelikeBonfireModal.prefab` | No | No | 92 → 92 | 42 → 42 | 0 | 0 | 0 | 0 | 0 → 0 |  |
| `Assets/Prefabs/Modals/LazyTabs/Library/LibraryTab_Elements.prefab` | No | Yes | 91 → 91 | 29 → 29 | 0 | 0 | 0 | 1 | 0 → 0 | RuleD skipped (nested inside another prefab) |
| `Assets/Prefabs/Modals/DailyRewardModal.prefab` | No | No | 88 → 88 | 34 → 34 | 0 | 0 | 0 | 0 | 0 → 0 |  |
| `Assets/Prefabs/BettingHouse/Frame Popup - BettingHouse.prefab` | Yes | Yes | 87 → 87 | 91 → 91 | 0 | 0 | 0 | 0 | 0 → 0 | RuleD skipped (nested inside another prefab) |
| `Assets/Prefabs/Modals/Modal ChangePassword.prefab` | No | Yes | 85 → 85 | 24 → 24 | 0 | 0 | 0 | 0 | 0 → 0 | RuleD skipped (nested inside another prefab) |
| `Assets/Prefabs/Modals/MysteriousRewardModal.prefab` | Yes | No | 84 → 84 | 28 → 28 | 0 | 0 | 0 | 0 | 0 → 0 |  |
| `Assets/Prefabs/Modals/Rougelike/RougelikeRunesModal.prefab` | No | No | 84 → 84 | 63 → 63 | 0 | 0 | 0 | 0 | 0 → 0 |  |
| `Assets/Prefabs/Modals/ModalCurrentMissonTutorial.prefab` | No | No | 83 → 83 | 30 → 30 | 0 | 0 | 0 | 0 | 0 → 0 |  |
| `Assets/Prefabs/Modals/Rougelike/Mobile_RoguelikeTreasureModal.prefab` | No | Yes | 82 → 82 | 26 → 26 | 0 | 0 | 0 | 0 | 0 → 0 | RuleD skipped (nested inside another prefab) |
| `Assets/Prefabs/Modals/Rougelike/RougelikeRelicsModal.prefab` | No | No | 79 → 79 | 33 → 33 | 0 | 0 | 0 | 0 | 0 → 0 |  |
| `Assets/Prefabs/Modals/Rougelike/RougelikeTreasureModal.prefab` | No | No | 78 → 78 | 25 → 25 | 0 | 0 | 0 | 0 | 0 → 0 |  |
| `Assets/Prefabs/Modals/BaseBuildingSystem/Inventory/Prefab Modal Flexible Tablet/Frame Popup-Inventory.prefab` | Yes | No | 77 → 77 | 60 → 60 | 0 | 0 | 0 | 0 | 0 → 0 |  |
| `Assets/Prefabs/Modals/Gear Info Popup.prefab` | No | Yes | 71 → 71 | 23 → 23 | 0 | 0 | 0 | 0 | 0 → 0 | RuleD skipped (nested inside another prefab) |
| `Assets/Prefabs/Modals/ModalOpenBetaPhase2.prefab` | No | Yes | 70 → 70 | 22 → 22 | 0 | 0 | 0 | 0 | 0 → 0 | RuleD skipped (nested inside another prefab) |
| `Assets/Prefabs/Modals/Rougelike/RougelikeBonfireModal.prefab` | No | No | 68 → 68 | 25 → 25 | 0 | 0 | 0 | 0 | 0 → 0 |  |
| `Assets/Prefabs/Modals/GameSettingsModal.prefab` | No | Yes | 67 → 67 | 29 → 29 | 0 | 0 | 0 | 0 | 0 → 0 | RuleD skipped (nested inside another prefab) |
| `Assets/Prefabs/Modals/Rougelike/Mobile_RoguelikeLootModal.prefab` | No | No | 65 → 65 | 27 → 27 | 0 | 0 | 0 | 0 | 0 → 0 |  |
| `Assets/Prefabs/Modals/Rougelike/Mobile_RoguelikeGateModal.prefab` | No | No | 65 → 65 | 32 → 32 | 0 | 0 | 0 | 0 | 0 → 0 |  |
| `Assets/Prefabs/Modals/LazyTabs/Library/LibraryTab_StatusFx.prefab` | No | Yes | 62 → 62 | 23 → 23 | 0 | 0 | 0 | 0 | 0 → 0 | RuleD skipped (nested inside another prefab) |
| `Assets/Prefabs/Modals/Rougelike/RougelikePotionRewardModal.prefab` | No | No | 60 → 60 | 20 → 20 | 0 | 0 | 0 | 0 | 0 → 0 |  |
| `Assets/Prefabs/Modals/ArenaMode/Mobile_ArenaEnterPasswordModal.prefab` | No | Yes | 60 → 60 | 14 → 14 | 0 | 0 | 0 | 0 | 0 → 0 | RuleD skipped (nested inside another prefab) |
| `Assets/Prefabs/Modals/Rougelike/RougelikeGateModal.prefab` | No | No | 59 → 59 | 22 → 22 | 0 | 0 | 0 | 0 | 0 → 0 |  |
| `Assets/Prefabs/Modals/JoinCustomMatchPasswordModal.prefab` | No | No | 59 → 59 | 20 → 20 | 0 | 0 | 0 | 0 | 0 → 0 |  |
| `Assets/Prefabs/Modals/Rougelike/Mobile_RoguelikeShopRuneDetailModal.prefab` | No | Yes | 59 → 59 | 24 → 24 | 0 | 0 | 0 | 0 | 0 → 0 | RuleD skipped (nested inside another prefab) |
| `Assets/Prefabs/Modals/Rougelike/RougelikeLootModal.prefab` | No | No | 59 → 59 | 20 → 20 | 0 | 0 | 0 | 0 | 0 → 0 |  |
| `Assets/Prefabs/Modals/ModalNotiSuccessTutorial.prefab` | No | Yes | 58 → 58 | 23 → 23 | 0 | 0 | 0 | 0 | 0 → 0 | RuleD skipped (nested inside another prefab) |
| `Assets/Prefabs/Modals/Rougelike/Mobile_RoguelikeStoryModal.prefab` | No | No | 58 → 58 | 32 → 32 | 0 | 0 | 0 | 0 | 0 → 0 |  |
| `Assets/Prefabs/Modals/BaseBuildingSystem/Notification/ObtainNewModal.prefab` | No | Yes | 58 → 58 | 22 → 22 | 0 | 0 | 0 | 0 | 0 → 0 | RuleD skipped (nested inside another prefab) |
| `Assets/Prefabs/Modals/Rougelike/Tablet_RoguelikeStoryModal.prefab` | No | No | 58 → 58 | 32 → 32 | 0 | 0 | 0 | 0 | 0 → 0 |  |
| `Assets/Prefabs/Modals/ChallengeInvitationPopup.prefab` | No | Yes | 56 → 56 | 32 → 32 | 0 | 0 | 0 | 0 | 0 → 0 | RuleD skipped (nested inside another prefab) |
| `Assets/Prefabs/Modals/Modal ChangeName.prefab` | No | Yes | 56 → 56 | 17 → 17 | 0 | 0 | 0 | 0 | 0 → 0 | RuleD skipped (nested inside another prefab) |
| `Assets/Prefabs/GameTutorial/PopUpLevelUp(Mobile).prefab` | Yes | Yes | 55 → 55 | 19 → 19 | 0 | 0 | 0 | 0 | 0 → 0 | RuleD skipped (nested inside another prefab) |
| `Assets/Prefabs/Modals/ModalRewardArena.prefab` | Yes | Yes | 42 → 42 | 16 → 16 | 0 | 0 | 0 | 0 | 0 → 0 | RuleD skipped (nested inside another prefab) |
| `Assets/Prefabs/Modals/ModalTowerRankingReward.prefab` | Yes | Yes | 41 → 41 | 14 → 14 | 0 | 0 | 0 | 0 | 0 → 0 | RuleD skipped (nested inside another prefab) |
| `Assets/Prefabs/Modals/ModalReward.prefab` | Yes | Yes | 30 → 30 | 10 → 10 | 0 | 0 | 0 | 0 | 0 → 0 | RuleD skipped (nested inside another prefab) |

## Extracted Sub-Prefabs

| Rule | Source Modal | Extracted Prefab | GOs | Size KB | GUID | Outbound Refs |
| --- | --- | --- | ---: | ---: | --- | --- |
| RuleA (Library2) | `Assets/NewLibrary/Frame Popup - Library2.prefab` | `Assets/Prefabs/Modals/LazyTabs/Library/LibraryTab_Runes.prefab` | 73 | 211.0 | `73033712bd2660843be70d0926700aa4` | none |
| RuleC (HeaderController) | `Assets/Prefabs/Modals/BaseBuildingSystem/ArtworkConstruction/ArtworkConstructionMobile.prefab` | `Assets/Prefabs/Modals/LazyTabs/ArtworkConstructionMobile/Tab_2_Merge.prefab` | 36 | 97.0 | `ec8e5d7239cdb4e49af282bb658104ae` | none |

## Dead Inactive Subtrees Removed (Rule D)

| Prefab | Subtree Path | GOs Removed |
| --- | --- | ---: |
| `Assets/Prefabs/Modals/LazyTabs/CivicCentreModal_Mobile/Tab_0_CivicCentreLevel.prefab` | `Scroll View` | 73 |

## Skipped Extraction Candidates (with Reason)

| Rule | Prefab | Target | GOs | Reason |
| --- | --- | --- | ---: | --- |
| RuleC | `Assets/Prefabs/Modals/ArenaMode/Frame Popup - ArenaMode 1.prefab` | `tabs[1]:(ALWAYS OFF BY DEFAULT) Section (CreateCustomMatch)` | 175 | inbound external ref: Mobile_ArenaModeScene on 'LowScale/ChildTab Need Show/ArenaModal-Mobile' (._customMatchSectionController) -> 'LowScale/ChildTab Need Show/ArenaModal-Mobile/Sections/Container/(ALWAYS OFF BY DEFAULT) Section (CreateCustomMatch)' |
| RuleC | `Assets/Prefabs/Modals/ArenaMode/Frame Popup - ArenaMode.prefab` | `tabs[1]:(ALWAYS OFF BY DEFAULT) Section (CreateCustomMatch)` | 161 | inbound external ref: Mobile_ArenaModeScene on 'ChildTab Need Show/ArenaModal-Mobile' (._customMatchSectionController) -> 'ChildTab Need Show/ArenaModal-Mobile/Sections/Container/(ALWAYS OFF BY DEFAULT) Section (CreateCustomMatch)' |
| RuleC | `Assets/Prefabs/Modals/Quest/QuestModal(M2).prefab` | `tabs[0]:Daily` | 110 | part of nested prefab instance |
| RuleC | `Assets/Prefabs/Modals/Quest/QuestModal(M2).prefab` | `tabs[1]:Weekly` | 110 | part of nested prefab instance |
| RuleC | `Assets/Prefabs/Modals/Quest/QuestModal(M2).prefab` | `tabs[3]:Achievements` | 109 | part of nested prefab instance |
| RuleC | `Assets/Prefabs/Modals/ArenaMode/Frame Popup - ArenaMode.prefab` | `tabs[2]:(ALWAYS OFF BY DEFAULT) Section (JoinRandomMatch)` | 106 | inbound external ref: Mobile_ArenaModeScene on 'ChildTab Need Show/ArenaModal-Mobile' (._randomMatchSectionController) -> 'ChildTab Need Show/ArenaModal-Mobile/Sections/Container/(ALWAYS OFF BY DEFAULT) Section (JoinRandomMatch)' |
| RuleC | `Assets/Prefabs/Modals/BaseBuildingSystem/HatchingEgg/HatchingEggModalMobile(M2).prefab` | `tabs[0]:Hatching` | 106 | inbound external ref: HachingEggController on 'HatchingEggModalMobile(M2)' (.hatchingSection) -> 'Frame Popup/ChildTab Need Show/Body/Hatching' |
| RuleC | `Assets/Prefabs/Modals/BaseBuildingSystem/HatchingEgg/HatchingEggModalMobile(M2).prefab` | `tabs[1]:Production` | 105 | inbound external ref: HachingEggController on 'HatchingEggModalMobile(M2)' (.producingSection) -> 'Frame Popup/ChildTab Need Show/Body/Production' |
| RuleC | `Assets/Prefabs/WaveDefense/Frame Popup - WaveDefense.prefab` | `tabs[0]:LOBBY` | 101 | inbound external ref: Button on 'Header-Flexible/GoBack-Button' (.m_OnClick.m_PersistentCalls.m_Calls.Array.data[0].m_Target) -> 'ChildTab Need Show/WaveDefenseModal-Mobile/LOBBY' |
| RuleC | `Assets/Prefabs/Modals/ArenaMode/Frame Popup - ArenaMode 1.prefab` | `tabs[2]:(ALWAYS OFF BY DEFAULT) Section (JoinRandomMatch)` | 94 | inbound external ref: Mobile_ArenaModeScene on 'LowScale/ChildTab Need Show/ArenaModal-Mobile' (._randomMatchSectionController) -> 'LowScale/ChildTab Need Show/ArenaModal-Mobile/Sections/Container/(ALWAYS OFF BY DEFAULT) Section (JoinRandomMatch)' |
| RuleC | `Assets/Prefabs/Modals/ArenaMode/Frame Popup - ArenaMode 1.prefab` | `tabs[0]:(ALWAYS OFF BY DEFAULT)Section (Matches)` | 90 | inbound external ref: Mobile_ArenaModeScene on 'LowScale/ChildTab Need Show/ArenaModal-Mobile' (._joinMatchSectionController) -> 'LowScale/ChildTab Need Show/ArenaModal-Mobile/Sections/Container/(ALWAYS OFF BY DEFAULT)Section (Matches)' |
| RuleC | `Assets/Prefabs/Modals/BaseBuildingSystem/ArtworkConstruction/ArtworkConstructionMobile.prefab` | `tabs[1]:Production` | 90 | inbound external ref: ArtworkConstructionController on 'ArtworkConstructionMobile' (.productionSection) -> 'Frame Popup/ChildTab Need Show/BODY/Production' |
| RuleC | `Assets/Prefabs/Modals/BaseBuildingSystem/ArtworkConstruction/ArtworkConstructionMobile(M2)).prefab` | `tabs[1]:Production` | 87 | inbound external ref: ArtworkConstructionController on 'ArtworkConstructionMobile(M2))' (.productionSection) -> 'Frame Popup/ChildTab Need Show/BODY/Production' |
| RuleC | `Assets/Scenes/Mobile/LeaderBoard/Frame Popup-LeaderBoard.prefab` | `tabs[0]:Arena` | 87 | part of nested prefab instance |
| RuleC | `Assets/Scenes/Mobile/LeaderBoard/Frame Popup-LeaderBoard.prefab` | `tabs[2]:Campaign` | 87 | part of nested prefab instance |
| RuleC | `Assets/Prefabs/Modals/Frame Popup - Library.prefab` | `tabs[0]:Tab-RuneList` | 85 | inbound external ref: Button on 'Header-Flexible/GoBack-Button' (.m_OnClick.m_PersistentCalls.m_Calls.Array.data[0].m_Target) -> 'ChildTab Need Show/Tab-RuneList' |
| RuleC | `Assets/Prefabs/Profile/Mobile/Frame Popup - Profile.prefab` | `tabs[0]:Summary` | 83 | part of nested prefab instance |
| RuleC | `Assets/Prefabs/Modals/BattlePassMobile.prefab` | `tabs[0]:BattlePass` | 79 | inbound external ref: BattlePassController on 'BattlePassMobile' (.battlePassLevelListController) -> 'Frame Popup/ChildTab Need Show/BattlePass/Body/section(bottom)/Scroll View/Viewport/Content/BattlePassTierList' |
| RuleC | `Assets/Prefabs/Modals/BaseBuildingSystem/ArtworkConstruction/ArtworkConstructionMobile(M2)).prefab` | `tabs[0]:Construction` | 77 | inbound external ref: ArtworkConstructionController on 'ArtworkConstructionMobile(M2))' (.constructionSection) -> 'Frame Popup/ChildTab Need Show/BODY/Construction' |
| RuleC | `Assets/Prefabs/Modals/BaseBuildingSystem/ArtworkConstruction/ArtworkConstructionMobile.prefab` | `tabs[0]:Construction` | 77 | inbound external ref: ArtworkConstructionController on 'ArtworkConstructionMobile' (.constructionSection) -> 'Frame Popup/ChildTab Need Show/BODY/Construction' |
| RuleC | `Assets/Prefabs/Modals/BaseBuildingSystem/CivicCentre/CivicCentreModal(Mobile).prefab` | `tabs[1]:AssignUnit` | 74 | inbound external ref: CivicCentreController on 'CivicCentreModal(Mobile)' (.assignUnitToBuildingController) -> 'Frame Popup/ChildTab Need Show/AssignUnit' |
| RuleC | `Assets/Scenes/Mobile/LeaderBoard/Frame Popup-LeaderBoard.prefab` | `tabs[1]:Tower` | 69 | part of nested prefab instance |
| RuleC | `Assets/Prefabs/WaveDefense/Frame Popup - WaveDefense.prefab` | `tabs[1]:REWARD` | 63 | inbound external ref: Mobile_WaveDefenseInitScene on 'ChildTab Need Show/WaveDefenseModal-Mobile/LOBBY' (.waveDefenseReward) -> 'ChildTab Need Show/WaveDefenseModal-Mobile/REWARD' |
| RuleC | `Assets/Prefabs/Modals/BaseBuildingSystem/FallenSacramento/FallenSacramentoMobile(M2).prefab` | `tabs[1]:ResourceProduction` | 60 | part of nested prefab instance |
| RuleC | `Assets/Prefabs/Modals/BaseBuildingSystem/OvergeardBlackSmith/OvergearedBlacksmithModalMobile(M2).prefab` | `tabs[1]:ResourceProduction` | 60 | part of nested prefab instance |
| RuleC | `Assets/Prefabs/Modals/ArenaMode/Frame Popup - ArenaMode.prefab` | `tabs[0]:(ALWAYS OFF BY DEFAULT)Section (Matches)` | 57 | inbound external ref: Mobile_ArenaModeScene on 'ChildTab Need Show/ArenaModal-Mobile' (._joinMatchSectionController) -> 'ChildTab Need Show/ArenaModal-Mobile/Sections/Container/(ALWAYS OFF BY DEFAULT)Section (Matches)' |
| RuleC | `Assets/Prefabs/Modals/Quest/QuestModal(M2).prefab` | `tabs[2]:Challenges` | 53 | 2 outbound external ref(s): QuestChallengeController on 'Frame Popup/ChildTab Need Show/Body/Challenges' (.Loader) -> 'Frame Popup/ChildTab Need Show/Body/SpinnerOverlay' |
| RuleC | `Assets/Prefabs/Modals/BattlePassMobile.prefab` | `tabs[2]:WeeklyTasks` | 45 | 1 outbound external ref(s): BattlePassQuestController on 'Frame Popup/ChildTab Need Show/WeeklyTasks/Weekly' (.BattlePassController) -> 'BattlePassMobile' |
| RuleC | `Assets/Prefabs/Modals/BattlePassMobile.prefab` | `tabs[1]:DailyTasks  ` | 40 | 1 outbound external ref(s): BattlePassQuestController on 'Frame Popup/ChildTab Need Show/DailyTasks  /Daily' (.BattlePassController) -> 'BattlePassMobile' |
| RuleC | `Assets/Prefabs/Profile/Mobile/Frame Popup - Profile.prefab` | `tabs[2]:CustomizeIdentity` | 37 | part of nested prefab instance |
| RuleC | `Assets/Prefabs/Modals/BaseBuildingSystem/ArtworkConstruction/ArtworkConstructionMobile(M2)).prefab` | `tabs[2]:Merge` | 36 | inbound external ref: ArtworkConstructionController on 'ArtworkConstructionMobile(M2))' (.maskTransform) -> 'Frame Popup/ChildTab Need Show/BODY/Merge/Mask' |
| RuleC | `Assets/Prefabs/Modals/BaseBuildingSystem/OvergeardBlackSmith/OvergearedBlacksmithModalMobile(M2).prefab` | `tabs[0]:BlueprintProduction` | 28 | inbound external ref: OvergearedBlacksmithController on 'OvergearedBlacksmithModalMobile(M2)' (.blueprintProduction) -> 'Frame Popup/ChildTab Need Show/BlueprintProduction' |
| RuleC | `Assets/Prefabs/Modals/BaseBuildingSystem/FallenSacramento/FallenSacramentoMobile(M2).prefab` | `tabs[0]:RuneManifestation` | 17 | inbound external ref: FallenSacramentoModal on 'FallenSacramentoMobile(M2)' (.runeManifestation) -> 'Frame Popup/ChildTab Need Show/section(right)/RuneManifestation' |
| RuleC | `Assets/Prefabs/Profile/Mobile/Frame Popup - Profile.prefab` | `tabs[1]:MatchHistory` | 15 | part of nested prefab instance |
| RuleC | `Assets/Prefabs/Modals/Frame Popup - Library.prefab` | `tabs[1]:Tab-Tutorial` | 14 | < 15 GameObjects |
| RuleC | `Assets/Prefabs/Modals/BaseBuildingSystem/CivicCentre/CivicCentreModal(Mobile).prefab` | `tabs[2]:LandInformation (ScrollView)` | 9 | < 15 GameObjects |

## Addressables `ModalLazyTabs` Inventory

| Address | GUID | Exists | Size KB |
| --- | --- | :---: | ---: |
| `Assets/Prefabs/Modals/LazyTabs/ArtworkConstructionMobile/Tab_2_Merge.prefab` | `ec8e5d7239cdb4e49af282bb658104ae` | Yes | 97.0 |
| `Assets/Prefabs/Modals/LazyTabs/CivicCentreModal_Mobile/Tab_0_CivicCentreLevel.prefab` | `d6c02855da894d24684b32a237bb3c5d` | Yes | 1620.0 |
| `Assets/Prefabs/Modals/LazyTabs/Library/LibraryTab_Arena.prefab` | `9e439a701d1143f4ea2bd7971dbbf5be` | Yes | 584.2 |
| `Assets/Prefabs/Modals/LazyTabs/Library/LibraryTab_Base.prefab` | `507e80e8ebb334d489ae99b0bf3b4120` | Yes | 511.5 |
| `Assets/Prefabs/Modals/LazyTabs/Library/LibraryTab_Elements.prefab` | `048640e07dc105f4ca03907b2e532cfc` | Yes | 90.8 |
| `Assets/Prefabs/Modals/LazyTabs/Library/LibraryTab_Hero.prefab` | `ef7880487783cbe4f9abd6cd4c3bc7bf` | Yes | 236.9 |
| `Assets/Prefabs/Modals/LazyTabs/Library/LibraryTab_Runes.prefab` | `73033712bd2660843be70d0926700aa4` | Yes | 211.0 |
| `Assets/Prefabs/Modals/LazyTabs/Library/LibraryTab_Stat.prefab` | `afcd9c2e67e835f419f6247dfdce7e6c` | Yes | 601.7 |
| `Assets/Prefabs/Modals/LazyTabs/Library/LibraryTab_StatusFx.prefab` | `85eddca3b10789848a6bf0a8caf9a6f3` | Yes | 61.6 |
