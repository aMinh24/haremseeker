# 07 — Spine Optimization Audit & Safe Replacement Plan

> **Date:** 2026-12-24 · **Repo:** `D:\RS\HaremSeeker` (Unity `6000.3.22f1`) · **Scope:** All **271** `SkeletonDataAsset` files in `Assets/Spines/` (**+41** outside `Assets/Spines/` = **312** total) + all **46** embedded Spine instances in `Assets/Scenes/BaseScene/BaseScene.unity`.
> **Note on asset count:** The initial estimate cited 207 assets; the full filesystem GUID scan found **271** `SkeletonDataAsset` assets inside `Assets/Spines/` (plus 41 in `Assets/Effect VFX/`, `Assets/Libraries/`, `Assets/Prefabs/Eggs/`, `Assets/Images/Arena/`, `Assets/Animation Spine/`, and `Assets/RuneSeeker/`). Every single one is accounted for below.

---

## 1. Executive Summary & Estimated Savings

| Classification | In `Assets/Spines/` (271) | Linked PNG MB | All `Assets/` (312) | All Linked PNG MB |
|---|---:|---:|---:|---:|
| **(A) Safe to replace** (Sprite + `SimpleSpriteMotion` / ParticleSystem) | **29** | 8.91 MB | **32** | 10.09 MB |
| **(B) Keep as Spine** (Heroes, Enemies, complex rigs, Victory dragons) | **165** | 114.01 MB | **196** | 144.54 MB |
| **(C) Medium risk / Artist sign-off** (Chests, Wheels, Eggs, Terrain, NPCs) | **77** | 52.03 MB | **84** | 89.78 MB |
| **TOTAL** | **271** | **180.44 MB** *(disk: 224.69 MB; `.atlas.txt`-linked sum across rows: 174.95 MB — delta 5.49 MB from stale `.atlas` refs `CrossSword_2.png` 3.17 MB & `NenThuy3x3_2.png` 2.88 MB)* | **312** | **244.41 MB** |

### Key High-Impact Findings

1. **Immediate Zero-Risk Automated Replacements (`SimpleSpineReplacementTool.cs`):**
   - **7 live component replacements** across 1 scene + 4 prefabs using extracted straight-alpha standalone sprites + `SimpleSpriteMotion` (zero C# script breakage, verified by both `git grep` and live `SerializedObject` reference scan):
     - `BaseScene.unity`: **3 × `SkeletonGraphic (NoteQuest)`** (`BattlepassBtn`, `PredictionBtn`, `QuestBtn`).
     - `Assets/Prefabs/BaseBuildingSystem/Notifier.prefab`: **1 × `SkeletonGraphic (NoteQuest)`**.
     - `Assets/Prefabs/BaseBuildingSystem/BuildingTooltip.prefab`: **1 × `SkeletonGraphic (BanhRang)`** (replaced with 2 child spinning gear `Image`s at exact `-90 deg/s` and `+45 deg/s`).
     - `Assets/Prefabs/BattleDesk/HeroDesk.prefab` & `HeroSlotItem.prefab`: **2 × `SkeletonAnimation (Nang cap)`** (replaced with `SpriteRenderer` at exact `PPU=30` + vertical bob).
   - Runtime win: eliminates **3 `SkeletonGraphic` mesh/bone rigs from `BaseScene` HUD** (plus 4 in hot prefabs), saves ~0.5–1.5 MB runtime mesh/skeleton overhead and removes Spine canvas rebuild spikes whenever quest/building tooltips toggle.
2. **Biggest Disk/VRAM Opportunity — 7 Truly Zero-Reference Orphan PNGs = `26.70 MB` on disk:**
   - Full repo GUID scan confirmed **0 references** in `.atlas.txt`, `.mat`, `.asset`, `.prefab`, `.unity`, or `.cs` for these 7 legacy atlas pages:
     - `Burning Striker_2.png` (6.33 MB), `Thunderclap_2.png` (5.75 MB), `Griffin Defender_2.png` (5.04 MB), `Griffin Defender_3.png` (3.07 MB), `Tornado Capturer_2.png` (2.50 MB), `ShopRoguelike_5.png` (2.05 MB), `Winged Outrider_2.png` (1.96 MB).
   - **DO NOT DELETE** the other 8 PNGs not listed in `.atlas.txt` (`Orc Necromancer_{2,3,4}.png` = 7.58 MB are used by `.mat` files; `Lose/BG.png`, `Victory/BG/{BG,fire}.png`, `Game/Defeat - Mobile/BG Defeat.png`, `Game/Victory - Mobile/bgr.png` = 9.96 MB are used by `GameEndScene` prefabs).
3. **Biggest CPU Opportunity in `BaseScene.unity` — 36 Live Villager `SkeletonAnimation` Instances (`DanLang-*`):**
   - Out of 46 embedded Spines in `BaseScene.unity`, **36** are walking villager NPCs (`18-21` bones each, only `0.02 MB` PNG total!). `NPCWalkController.cs` tweens `anim.Skeleton.A` directly, so they cannot be blindly stripped, **but** reducing duplicate villagers from 36 → 10–12 (or baking sprite-sheet flipbooks) removes ~24–26 full Spine bone-update & mesh-rebuild loops every frame.
4. **Biggest Single-Asset Wins Requiring Artist Export / Minor C# Refactor:**
   - `Assets/Spines/Building/XayNha/Light_SkeletonData.asset`: **4.30 MB** (`4012×3512` + `3912×2208`) for 4 bones / 2 slots / 0 mesh construction glow rays → replace with compressed Sprite + ParticleSystem (**~4.1 MB disk / ~60+ MB uncompressed RGBA32 VRAM saved**).
   - `Assets/Spines/Building/CivicCenter/Trees/*`: **1.39 MB** across 4 assets, **43–182 bones & 14–55 meshes each** solely to gently sway trees → static PNG + `SimpleSpriteMotion` sway saves hundreds of bone transforms per CivicCenter render.
   - `Assets/Spines/Terrain/NenPhong3x3` (**558 bones**), `NenPhong` (**304 bones**), `NenThuy` (**240 bones**), `NenThuy3x3` (**201 bones**), `EffectSang3x3` (**110 bones, 62 meshes**): massive skeletal overhead for tile backgrounds & shines.
   - **Duplicate 12.33 MB `Egg_SkeletonData.asset`**: appears identically in `Assets/Spines/Egg/`, `Assets/Libraries/NhanThanh93/Spine Egg/`, and `Assets/Prefabs/Eggs/EggBiAn/` (~24.66 MB duplicate disk footprint!).
5. **Conservative Total Savings Estimate (with `TextureAndSpineOptimizerTool` maxTextureSize caps + Class A replacements + 7 orphan cleanups):**
   - Removing 7 zero-ref orphan PNGs: **~26.7 MB disk** (repository/backup bloat; not loaded at runtime unless pulled by folder).
   - Capping Spine atlases (`2048`/`1024`/`512`) + replacing `Light`, `XayNha`, `Trees`, `EffectSang*`, `NoteQuest`, `BanhRang`, `Nang cap`, `MuiTen`, `EffectChooseHero`, `vien`, `particular`, `Spark`: **~10–14 MB compressed build size** and **~120–220 MB runtime GPU/RAM VRAM** peak reduction (especially eliminating 4K `4012×3512`, `3912×2208`, `3000×3000`, `2800×2800`, and `3384×172` textures).
   - Scene load / CPU time: eliminating 3 `SkeletonGraphic`s + 4 prefab Spines + future `Trees`/`DanLang` reductions cuts `BaseScene` active `SkeletonAnimation`/`SkeletonGraphic` overhead and avoids Unity mesh vertex rebuilds on UI toggles.

---

## 2. Folder Summary (`Assets/Spines/`)

| Folder | SkeletonData Count | PNG Files on Disk | Disk PNG MB | Atlas-Linked PNG MB | Unlinked PNG MB |
|---|---:|---:|---:|---:|---:|
| `CharacterV2` | 57 | 64 | 68.99 | 44.46 | 24.53 |
| `Effect` | 68 | 73 | 36.31 | 25.92 | 10.40 |
| `Roguelike` | 11 | 15 | 25.62 | 23.58 | 2.05 |
| `Enemy` | 60 | 61 | 23.33 | 21.37 | 1.96 |
| `Egg` | 3 | 8 | 20.68 | 20.68 | 0.00 |
| `Building` | 31 | 32 | 20.63 | 20.63 | 0.00 |
| `Game` | 5 | 7 | 13.28 | 7.98 | 5.30 |
| `Terrain` | 12 | 13 | 9.38 | 9.38 | 0.00 |
| `SpawnableObjects` | 7 | 7 | 3.56 | 3.56 | 0.00 |
| `Tutorial` | 3 | 3 | 2.10 | 2.10 | 0.00 |
| `Spirits` | 4 | 4 | 0.42 | 0.42 | 0.00 |
| `Campaign` | 5 | 5 | 0.36 | 0.36 | 0.00 |
| `NPC` | 5 | 5 | 0.02 | 0.02 | 0.00 |
| **TOTAL** | **271** | **297** | **224.69** | **180.44** | **44.24** |

### Unlinked Atlas PNG Verification (15 files, 44.24 MB)

| File | Size MB | Full-Repo GUID References | Safe to Delete? |
|---|---:|---|---|
| `Assets/Spines/CharacterV2/Burning Striker/Burning Striker_2.png` | 6.33 | None (`[]`) | **YES — zero refs** |
| `Assets/Spines/Effect/Effect Skill/Thunderclap/Thunderclap_2.png` | 5.75 | None (`[]`) | **YES — zero refs** |
| `Assets/Spines/CharacterV2/Griffin Defender/Griffin Defender_2.png` | 5.04 | None (`[]`) | **YES — zero refs** |
| `Assets/Spines/CharacterV2/Griffin Defender/Griffin Defender_3.png` | 3.07 | None (`[]`) | **YES — zero refs** |
| `Assets/Spines/CharacterV2/Tornado Capturer/Tornado Capturer_2.png` | 2.50 | None (`[]`) | **YES — zero refs** |
| `Assets/Spines/Roguelike/Shop-inside/ShopRoguelike_5.png` | 2.05 | None (`[]`) | **YES — zero refs** |
| `Assets/Spines/Enemy/Winged Outrider/Winged Outrider_2.png` | 1.96 | None (`[]`) | **YES — zero refs** |
| `Assets/Spines/Game/Victory - Mobile/bgr.png` | 2.98 | `Mobile_GameEndScene.prefab`, `Tablet_GameEndScene.prefab` | NO (used) |
| `Assets/Spines/CharacterV2/Orc Necromancer/Orc Necromancer_2.png` | 2.92 | `Orc Necromancer_Orc Necromancer_2.mat` | NO (used) |
| `Assets/Spines/CharacterV2/Orc Necromancer/Orc Necromancer_3.png` | 2.63 | `Orc Necromancer_Orc Necromancer_3.mat` | NO (used) |
| `Assets/Spines/Game/Defeat - Mobile/BG Defeat.png` | 2.33 | `Mobile_GameEndScene.prefab`, `Tablet_GameEndScene.prefab` | NO (used) |
| `Assets/Spines/Effect/Victory/BG/BG.png` | 2.07 | `GameEndScene.prefab` | NO (used) |
| `Assets/Spines/CharacterV2/Orc Necromancer/Orc Necromancer_4.png` | 2.03 | `Orc Necromancer_4.mat`, `Orc Necromancer_4-Additive.mat` | NO (used) |
| `Assets/Spines/Effect/Lose/BG.png` | 1.47 | `GameEndScene.prefab` | NO (used) |
| `Assets/Spines/Effect/Victory/BG/fire.png` | 1.10 | `GameEndScene.prefab`, `Mobile_GameEndScene.prefab`, `Tablet_GameEndScene.prefab` | NO (used) |

---

## 3. All 46 Embedded Spines in `BaseScene.unity` (43 `SkeletonAnimation` + 3 `SkeletonGraphic`)

| # | Type | Active | Hierarchy Path | SkeletonData | Anim (loop) | Ext Ref | Class | Action |
|---:|---|---:|---|---|---|---|---|---|
| 1 | `SkeletonAnimation` | Y | `BaseBuildingCanvas/Scroll View/Viewport/Content/NPCLayer/NPC/DanLang-1(2)` | `DanLang 2_SkeletonData.asset` | `animation` (True) | `none` | C | Skip (`NPCWalkController` tweens `Skeleton.A`) |
| 2 | `SkeletonAnimation` | Y | `NPCLayer/NPC/DanLang-2(2)` | `DanLang 2_SkeletonData.asset` | `animation` (True) | `none` | C | Skip (`NPCWalkController` tweens `Skeleton.A`) |
| 3 | `SkeletonAnimation` | Y | `NPCLayer/NPC/DanLang-1(3)` | `dan lang old_SkeletonData.asset` | `animation` (True) | `none` | C | Skip (`NPCWalkController` tweens `Skeleton.A`) |
| 4 | `SkeletonAnimation` | Y | `NPCLayer/NPC/DanLang-2(3)` | `DanLang_SkeletonData.asset` | `animation` (True) | `none` | C | Skip (`NPCWalkController` tweens `Skeleton.A`) |
| 5 | `SkeletonAnimation` | Y | `NPCLayer/NPC/DanLang-2` | `dan lang old chubby_SkeletonData.asset` | `animation` (True) | `none` | C | Skip (`NPCWalkController` tweens `Skeleton.A`) |
| 6 | `SkeletonAnimation` | Y | `BaseBuildingCanvas/Scroll View/Viewport/Content/NPCLayer/NPC/DanLang-3` | `DanLang 2_SkeletonData.asset` | `animation` (True) | `none` | C | Skip (`NPCWalkController` tweens `Skeleton.A`) |
| 7 | `SkeletonAnimation` | Y | `NPCLayer/NPC/DanLang-4` | `DanLang_SkeletonData.asset` | `animation` (True) | `none` | C | Skip (`NPCWalkController` tweens `Skeleton.A`) |
| 8 | `SkeletonAnimation` | Y | `BaseBuildingCanvas/Scroll View/Viewport/Content/NPCLayer/NPC/DanLang-2(4)` | `DanLang 3_SkeletonData.asset` | `animation` (True) | `none` | C | Skip (`NPCWalkController` tweens `Skeleton.A`) |
| 9 | `SkeletonAnimation` | Y | `BaseBuildingCanvas/Scroll View/Viewport/Content/NPCLayer/NPC/DanLang-2(5)` | `DanLang 2_SkeletonData.asset` | `animation` (True) | `none` | C | Skip (`NPCWalkController` tweens `Skeleton.A`) |
| 10 | `SkeletonAnimation` | Y | `MainHUDCanvas/Container/BottomRightBar/ButtonList (1)/BuildingBtn/Spine GameObject (Block)` | `Block_SkeletonData.asset` | `idle` (True) | `GameFeature.cs@1583858871` | B | Keep (`GameFeature` idle/break) |
| 11 | `SkeletonAnimation` | Y | `BaseBuildingCanvas/Scroll View/Viewport/Content/NPCLayer/NPC/DanLang-5(3)` | `dan lang old chubby_SkeletonData.asset` | `animation` (True) | `none` | C | Skip (`NPCWalkController` tweens `Skeleton.A`) |
| 12 | `SkeletonAnimation` | Y | `NPCLayer/NPC/DanLang-4(1)` | `dan lang old chubby_SkeletonData.asset` | `animation` (True) | `none` | C | Skip (`NPCWalkController` tweens `Skeleton.A`) |
| 13 | `SkeletonAnimation` | Y | `BaseBuildingCanvas/Scroll View/Viewport/Content/NPCLayer/NPC/DanLang-2(3)` | `DanLang_SkeletonData.asset` | `animation` (True) | `none` | C | Skip (`NPCWalkController` tweens `Skeleton.A`) |
| 14 | `SkeletonAnimation` | Y | `BaseBuildingCanvas/Scroll View/Viewport/Content/BuildingContainer/BuildingSlots/selected_tiles/Front` | `Effect Re Bai_SkeletonData.asset` | `Font` (True) | `SelectedSlotHighLight.cs@211396701` | **A** (refactored) | Skip (typed `SelectedSlotHighLight` ref) |
| 15 | `SkeletonGraphic` | N | `MainHUDCanvas/Container/BattlepassBtn/SkeletonGraphic (NoteQuest)` | `NoteQuest_SkeletonData.asset` | `animation` (True) | `BattlePassButtonNotify.cs@1485086414` | **A** | **Replaced** (`Image` + `SimpleSpriteMotion`) |
| 16 | `SkeletonAnimation` | Y | `BaseBuildingCanvas/Scroll View/Viewport/Content/NPCLayer/NPC/DanLang-4(1)` | `dan lang old chubby_SkeletonData.asset` | `animation` (True) | `none` | C | Skip (`NPCWalkController` tweens `Skeleton.A`) |
| 17 | `SkeletonAnimation` | Y | `*(stripped/unassigned)*` | `NONE` | - | `MainScreenControllers.cs@1679401374` | C | Skip (`MainScreenControllers.SkeleBuildingLeaderBoard`) |
| 18 | `SkeletonAnimation` | Y | `NPCLayer/NPC/DanLang-5` | `dan lang old_SkeletonData.asset` | `animation` (True) | `none` | C | Skip (`NPCWalkController` tweens `Skeleton.A`) |
| 19 | `SkeletonAnimation` | Y | `BaseBuildingCanvas/Scroll View/Viewport/Content/NPCLayer/NPC/DanLang-2(2)` | `DanLang 2_SkeletonData.asset` | `animation` (True) | `none` | C | Skip (`NPCWalkController` tweens `Skeleton.A`) |
| 20 | `SkeletonAnimation` | Y | `BaseBuildingCanvas/Scroll View/Viewport/Content/NPCLayer/NPC/DanLang-6` | `DanLang_SkeletonData.asset` | `animation` (True) | `none` | C | Skip (`NPCWalkController` tweens `Skeleton.A`) |
| 21 | `SkeletonAnimation` | Y | `MainHUDCanvas/Container/BottomLeftBar/ButtonList/QuestBtn/Spine GameObject (Block)` | `Block_SkeletonData.asset` | `idle` (True) | `GameFeature.cs@1132240550` | B | Keep (`GameFeature` idle/break) |
| 22 | `SkeletonGraphic` | N | `MainHUDCanvas/Container/BottomLeftBar/ButtonList/PredictionBtn/SkeletonGraphic (NoteQuest)` | `NoteQuest_SkeletonData.asset` | `animation` (True) | `PredictionButtonNotify.cs@810134675` | **A** | **Replaced** (`Image` + `SimpleSpriteMotion`) |
| 23 | `SkeletonAnimation` | Y | `NPCLayer/NPC/DanLang-6` | `DanLang_SkeletonData.asset` | `animation` (True) | `none` | C | Skip (`NPCWalkController` tweens `Skeleton.A`) |
| 24 | `SkeletonAnimation` | Y | `BaseBuildingCanvas/Scroll View/Viewport/Content/BuildingContainer/BuildingSlots/selected_tiles/Base` | `Effect Re Bai_SkeletonData.asset` | `unscaledTime: 0` (True) | `SelectedSlotHighLight.cs@211396701` | **A** (refactored) | Skip (typed `SelectedSlotHighLight` ref) |
| 25 | `SkeletonAnimation` | Y | `BaseBuildingCanvas/Scroll View/Viewport/Content/NPCLayer/NPC/DanLang-4` | `DanLang_SkeletonData.asset` | `animation` (True) | `none` | C | Skip (`NPCWalkController` tweens `Skeleton.A`) |
| 26 | `SkeletonAnimation` | Y | `BaseBuildingCanvas/Scroll View/Viewport/Content/NPCLayer/NPC/DanLang-1` | `DanLang_SkeletonData.asset` | `animation` (True) | `none` | C | Skip (`NPCWalkController` tweens `Skeleton.A`) |
| 27 | `SkeletonGraphic` | N | `MainHUDCanvas/Container/BottomLeftBar/ButtonList/QuestBtn/SkeletonGraphic (NoteQuest)` | `NoteQuest_SkeletonData.asset` | `animation` (True) | `QuestButtonNotify.cs@1132240544` | **A** | **Replaced** (`Image` + `SimpleSpriteMotion`) |
| 28 | `SkeletonAnimation` | Y | `NPCLayer/NPC/DanLang-5(2)` | `DanLang_SkeletonData.asset` | `animation` (True) | `none` | C | Skip (`NPCWalkController` tweens `Skeleton.A`) |
| 29 | `SkeletonAnimation` | Y | `BaseBuildingCanvas/Scroll View/Viewport/Content/BuildingContainer/BuildingSlots/selected_tiles/Back` | `Effect Re Bai_SkeletonData.asset` | `Back` (True) | `SelectedSlotHighLight.cs@211396701` | **A** (refactored) | Skip (typed `SelectedSlotHighLight` ref) |
| 30 | `SkeletonAnimation` | Y | `NPCLayer/NPC/DanLang-1(1)` | `DanLang_SkeletonData.asset` | `animation` (True) | `none` | C | Skip (`NPCWalkController` tweens `Skeleton.A`) |
| 31 | `SkeletonAnimation` | Y | `NPCLayer/NPC/DanLang-5(1)` | `DanLang 3_SkeletonData.asset` | `animation` (True) | `none` | C | Skip (`NPCWalkController` tweens `Skeleton.A`) |
| 32 | `SkeletonAnimation` | Y | `BaseBuildingCanvas/Scroll View/Viewport/Content/NPCLayer/NPC/DanLang-5` | `dan lang old_SkeletonData.asset` | `animation` (True) | `none` | C | Skip (`NPCWalkController` tweens `Skeleton.A`) |
| 33 | `SkeletonAnimation` | Y | `NPCLayer/NPC/DanLang-3` | `DanLang 2_SkeletonData.asset` | `animation` (True) | `none` | C | Skip (`NPCWalkController` tweens `Skeleton.A`) |
| 34 | `SkeletonAnimation` | Y | `BaseBuildingCanvas/Scroll View/Viewport/Content/NPCLayer/NPC/DanLang-5(1)` | `DanLang 3_SkeletonData.asset` | `animation` (True) | `none` | C | Skip (`NPCWalkController` tweens `Skeleton.A`) |
| 35 | `SkeletonAnimation` | Y | `NPCLayer/NPC/DanLang-2(5)` | `DanLang 2_SkeletonData.asset` | `animation` (True) | `none` | C | Skip (`NPCWalkController` tweens `Skeleton.A`) |
| 36 | `SkeletonAnimation` | Y | `NPCLayer/NPC/DanLang-5(4)` | `dan lang old chubby_SkeletonData.asset` | `animation` (True) | `none` | C | Skip (`NPCWalkController` tweens `Skeleton.A`) |
| 37 | `SkeletonAnimation` | Y | `NPCLayer/NPC/DanLang-2(4)` | `DanLang 3_SkeletonData.asset` | `animation` (True) | `none` | C | Skip (`NPCWalkController` tweens `Skeleton.A`) |
| 38 | `SkeletonAnimation` | Y | `BaseBuildingCanvas/Scroll View/Viewport/Content/NPCLayer/NPC/DanLang-1(3)` | `dan lang old_SkeletonData.asset` | `animation` (True) | `none` | C | Skip (`NPCWalkController` tweens `Skeleton.A`) |
| 39 | `SkeletonAnimation` | Y | `BaseBuildingCanvas/Scroll View/Viewport/Content/NPCLayer/NPC/DanLang-2` | `dan lang old chubby_SkeletonData.asset` | `animation` (True) | `none` | C | Skip (`NPCWalkController` tweens `Skeleton.A`) |
| 40 | `SkeletonAnimation` | Y | `BaseBuildingCanvas/Scroll View/Viewport/Content/NPCLayer/NPC/DanLang-1(1)` | `DanLang_SkeletonData.asset` | `animation` (True) | `none` | C | Skip (`NPCWalkController` tweens `Skeleton.A`) |
| 41 | `SkeletonAnimation` | Y | `BaseBuildingCanvas/Scroll View/Viewport/Content/NPCLayer/NPC/DanLang-5(4)` | `dan lang old chubby_SkeletonData.asset` | `animation` (True) | `none` | C | Skip (`NPCWalkController` tweens `Skeleton.A`) |
| 42 | `SkeletonAnimation` | Y | `NPCLayer/NPC/DanLang-5(3)` | `dan lang old chubby_SkeletonData.asset` | `animation` (True) | `none` | C | Skip (`NPCWalkController` tweens `Skeleton.A`) |
| 43 | `SkeletonAnimation` | Y | `BaseBuildingCanvas/Scroll View/Viewport/Content/NPCLayer/NPC/DanLang-5(2)` | `DanLang_SkeletonData.asset` | `animation` (True) | `none` | C | Skip (`NPCWalkController` tweens `Skeleton.A`) |
| 44 | `SkeletonAnimation` | Y | `MainHUDCanvas/Container/BottomLeftBar/ButtonList/PredictionBtn/Spine GameObject (Block)` | `Block_SkeletonData.asset` | `idle` (True) | `GameFeature.cs@810134674` | B | Keep (`GameFeature` idle/break) |
| 45 | `SkeletonAnimation` | Y | `NPCLayer/NPC/DanLang-1(2)` | `DanLang 2_SkeletonData.asset` | `animation` (True) | `none` | C | Skip (`NPCWalkController` tweens `Skeleton.A`) |
| 46 | `SkeletonAnimation` | Y | `NPCLayer/NPC/DanLang-1` | `DanLang_SkeletonData.asset` | `animation` (True) | `none` | C | Skip (`NPCWalkController` tweens `Skeleton.A`) |

---

## 4. Full Audit Table — All 271 `SkeletonDataAsset` Files in `Assets/Spines/`

### 4.1. `Assets/Spines/Effect/` (68 SkeletonData)

| Class | SkeletonData | Linked PNG MB | Atlas Dims | Bones | Regions | Anims | Usage (BS/SC/PF) | Recommendation / C# Verification |
|---|---|---:|---|---:|---:|---|---|---|
| **C** | `Effect Character-Card/Effect Fire Turtle Damage/Fire_SkeletonData.asset` | 2.01 | `1812x1812` | 4 | 57 | `animation` | 0/0/1 | Review card effect -> ParticleSystem/Shader — Single-anim card overlay (`EffectBlock`, `EffectChangeHero`, `EffectSummonHero`). |
| **B** | `Lose/Hiep si - lose/Defeat_SkeletonData.asset` | 2.00 | `1928x1928` | 169 | 20 | `animation` | 0/0/1 | Keep as Spine — Complex/skill/combat animation or external library VFX. |
| **C** | `Effect UI/Victory/Victory_SkeletonData.asset` | 1.88 | `1568x1568` | 58 | 36 | `animation` | 0/2/0 | Artist sign-off (Battle phase banners) — 1-frame/short UI banners (`Action/Command/Boss Phase`, `Waves Cleared`); 48-67 bones, heavy draw calls. |
| **B** | `Victory/Hiep si/Victory_SkeletonData.asset` | 1.87 | `1936x1936` | 116 | 45 | `animation` | 0/0/1 | Keep as Spine — Complex/skill/combat animation or external library VFX. |
| **C** | `Effect Character-Card/Effect Change Hero/EffectChangeHero_SkeletonData.asset` | 1.61 | `1492x1492` | 19 | 36 | `animation` | 0/0/3 | Review card effect -> ParticleSystem/Shader — Single-anim card overlay (`EffectBlock`, `EffectChangeHero`, `EffectSummonHero`). |
| **C** | `Effect Character-Card/Effect Summon Hero/EffectSummonHero_SkeletonData.asset` | 1.61 | `1492x1492` | 19 | 36 | `animation` | 0/0/0 | Review card effect -> ParticleSystem/Shader — Single-anim card overlay (`EffectBlock`, `EffectChangeHero`, `EffectSummonHero`). |
| **B** | `Effect Skill/moondew/Conjure_SkeletonData.asset` | 1.34 | `2212x2212` | 25 | 8 | `animation` | 0/0/0 | Keep as Spine — Complex/skill/combat animation or external library VFX. |
| **C** | `Effect UI/Defeat/Defeat_SkeletonData.asset` | 1.12 | `1200x1200` | 48 | 27 | `animation` | 0/2/0 | Artist sign-off (Battle phase banners) — 1-frame/short UI banners (`Action/Command/Boss Phase`, `Waves Cleared`); 48-67 bones, heavy draw calls. |
| **C** | `Effect Character-Card/Effect Poison/Poison_SkeletonData.asset` | 0.68 | `1180x1180` | 26 | 62 | `animation` | 0/0/1 | Review card effect -> ParticleSystem/Shader — Single-anim card overlay (`EffectBlock`, `EffectChangeHero`, `EffectSummonHero`). |
| **C** | `CardBattle2/Vong Quay Dau Bai_SkeletonData.asset` | 0.54 | `948x948` | 10 | 11 | `DauBaiDuoi - P`, `DauBaiDuoi - T`, `DauBaiPhai - P` (+5) | 0/0/1 | Artist sign-off (CardBattle wheel) — Directional wheel (`DauBai*`) with 4-8 directional animations; verify gameplay timing hooks. |
| **C** | `CardBattle/DauBai_SkeletonData.asset` | 0.53 | `948x948` | 11 | 10 | `DauBaiDuoi`, `DauBaiPhai`, `DauBaiTrai` (+1) | 0/0/1 | Artist sign-off (CardBattle wheel) — Directional wheel (`DauBai*`) with 4-8 directional animations; verify gameplay timing hooks. |
| **C** | `Victory/Rank/Board Victory_SkeletonData.asset` | 0.51 | `1928x1928` | 11 | 11 | `idle`, `show` | 0/0/1 | Artist sign-off (Rank board banner) — 7-11 bones only, 0 mesh, **2800-3000px atlases (2.24+1.96 MB)**. Consider Sprite + DOTween reveal. |
| **C** | `Lose/Rank/Lose_SkeletonData.asset` | 0.44 | `1928x1928` | 10 | 10 | `idle`, `show` | 0/0/1 | Artist sign-off (Rank board banner) — 7-11 bones only, 0 mesh, **2800-3000px atlases (2.24+1.96 MB)**. Consider Sprite + DOTween reveal. |
| **C** | `Effect Character-Card/Effect Card Idle Block/EffectBlock_SkeletonData.asset` | 0.36 | `2160x2160` | 32 | 5 | `animation` | 0/0/1 | Review card effect -> ParticleSystem/Shader — Single-anim card overlay (`EffectBlock`, `EffectChangeHero`, `EffectSummonHero`). |
| **B** | `Effect Skill/Heal/HealEffect_SkeletonData.asset` | 0.29 | `584x584` | 17 | 38 | `animation` | 0/0/1 | Keep as Spine — Complex/skill/combat animation or external library VFX. |
| **B** | `Effect Skill/ClearDebuff/ClearDebuffEffect_SkeletonData.asset` | 0.28 | `584x584` | 17 | 38 | `animation` | 0/0/1 | Keep as Spine — Complex/skill/combat animation or external library VFX. |
| **B** | `Effect Skill/Poison/poison_SkeletonData.asset` | 0.28 | `904x904` | 25 | 63 | `animation` | 0/0/1 | Keep as Spine — Complex/skill/combat animation or external library VFX. |
| **C** | `Effect UI/Boss Phase/Boss Fighting_SkeletonData.asset` | 0.21 | `1032x1032` | 67 | 43 | `animation` | 0/0/0 | Artist sign-off (Battle phase banners) — 1-frame/short UI banners (`Action/Command/Boss Phase`, `Waves Cleared`); 48-67 bones, heavy draw calls. |
| **C** | `Effect UI/Effect Phase/Boss Fighting/Boss Fighting_SkeletonData.asset` | 0.21 | `1032x1032` | 67 | 43 | `animation` | 0/2/0 | Artist sign-off (Battle phase banners) — 1-frame/short UI banners (`Action/Command/Boss Phase`, `Waves Cleared`); 48-67 bones, heavy draw calls. |
| **C** | `Effect UI/Effect Phase/Command Phase/Command Phase_SkeletonData.asset` | 0.21 | `1008x1008` | 48 | 32 | `animation` | 0/2/0 | Artist sign-off (Battle phase banners) — 1-frame/short UI banners (`Action/Command/Boss Phase`, `Waves Cleared`); 48-67 bones, heavy draw calls. |
| **C** | `Effect UI/Effect Phase/Action Phase/Action Phase_SkeletonData.asset` | 0.20 | `1036x1036` | 54 | 36 | `animation` | 0/2/1 | Artist sign-off (Battle phase banners) — 1-frame/short UI banners (`Action/Command/Boss Phase`, `Waves Cleared`); 48-67 bones, heavy draw calls. |
| **C** | `Chest/5/Ruong5_SkeletonData.asset` | 0.20 | `520x524` | 8 | 7 | `Sau`, `Truoc` | 0/1/1 | Artist sign-off (reward chest) — Chest open/front-back layers (`Ruong1..6`, `Ruong Vang`, `RuongDong`). Keep or replace with DOTween/Animator sequence. |
| **C** | `Chest/4/Ruong4_SkeletonData.asset` | 0.20 | `296x920` | 4 | 8 | `Sau`, `Truoc` | 0/1/1 | Artist sign-off (reward chest) — Chest open/front-back layers (`Ruong1..6`, `Ruong Vang`, `RuongDong`). Keep or replace with DOTween/Animator sequence. |
| **C** | `Effect UI/Wave Cleared/Waves Cleared_SkeletonData.asset` | 0.20 | `1020x1020` | 53 | 34 | `animation` | 0/2/0 | Artist sign-off (Battle phase banners) — 1-frame/short UI banners (`Action/Command/Boss Phase`, `Waves Cleared`); 48-67 bones, heavy draw calls. |
| **C** | `Effect Skill/Stasis/Stasis_SkeletonData.asset` | 0.18 | `404x404` | 23 | 10 | `animation` | 0/0/1 | Review skill VFX -> ParticleSystem — Compact single-anim skill effect; evaluate batch conversion to ParticleSystem. |
| **C** | `Effect Skill/Conjure/Conjure_SkeletonData.asset` | 0.18 | `596x316` | 23 | 7 | `animation` | 0/0/1 | Review skill VFX -> ParticleSystem — Compact single-anim skill effect; evaluate batch conversion to ParticleSystem. |
| **C** | `Effect Skill/KhienBaoVe/SheildLight_SkeletonData.asset` | 0.17 | `536x536` | 23 | 12 | `animation` | 0/0/1 | Review skill VFX -> ParticleSystem — Compact single-anim skill effect; evaluate batch conversion to ParticleSystem. |
| **B** | `Effect Skill/Kneel/Kneel_SkeletonData.asset` | 0.16 | `668x216` | 33 | 18 | `animation` | 0/0/1 | Keep as Spine — Complex/skill/combat animation or external library VFX. |
| **C** | `Effect Skill/Earwax/atlas/Earwax_SkeletonData.asset` | 0.16 | `496x496` | 23 | 9 | `animation` | 0/0/0 | Review skill VFX -> ParticleSystem — Compact single-anim skill effect; evaluate batch conversion to ParticleSystem. |
| **C** | `Effect Skill/Energize/Engergize_SkeletonData.asset` | 0.16 | `568x312` | 23 | 7 | `animation` | 0/0/1 | Review skill VFX -> ParticleSystem — Compact single-anim skill effect; evaluate batch conversion to ParticleSystem. |
| **C** | `Effect Skill/Ring Strike/atlas/Ring Strike_SkeletonData.asset` | 0.16 | `536x536` | 24 | 13 | `animation` | 0/0/0 | Review skill VFX -> ParticleSystem — Compact single-anim skill effect; evaluate batch conversion to ParticleSystem. |
| **C** | `Effect Skill/Devour/Devour_SkeletonData.asset` | 0.16 | `164x956` | 11 | 27 | `animation` | 0/0/1 | Review skill VFX -> ParticleSystem — Compact single-anim skill effect; evaluate batch conversion to ParticleSystem. |
| **C** | `Chest/2/Ruong2_SkeletonData.asset` | 0.15 | `600x232` | 3 | 3 | `Sau`, `Truoc` | 0/1/1 | Artist sign-off (reward chest) — Chest open/front-back layers (`Ruong1..6`, `Ruong Vang`, `RuongDong`). Keep or replace with DOTween/Animator sequence. |
| **C** | `Effect Skill/Ring Bloom/atlas/Ring Bloom_SkeletonData.asset` | 0.15 | `424x424` | 23 | 9 | `animation` | 0/0/0 | Review skill VFX -> ParticleSystem — Compact single-anim skill effect; evaluate batch conversion to ParticleSystem. |
| **C** | `Effect Skill/Ring Surge/atlas/Ring Surge_SkeletonData.asset` | 0.14 | `536x536` | 24 | 13 | `animation` | 0/0/0 | Review skill VFX -> ParticleSystem — Compact single-anim skill effect; evaluate batch conversion to ParticleSystem. |
| **A** | `Effect Character-Card/Effect Damage/Spark_SkeletonData.asset` | 0.14 | `2132x156` | 2 | 14 | `animation` | 0/2/2 | Replace with ParticleSystem / flipbook — 2 bones, 1 slot, 0 mesh; attachment-swap spark strip (2132x156 / 2424x120). |
| **C** | `Chest/1/Ruong1_SkeletonData.asset` | 0.13 | `360x336` | 2 | 3 | `Sau`, `Truoc` | 0/1/1 | Artist sign-off (reward chest) — Chest open/front-back layers (`Ruong1..6`, `Ruong Vang`, `RuongDong`). Keep or replace with DOTween/Animator sequence. |
| **C** | `Effect Skill/LaserSight/LaserSight_SkeletonData.asset` | 0.13 | `736x208` | 23 | 9 | `animation` | 0/0/0 | Review skill VFX -> ParticleSystem — Compact single-anim skill effect; evaluate batch conversion to ParticleSystem. |
| **C** | `Effect Skill/IronSkin/Ironskin_SkeletonData.asset` | 0.13 | `356x356` | 23 | 9 | `animation` | 0/0/1 | Review skill VFX -> ParticleSystem — Compact single-anim skill effect; evaluate batch conversion to ParticleSystem. |
| **A** | `Effect Character-Card/Effect Particle Card/particular_SkeletonData.asset` | 0.12 | `3384x172` | 2 | 20 | `animation` | 0/0/3 | Replace with ParticleSystem — 2 bones, 1 slot, 0 mesh; 3384x172 flipbook strip used on `BattleSpirit/CellRune/CellThunderRod`. |
| **C** | `Effect Skill/Ring Shield/atlas/Ring Shield_SkeletonData.asset` | 0.12 | `444x444` | 23 | 9 | `animation` | 0/0/0 | Review skill VFX -> ParticleSystem — Compact single-anim skill effect; evaluate batch conversion to ParticleSystem. |
| **C** | `Chest/3/Ruong3_SkeletonData.asset` | 0.12 | `648x172` | 2 | 4 | `Sau`, `Truoc` | 0/1/1 | Artist sign-off (reward chest) — Chest open/front-back layers (`Ruong1..6`, `Ruong Vang`, `RuongDong`). Keep or replace with DOTween/Animator sequence. |
| **C** | `Chest/6/Ruong6_SkeletonData.asset` | 0.11 | `536x168` | 2 | 2 | `Truoc` | 0/1/1 | Artist sign-off (reward chest) — Chest open/front-back layers (`Ruong1..6`, `Ruong Vang`, `RuongDong`). Keep or replace with DOTween/Animator sequence. |
| **C** | `Effect Skill/Doze Off/atlas/Doze Off_SkeletonData.asset` | 0.11 | `496x496` | 25 | 10 | `animation` | 0/0/0 | Review skill VFX -> ParticleSystem — Compact single-anim skill effect; evaluate batch conversion to ParticleSystem. |
| **C** | `Effect Skill/double hit/Double Hit_SkeletonData.asset` | 0.10 | `308x576` | 6 | 5 | `animation` | 0/0/1 | Review skill VFX -> ParticleSystem — Compact single-anim skill effect; evaluate batch conversion to ParticleSystem. |
| **C** | `Effect Skill/CrossSword/CrossSword_SkeletonData.asset` | 0.09 | `864x204` | 7 | 5 | `animation` | 0/0/1 | Review skill VFX -> ParticleSystem — Compact single-anim skill effect; evaluate batch conversion to ParticleSystem. |
| **C** | `SkullGlow/SkullGlow_SkeletonData.asset` | 0.08 | `640x640` | 6 | 23 | `skullglow` | 0/0/2 | Artist sign-off (reward modal skulls) — Referenced directly by `MysteriousCardRewardScene.cs` & `MysteriousUnitRewardScene.cs`. |
| **C** | `SkullNotGlow/SkullNoGlow_SkeletonData.asset` | 0.08 | `640x640` | 6 | 23 | `skull` | 0/0/2 | Artist sign-off (reward modal skulls) — Referenced directly by `MysteriousCardRewardScene.cs` & `MysteriousUnitRewardScene.cs`. |
| **C** | `Effect Skill/Thunderclap/Thunderclap_SkeletonData.asset` | 0.06 | `844x844` | 8 | 8 | `animation` | 0/0/1 | Review skill VFX -> ParticleSystem — Compact single-anim skill effect; evaluate batch conversion to ParticleSystem. |
| **A** | `Effect Skill/SparkBack/Spark_Back_SkeletonData.asset` | 0.06 | `2424x120` | 2 | 11 | `animation` | 0/0/0 | Replace with ParticleSystem / flipbook — 2 bones, 1 slot, 0 mesh; attachment-swap spark strip (2132x156 / 2424x120). |
| **C** | `Effect Skill/Bloodspring/Bloodspring_SkeletonData.asset` | 0.05 | `153x478` | 11 | 6 | `animation` | 0/0/0 | Review skill VFX -> ParticleSystem — Compact single-anim skill effect; evaluate batch conversion to ParticleSystem. |
| **B** | `Effect Skill/Cube Block/Cube Block_SkeletonData.asset` | 0.05 | `240x240` | 138 | 15 | `animation` | 0/0/1 | Keep (interactive unlock VFX) — `GameFeature.cs` plays `'idle'` and `'break'` on 3 BaseScene buttons. |
| **A** | `Effect UI/EffectChooseHero/EffectChooseHero_SkeletonData.asset` | 0.05 | `504x504` | 2 | 1 | `animation` | 0/0/4 | Needs C# refactor (Game02Drag.cs:269) — 2 bones, 2 slots, 0 mesh; pure Z-rotate ring. `Game02Drag.cs:269` sets `GetComponent<SkeletonAnimation>().unscaledTime`. |
| **C** | `Effect Skill/Crit up 2/CRIT UP II_SkeletonData.asset` | 0.05 | `200x276` | 10 | 7 | `animation` | 0/0/1 | Review skill VFX -> ParticleSystem — Compact single-anim skill effect; evaluate batch conversion to ParticleSystem. |
| **C** | `Effect Skill/Combustion/Combustion_SkeletonData.asset` | 0.05 | `324x152` | 23 | 7 | `animation` | 0/0/1 | Review skill VFX -> ParticleSystem — Compact single-anim skill effect; evaluate batch conversion to ParticleSystem. |
| **A** | `Effect Skill/Leech/Leech_SkeletonData.asset` | 0.04 | `248x168` | 5 | 3 | `animation` | 0/0/1 | Candidate (status icon VFX) — Small 3-7 slot looping icon VFX -> Sprite + `SimpleSpriteMotion` (bob/spin/pulse). |
| **A** | `Arrow/MuiTen_SkeletonData.asset` | 0.04 | `200x192` | 5 | 2 | `animation` | 0/0/1 | Needs C# refactor (CardDesk.cs) — 5 bones, 3 slots, 0 mesh; pure alpha blink arrow. Typed `SkeletonAnimation indicator_next/prev`. |
| **A** | `NewQuest/NewQuest_SkeletonData.asset` | 0.03 | `160x484` | 8 | 7 | `1`, `2` | 0/0/2 | Candidate (verify `ItemTask.cs`) — 0.02-0.03 MB UI quest badge/frame; `ItemTask.cs` calls `AnimationState.SetAnimation`. |
| **C** | `Effect Skill/Blood Strike/Bloodstrike_SkeletonData.asset` | 0.03 | `240x132` | 15 | 6 | `animation` | 0/0/1 | Review skill VFX -> ParticleSystem — Compact single-anim skill effect; evaluate batch conversion to ParticleSystem. |
| **C** | `Effect Skill/ThunderOG/Thunderog_SkeletonData.asset` | 0.03 | `176x176` | 13 | 10 | `animation` | 0/0/1 | Review skill VFX -> ParticleSystem — Compact single-anim skill effect; evaluate batch conversion to ParticleSystem. |
| **A** | `Effect Character-Card/Effect Explode/vien_SkeletonData.asset` | 0.03 | `1208x1208` | 2 | 3 | `animation` | 0/2/1 | Replace with Sprite pulse (Game01/BattleSpirit) — 2 bones, 3 slots, 0 mesh; scale/alpha border glow (1208x1208 atlas). |
| **C** | `Effect Skill/Brutal/Brutal_SkeletonData.asset` | 0.03 | `116x268` | 8 | 9 | `animation` | 0/0/1 | Review skill VFX -> ParticleSystem — Compact single-anim skill effect; evaluate batch conversion to ParticleSystem. |
| **A** | `Effect Skill/Sleep/Sleep_SkeletonData.asset` | 0.03 | `180x180` | 7 | 1 | `animation` | 0/0/2 | Candidate (status icon VFX) — Small 3-7 slot looping icon VFX -> Sprite + `SimpleSpriteMotion` (bob/spin/pulse). |
| **A** | `Effect Skill/Confused/Confused_SkeletonData.asset` | 0.03 | `412x412` | 44 | 3 | `animation` | 0/0/2 | Candidate (status icon VFX) — Small 3-7 slot looping icon VFX -> Sprite + `SimpleSpriteMotion` (bob/spin/pulse). |
| **A** | `Quest NewBie/Quest NewBie_SkeletonData.asset` | 0.02 | `1056x92` | 12 | 6 | `khung`, `vector` | 0/0/2 | Candidate (verify `ItemTask.cs`) — 0.02-0.03 MB UI quest badge/frame; `ItemTask.cs` calls `AnimationState.SetAnimation`. |
| **B** | `Effect Skill/LetmRip/LetmRip_SkeletonData.asset` | 0.02 | `220x128` | 30 | 13 | `animation` | 0/0/1 | Keep as Spine — Complex/skill/combat animation or external library VFX. |
| **C** | `Effect Skill/weaken/Weaken_SkeletonData.asset` | 0.02 | `240x116` | 12 | 8 | `animation` | 0/0/1 | Review skill VFX -> ParticleSystem — Compact single-anim skill effect; evaluate batch conversion to ParticleSystem. |
| **A** | `Effect UI/Turn/Turn_SkeletonData.asset` | 0.01 | `628x628` | 5 | 15 | `animation` | 0/2/0 | Candidate (UI fade banner) — 5 bones, 0 mesh; scale/translate/alpha only (`Game01`, `Tablet_Game01`). |

### 4.2. `Assets/Spines/Terrain/` (12 SkeletonData)

| Class | SkeletonData | Linked PNG MB | Atlas Dims | Bones | Regions | Anims | Usage (BS/SC/PF) | Recommendation / C# Verification |
|---|---|---:|---|---:|---:|---|---|---|
| **C** | `NenThuy3x3/NenThuy3x3_SkeletonData.asset` | 2.37 | `2424x2424` | 201 | 163 | `block-idle`, `block-transfrom` | 0/0/0 | Artist sign-off (Heavy bone count!) — Elemental tile backgrounds (`NenPhong3x3` has **558 bones**, `NenThuy` **240 bones**!). Consider shader/flipbook + cap maxTextureSize=1024. |
| **C** | `NenThuy/NenThuy_SkeletonData.asset` | 1.65 | `1880x1880` | 240 | 185 | `block-idle`, `block-transfrom` | 0/0/0 | Artist sign-off (Heavy bone count!) — Elemental tile backgrounds (`NenPhong3x3` has **558 bones**, `NenThuy` **240 bones**!). Consider shader/flipbook + cap maxTextureSize=1024. |
| **C** | `NenTho3x3/NenTho3x3_SkeletonData.asset` | 0.38 | `1068x1068` | 165 | 40 | `block-idle`, `block-transfrom` | 0/0/0 | Artist sign-off (Heavy bone count!) — Elemental tile backgrounds (`NenPhong3x3` has **558 bones**, `NenThuy` **240 bones**!). Consider shader/flipbook + cap maxTextureSize=1024. |
| **C** | `NenHoa3x3/NenHoa3x3_SkeletonData.asset` | 0.38 | `812x812` | 170 | 43 | `block-idle`, `block-transform` | 0/0/0 | Artist sign-off (Heavy bone count!) — Elemental tile backgrounds (`NenPhong3x3` has **558 bones**, `NenThuy` **240 bones**!). Consider shader/flipbook + cap maxTextureSize=1024. |
| **A** | `EffectSang/EffectSang_SkeletonData.asset` | 0.33 | `936x936` | 22 | 37 | `block-transform` | 0/0/1 | Replace with ParticleSystem / additive Sprite — Ground cell glow (`GameResources.prefab`). `EffectSang3x3` uses 110 bones / 62 meshes for a tile shine! |
| **A** | `CaiDe3x3/CaiDe3x3_SkeletonData.asset` | 0.28 | `860x860` | 3 | 8 | `block-idle`, `block-transform` | 0/0/1 | Needs C# refactor (BattleCell.cs) — 3-4 bones, 0 mesh, **0 animation keyframes** (completely static!). Replace with SpriteRenderer. |
| **A** | `EffectSang3x3/EffectSang3x3_SkeletonData.asset` | 0.27 | `812x812` | 110 | 69 | `effect-sang-3x3` | 0/0/1 | Replace with ParticleSystem / additive Sprite — Ground cell glow (`GameResources.prefab`). `EffectSang3x3` uses 110 bones / 62 meshes for a tile shine! |
| **C** | `NenHoa/NenHoa_SkeletonData.asset` | 0.25 | `588x588` | 129 | 86 | `block-idle`, `block-transform` | 0/0/0 | Artist sign-off (Heavy bone count!) — Elemental tile backgrounds (`NenPhong3x3` has **558 bones**, `NenThuy` **240 bones**!). Consider shader/flipbook + cap maxTextureSize=1024. |
| **A** | `CaiDe/CaiDe_SkeletonData.asset` | 0.17 | `1868x116` | 4 | 11 | `block-idle`, `block-transform` | 0/0/1 | Needs C# refactor (BattleCell.cs) — 3-4 bones, 0 mesh, **0 animation keyframes** (completely static!). Replace with SpriteRenderer. |
| **C** | `NenTho/NenTho_SkeletonData.asset` | 0.15 | `944x944` | 2 | 5 | `block-idle`, `block-transform` | 0/0/0 | Artist sign-off (Heavy bone count!) — Elemental tile backgrounds (`NenPhong3x3` has **558 bones**, `NenThuy` **240 bones**!). Consider shader/flipbook + cap maxTextureSize=1024. |
| **C** | `NenPhong3x3/NenPhong3x3_SkeletonData.asset` | 0.14 | `528x528` | 558 | 36 | `block-idle`, `block-transform` | 0/0/0 | Artist sign-off (Heavy bone count!) — Elemental tile backgrounds (`NenPhong3x3` has **558 bones**, `NenThuy` **240 bones**!). Consider shader/flipbook + cap maxTextureSize=1024. |
| **C** | `NenPhong/NenPhong_SkeletonData.asset` | 0.14 | `336x336` | 304 | 37 | `block-idle`, `block-transform` | 0/0/0 | Artist sign-off (Heavy bone count!) — Elemental tile backgrounds (`NenPhong3x3` has **558 bones**, `NenThuy` **240 bones**!). Consider shader/flipbook + cap maxTextureSize=1024. |

### 4.3. `Assets/Spines/Building/` (31 SkeletonData)

| Class | SkeletonData | Linked PNG MB | Atlas Dims | Bones | Regions | Anims | Usage (BS/SC/PF) | Recommendation / C# Verification |
|---|---|---:|---|---:|---:|---|---|---|
| **A** | `XayNha/Light_SkeletonData.asset` | 4.30 | `4012x3512, 3912x2208` | 4 | 31 | `animation` | 0/0/2 | High-value! Needs artist sprite export — **4.30 MB (4012x3512 + 3912x2208!)** for 4 bones, 2 slots, 0 mesh alpha glow rays -> Sprite + ParticleSystem saves ~4.3 MB disk / massive VRAM. |
| **B** | `CivicCenter/Level2/Nha Chinh Lv2_SkeletonData.asset` | 1.97 | `3532x588` | 143 | 125 | `idle` | 0/0/0 | Keep as Spine (Building) — Animated city building (smoke/water/characters/gears). Cap atlas to 1024. |
| **B** | `CivicCenter/Level3/Nha chinh Lv3_SkeletonData.asset` | 1.79 | `2056x2056` | 418 | 119 | `animation` | 0/0/0 | Keep as Spine (Building) — Animated city building (smoke/water/characters/gears). Cap atlas to 1024. |
| **B** | `WEALTH FLOW/WEALTH FLOW_SkeletonData.asset` | 1.69 | `1452x1452` | 68 | 116 | `animation` | 0/0/1 | Keep as Spine (Building) — Animated city building (smoke/water/characters/gears). Cap atlas to 1024. |
| **A** | `XayNha/XayNha_SkeletonData.asset` | 1.32 | `1724x1256` | 4 | 5 | `animation` | 0/0/2 | Needs artist sprite + ParticleSystem — 1.32 MB, 4 bones, 5 slots, 0 mesh (rotate/scale/alpha dust & glow). |
| **B** | `CivicCenter/Level1/Nha Chinh lv1_SkeletonData.asset` | 1.03 | `2552x528` | 298 | 143 | `animation` | 0/0/0 | Keep as Spine (Building) — Animated city building (smoke/water/characters/gears). Cap atlas to 1024. |
| **A** | `CivicCenter/Trees/Lv2/Front/Cay - Font_SkeletonData.asset` | 0.76 | `1440x1440` | 182 | 12 | `animation` | 0/0/0 | High-value CPU! Needs JSON/C# + static PNG — 43-182 bones & 14-55 meshes ONLY for gentle tree sway. Loaded via `BuildingConfig.json` -> `BuildingSlotController`. |
| **B** | `Luckyloot Chamber/Luckyloot Chamber_SkeletonData.asset` | 0.70 | `1116x1116` | 31 | 40 | `animation` | 0/0/0 | Keep as Spine (Building) — Animated city building (smoke/water/characters/gears). Cap atlas to 1024. |
| **C** | `Refined Workshop/Refined Workshop_SkeletonData.asset` | 0.65 | `1004x1004` | 191 | 61 | `animation` | 0/0/0 | Artist sign-off (Roguelike props) — Stylized animated map props (`Campfire-anim` is 3.31 MB 2824x2824 — cap atlas to 1024 or convert to ParticleSystem). |
| **B** | `Overgeared BlackSmith/Overgeared BlackSmith_SkeletonData.asset` | 0.60 | `844x844` | 74 | 60 | `animation` | 0/0/0 | Keep as Spine (Building) — Animated city building (smoke/water/characters/gears). Cap atlas to 1024. |
| **B** | `MAGUS SANCTUARY/MAGUS SANCTUARY_SkeletonData.asset` | 0.53 | `1088x1088` | 5 | 19 | `animation` | 0/0/0 | Keep as Spine (Building) — Animated city building (smoke/water/characters/gears). Cap atlas to 1024. |
| **B** | `Sacrificial Altar/Sacrificial Altar_SkeletonData.asset` | 0.52 | `844x844` | 115 | 41 | `animation` | 0/0/0 | Keep as Spine (Building) — Animated city building (smoke/water/characters/gears). Cap atlas to 1024. |
| **B** | `BangThongBaoSuKien/BangSuKien_SkeletonData.asset` | 0.50 | `1472x304` | 23 | 65 | `animation` | 0/0/1 | Keep as Spine (Building) — Animated city building (smoke/water/characters/gears). Cap atlas to 1024. |
| **B** | `GOLD MINE/GOLD MINE_SkeletonData.asset` | 0.49 | `1072x1072` | 69 | 46 | `animation` | 0/0/1 | Keep as Spine (Building) — Animated city building (smoke/water/characters/gears). Cap atlas to 1024. |
| **B** | `Arena of Glory/Arena of Glory_SkeletonData.asset` | 0.41 | `816x816` | 71 | 28 | `animation` | 0/0/0 | Keep as Spine (Building) — Animated city building (smoke/water/characters/gears). Cap atlas to 1024. |
| **B** | `ARTWORK CONSTRUCTION/ARTWORK CONSTRUCTION_SkeletonData.asset` | 0.40 | `800x800` | 62 | 62 | `animation` | 0/0/0 | Keep as Spine (Building) — Animated city building (smoke/water/characters/gears). Cap atlas to 1024. |
| **A** | `CivicCenter/Trees/Lv2/Back/Cay - Back_SkeletonData.asset` | 0.38 | `972x972` | 43 | 9 | `animation` | 0/0/0 | High-value CPU! Needs JSON/C# + static PNG — 43-182 bones & 14-55 meshes ONLY for gentle tree sway. Loaded via `BuildingConfig.json` -> `BuildingSlotController`. |
| **B** | `Market/market_SkeletonData.asset` | 0.38 | `716x716` | 120 | 61 | `animation` | 0/0/0 | Keep as Spine (Building) — Animated city building (smoke/water/characters/gears). Cap atlas to 1024. |
| **B** | `Fallen Sacramento/Fallen Sacramento_SkeletonData.asset` | 0.34 | `772x508` | 6 | 26 | `animation` | 0/0/0 | Keep as Spine (Building) — Animated city building (smoke/water/characters/gears). Cap atlas to 1024. |
| **B** | `MoNgoc/MoNgoc_SkeletonData.asset` | 0.31 | `652x652` | bin | 49 | - | 0/0/0 | Keep as Spine (Building) — Animated city building (smoke/water/characters/gears). Cap atlas to 1024. |
| **B** | `Coal Mine/Coal Mine_SkeletonData.asset` | 0.31 | `620x620` | 65 | 55 | `animation` | 0/0/0 | Keep as Spine (Building) — Animated city building (smoke/water/characters/gears). Cap atlas to 1024. |
| **B** | `Steel Manufacture/Steel Manufacture_SkeletonData.asset` | 0.27 | `1148x1148` | 77 | 67 | `animation` | 0/0/0 | Keep as Spine (Building) — Animated city building (smoke/water/characters/gears). Cap atlas to 1024. |
| **B** | `XuongGo/XuongGo_SkeletonData.asset` | 0.24 | `636x636` | 204 | 39 | `animation` | 0/0/0 | Keep as Spine (Building) — Animated city building (smoke/water/characters/gears). Cap atlas to 1024. |
| **B** | `MoDa/MoDa_SkeletonData.asset` | 0.24 | `620x620` | 76 | 30 | `animation` | 0/0/0 | Keep as Spine (Building) — Animated city building (smoke/water/characters/gears). Cap atlas to 1024. |
| **B** | `TraiHuanLuyen/TraiHuanLuyen_SkeletonData.asset` | 0.18 | `480x480` | 96 | 18 | `animation` | 0/0/1 | Keep as Spine (Building) — Animated city building (smoke/water/characters/gears). Cap atlas to 1024. |
| **A** | `CivicCenter/Trees/Lv1/Font/Cay - Font_SkeletonData.asset` | 0.16 | `508x508` | 364 | 28 | `animation` | 0/0/0 | High-value CPU! Needs JSON/C# + static PNG — 43-182 bones & 14-55 meshes ONLY for gentle tree sway. Loaded via `BuildingConfig.json` -> `BuildingSlotController`. |
| **A** | `CivicCenter/Trees/Lv1/Back/Cay - Back_SkeletonData.asset` | 0.09 | `368x368` | 120 | 19 | `animation` | 0/0/0 | High-value CPU! Needs JSON/C# + static PNG — 43-182 bones & 14-55 meshes ONLY for gentle tree sway. Loaded via `BuildingConfig.json` -> `BuildingSlotController`. |
| **A** | `Common/Gear/BanhRang_SkeletonData.asset` | 0.01 | `108x108` | 3 | 2 | `animation` | 0/1/3 | Safe (Auto-replaced in BuildingTooltip) — 3 bones, 2 slots, 0 mesh; pure Z-rotate (-90/+45 deg/s). `BuildingTooltip.gearIcon` only calls `.SetActive()`. |
| **A** | `Common/LevelUpArrow/Nang cap_SkeletonData.asset` | 0.01 | `108x184` | 2 | 1 | `animation` | 0/0/2 | Safe (Auto-replaced in HeroDesk & HeroSlotItem) — 2 bones, 1 slot, 0 mesh; pure Y-bob. `HeroDesk.cs` calls `.SetActive()` + `Common.SetSortingLayer()` (supports SpriteRenderer). |
| **A** | `Common/Chuong/Chuong_SkeletonData.asset` | 0.01 | `172x112` | 5 | 3 | `animation` | 0/0/1 | Needs tiny C# tweak (BuildingTooltip.cs:43) — 5 bones, 3 slots, 0 mesh; bell swing. `BuildingTooltip.cs:43` calls `TryGetComponent<SkeletonAnimation>` for `sortingOrder`. |
| **A** | `Common/Effect Re Bai_SkeletonData.asset` | 0.00 | `440x440` | 11 | 1 | `Back`, `Font` | 3/1/2 | Needs C# refactor (SelectedSlotHighLight.cs) — 11 bones, 1 region (440x440), 0 mesh; alpha fade glow. Typed `SkeletonAnimation backFx/baseFx/frontFx`. |

### 4.4. `Assets/Spines/Tutorial/` (3 SkeletonData)

| Class | SkeletonData | Linked PNG MB | Atlas Dims | Bones | Regions | Anims | Usage (BS/SC/PF) | Recommendation / C# Verification |
|---|---|---:|---|---:|---:|---|---|---|
| **B** | `Goblin Shaman/Goblin Shaman_SkeletonData.asset` | 1.51 | `1928x1928` | 85 | 41 | `Buon Ba`, `DanhTrong`, `HaoHung` (+3) | 0/0/0 | Keep as Spine (Tutorial NPC) — Expressive character animation (`Goblin Shaman` has multi-emotion anims; `GreenGuy` animated guide). |
| **B** | `GreenGuy/ong da xanh_SkeletonData.asset` | 0.58 | `796x1036` | 42 | 23 | `animation` | 0/0/0 | Keep as Spine (Tutorial NPC) — Expressive character animation (`Goblin Shaman` has multi-emotion anims; `GreenGuy` animated guide). |
| **A** | `NoteQuest_SkeletonData.asset` | 0.01 | `368x124` | 3 | 3 | `animation` | 0/0/0 | Safe (Auto-replaced in BaseScene & Notifier) — 3 bones, 3 slots, 0 mesh; scale/alpha pulse only. `BattlePass/Prediction/QuestButtonNotify` only call `.SetActive()`. |

### 4.5. `Assets/Spines/Game/` (5 SkeletonData)

| Class | SkeletonData | Linked PNG MB | Atlas Dims | Bones | Regions | Anims | Usage (BS/SC/PF) | Recommendation / C# Verification |
|---|---|---:|---|---:|---:|---|---|---|
| **C** | `Rank Win/Board Victory_SkeletonData.asset` | 2.24 | `3000x3000` | 8 | 9 | `dung im`, `xuat hien` | 0/0/2 | Artist sign-off (Rank board banner) — 7-11 bones only, 0 mesh, **2800-3000px atlases (2.24+1.96 MB)**. Consider Sprite + DOTween reveal. |
| **B** | `Defeat - Mobile/atlas/Defeat_SkeletonData.asset` | 2.00 | `1928x1928` | 179 | 20 | `animation` | 0/0/2 | Keep as Spine (Victory/Defeat) — Complex end-of-battle banners & Victory dragon animation (116-179 bones). Cap atlas to 2048. |
| **C** | `Rank Lose/Lose_SkeletonData.asset` | 1.96 | `2800x2800` | 7 | 8 | `idle`, `show` | 0/0/2 | Artist sign-off (Rank board banner) — 7-11 bones only, 0 mesh, **2800-3000px atlases (2.24+1.96 MB)**. Consider Sprite + DOTween reveal. |
| **B** | `Victory - Mobile/atlas/Victory_SkeletonData.asset` | 1.61 | `1928x1928` | 116 | 21 | `animation` | 0/0/2 | Keep as Spine (Victory/Defeat) — Complex end-of-battle banners & Victory dragon animation (116-179 bones). Cap atlas to 2048. |
| **B** | `Victory - Mobile/Rong Mobile/Victory_SkeletonData.asset` | 0.16 | `536x536` | 17 | 24 | `animation` | 0/0/2 | Keep as Spine (Victory/Defeat) — Complex end-of-battle banners & Victory dragon animation (116-179 bones). Cap atlas to 2048. |

### 4.6. `Assets/Spines/Campaign/` (5 SkeletonData)

| Class | SkeletonData | Linked PNG MB | Atlas Dims | Bones | Regions | Anims | Usage (BS/SC/PF) | Recommendation / C# Verification |
|---|---|---:|---|---:|---:|---|---|---|
| **C** | `Map/Evil/Castle - Evil_SkeletonData.asset` | 0.12 | `540x540` | 4 | 37 | `idle`, `Normal` | 0/0/0 | Artist sign-off (Campaign map props) — Small 0.04-0.12 MB map landmarks; `idle`/`normal` state toggles. |
| **C** | `Map/Heaven/Castle - Heaven_SkeletonData.asset` | 0.10 | `764x208` | 13 | 35 | `idle`, `normal` | 0/0/0 | Artist sign-off (Campaign map props) — Small 0.04-0.12 MB map landmarks; `idle`/`normal` state toggles. |
| **C** | `Map/People/Castle - People_SkeletonData.asset` | 0.06 | `480x192` | 59 | 28 | `idle`, `Normal` | 0/0/0 | Artist sign-off (Campaign map props) — Small 0.04-0.12 MB map landmarks; `idle`/`normal` state toggles. |
| **C** | `Map/coi xoay gio/coi xay gio_SkeletonData.asset` | 0.04 | `272x268` | 41 | 7 | `idle`, `normal` | 0/0/0 | Artist sign-off (Campaign map props) — Small 0.04-0.12 MB map landmarks; `idle`/`normal` state toggles. |
| **C** | `Map/Dia nguc/dia nguc_SkeletonData.asset` | 0.04 | `232x244` | 7 | 8 | `idle`, `normal` | 0/0/0 | Artist sign-off (Campaign map props) — Small 0.04-0.12 MB map landmarks; `idle`/`normal` state toggles. |

### 4.7. `Assets/Spines/Egg/` (3 SkeletonData)

| Class | SkeletonData | Linked PNG MB | Atlas Dims | Bones | Regions | Anims | Usage (BS/SC/PF) | Recommendation / C# Verification |
|---|---|---:|---|---:|---:|---|---|---|
| **C** | `Egg_SkeletonData.asset` | 12.33 | `4028x4028, 3796x3796, 4088x4088, 3012x3012, 3236x3236` | 17 | 69 | `gacha`, `idle` | 0/0/1 | Artist sign-off (gacha showcase) — High-impact gacha egg crack/hatch VFX (`12.33 MB` duplicated across 3 folders!). Deduplicate + cap atlas to 1024-2048. |
| **C** | `EggBiAnCrack/EggBiAn_SkeletonData.asset` | 4.67 | `3912x3912, 1504x1504` | 16 | 12 | `gacha`, `idle` | 0/0/1 | Artist sign-off (gacha showcase) — High-impact gacha egg crack/hatch VFX (`12.33 MB` duplicated across 3 folders!). Deduplicate + cap atlas to 1024-2048. |
| **C** | `EggBianHatch/EggBiAn_SkeletonData.asset` | 3.68 | `3804x3804` | 15 | 11 | `animation` | 0/0/1 | Artist sign-off (gacha showcase) — High-impact gacha egg crack/hatch VFX (`12.33 MB` duplicated across 3 folders!). Deduplicate + cap atlas to 1024-2048. |

### 4.8. `Assets/Spines/NPC/` (5 SkeletonData)

| Class | SkeletonData | Linked PNG MB | Atlas Dims | Bones | Regions | Anims | Usage (BS/SC/PF) | Recommendation / C# Verification |
|---|---|---:|---|---:|---:|---|---|---|
| **C** | `ChuNongDan2/dan lang old_SkeletonData.asset` | 0.00 | `84x32` | 21 | 11 | `animation` | 4/1/0 | CPU optimization candidate (36x in BaseScene) — Tiny PNG (0.02 MB total) but **36 live `SkeletonAnimation` instances** (18-21 bones each) driven by `NPCWalkController.cs`. Reduce count or bake flipbook. |
| **C** | `ChuNongDan/dan lang old chubby_SkeletonData.asset` | 0.00 | `64x44` | 21 | 10 | `animation` | 8/1/0 | CPU optimization candidate (36x in BaseScene) — Tiny PNG (0.02 MB total) but **36 live `SkeletonAnimation` instances** (18-21 bones each) driven by `NPCWalkController.cs`. Reduce count or bake flipbook. |
| **C** | `CoNongDan2/DanLang 3_SkeletonData.asset` | 0.00 | `28x112` | 19 | 8 | `animation` | 4/1/0 | CPU optimization candidate (36x in BaseScene) — Tiny PNG (0.02 MB total) but **36 live `SkeletonAnimation` instances** (18-21 bones each) driven by `NPCWalkController.cs`. Reduce count or bake flipbook. |
| **C** | `AnhNongDan/DanLang_SkeletonData.asset` | 0.00 | `52x48` | 18 | 8 | `animation` | 12/1/0 | CPU optimization candidate (36x in BaseScene) — Tiny PNG (0.02 MB total) but **36 live `SkeletonAnimation` instances** (18-21 bones each) driven by `NPCWalkController.cs`. Reduce count or bake flipbook. |
| **C** | `CoNongDan/DanLang 2_SkeletonData.asset` | 0.00 | `48x48` | 18 | 11 | `animation` | 8/1/0 | CPU optimization candidate (36x in BaseScene) — Tiny PNG (0.02 MB total) but **36 live `SkeletonAnimation` instances** (18-21 bones each) driven by `NPCWalkController.cs`. Reduce count or bake flipbook. |

### 4.9. `Assets/Spines/Roguelike/` (11 SkeletonData)

| Class | SkeletonData | Linked PNG MB | Atlas Dims | Bones | Regions | Anims | Usage (BS/SC/PF) | Recommendation / C# Verification |
|---|---|---:|---|---:|---:|---|---|---|
| **B** | `Shop-inside/ShopRoguelike_SkeletonData.asset` | 12.56 | `4096x4096, 3848x3848, 3844x3844, 3848x3848` | 128 | 41 | `idle` | 0/0/2 | Keep as Spine (Shop/Traps) — Complex articulated scene (`ShopRoguelike` 128 bones; traps 57-161 bones). Cap atlas to 1024. |
| **B** | `Rouguelike/Rouguelike-effect_SkeletonData.asset` | 3.44 | `2132x2132` | 161 | 23 | `Bear Trap`, `Snake Trap`, `TayMay Trap` | 0/0/0 | Keep as Spine (Shop/Traps) — Complex articulated scene (`ShopRoguelike` 128 bones; traps 57-161 bones). Cap atlas to 1024. |
| **C** | `campfire/Campfire-anim_SkeletonData.asset` | 3.31 | `2824x2824` | 11 | 53 | `animation` | 0/0/0 | Artist sign-off (Roguelike props) — Stylized animated map props (`Campfire-anim` is 3.31 MB 2824x2824 — cap atlas to 1024 or convert to ParticleSystem). |
| **B** | `Icon Trap/Rouguelike-effect_SkeletonData.asset` | 2.56 | `1740x1740` | 57 | 9 | `Bubble`, `Ghost` | 0/0/0 | Keep as Spine (Shop/Traps) — Complex articulated scene (`ShopRoguelike` 128 bones; traps 57-161 bones). Cap atlas to 1024. |
| **C** | `ruong vang/Ruong Vang_SkeletonData.asset` | 1.04 | `2084x2084` | 17 | 23 | `Coffer-idle`, `Coffer-open` | 0/0/1 | Artist sign-off (reward chest) — Chest open/front-back layers (`Ruong1..6`, `Ruong Vang`, `RuongDong`). Keep or replace with DOTween/Animator sequence. |
| **C** | `Shop-inside/RemoveRune_SkeletonData.asset` | 0.33 | `872x872` | 4 | 5 | `idle` | 0/0/2 | Artist sign-off (Roguelike props) — Stylized animated map props (`Campfire-anim` is 3.31 MB 2824x2824 — cap atlas to 1024 or convert to ParticleSystem). |
| **A** | `Lamp/Rougelike-Lamp_SkeletonData.asset` | 0.15 | `680x680` | 21 | 4 | `animation` | 0/0/1 | Candidate (ambient lamp glow) — 0.15 MB lantern glow -> Sprite + `SimpleSpriteMotion` alpha pulse. |
| **C** | `Shop/Shop_SkeletonData.asset` | 0.07 | `296x296` | 23 | 4 | `animation` | 0/0/0 | Artist sign-off (Roguelike props) — Stylized animated map props (`Campfire-anim` is 3.31 MB 2824x2824 — cap atlas to 1024 or convert to ParticleSystem). |
| **C** | `Gate/Gate-open_SkeletonData.asset` | 0.05 | `320x320` | 11 | 2 | `animation` | 0/0/1 | Artist sign-off (Roguelike props) — Stylized animated map props (`Campfire-anim` is 3.31 MB 2824x2824 — cap atlas to 1024 or convert to ParticleSystem). |
| **C** | `Gate-lock/Gate - lock_SkeletonData.asset` | 0.05 | `364x364` | 33 | 10 | `animation` | 0/0/1 | Artist sign-off (Roguelike props) — Stylized animated map props (`Campfire-anim` is 3.31 MB 2824x2824 — cap atlas to 1024 or convert to ParticleSystem). |
| **A** | `Box/box_SkeletonData.asset` | 0.04 | `256x256` | 7 | 4 | `animation` | 0/0/0 | Candidate (simple prop wobble) — 0.04 MB, 7 bones, 0 mesh, unused by scene/prefab (0 refs). |

### 4.10. `Assets/Spines/SpawnableObjects/` (7 SkeletonData)

| Class | SkeletonData | Linked PNG MB | Atlas Dims | Bones | Regions | Anims | Usage (BS/SC/PF) | Recommendation / C# Verification |
|---|---|---:|---|---:|---:|---|---|---|
| **B** | `Trident/Trident_SkeletonData.asset` | 1.18 | `1736x1736` | 37 | 4 | `idle`, `transform` | 0/0/2 | Keep as Spine (Combat Summon) — Interactive board summons (`idle`/`attack`/`damage`/`transform`). |
| **B** | `Voodoo Doll/Bup be ma_SkeletonData.asset` | 0.92 | `1736x1736` | 80 | 40 | `bien mat`, `idle`, `xuat hien` | 0/0/1 | Keep as Spine (Combat Summon) — Interactive board summons (`idle`/`attack`/`damage`/`transform`). |
| **B** | `Deva/Deva Statue_SkeletonData.asset` | 0.55 | `1144x1144` | 15 | 11 | `animation` | 0/0/1 | Keep as Spine (Combat Summon) — Interactive board summons (`idle`/`attack`/`damage`/`transform`). |
| **B** | `TerrainBot/Terrain Bot_SkeletonData.asset` | 0.48 | `1472x536` | 27 | 52 | `idle` | 0/0/1 | Keep as Spine (Combat Summon) — Interactive board summons (`idle`/`attack`/`damage`/`transform`). |
| **B** | `Dark Effigy/atlas/Dark Effigy_SkeletonData.asset` | 0.26 | `704x608` | 10 | 6 | `damage`, `idle` | 0/0/1 | Keep as Spine (Combat Summon) — Interactive board summons (`idle`/`attack`/`damage`/`transform`). |
| **B** | `Watchtower/WatchTower_SkeletonData.asset` | 0.10 | `412x412` | 30 | 67 | `attack`, `idle` | 0/0/1 | Keep as Spine (Combat Summon) — Interactive board summons (`idle`/`attack`/`damage`/`transform`). |
| **B** | `Hell Fetish/HellFetish_SkeletonData.asset` | 0.07 | `312x312` | 17 | 8 | `animation` | 0/0/1 | Keep as Spine (Combat Summon) — Interactive board summons (`idle`/`attack`/`damage`/`transform`). |

### 4.11. `Assets/Spines/Spirits/` (4 SkeletonData)

| Class | SkeletonData | Linked PNG MB | Atlas Dims | Bones | Regions | Anims | Usage (BS/SC/PF) | Recommendation / C# Verification |
|---|---|---:|---|---:|---:|---|---|---|
| **B** | `Phoenix/Phoenix_SkeletonData.asset` | 0.17 | `400x400` | 119 | 34 | `attack`, `idle` | 0/0/1 | Keep as Spine (Spirit) — Battle spirit companion with `attack`/`idle` animations. |
| **B** | `Golem/Golem_SkeletonData.asset` | 0.12 | `652x156` | 17 | 25 | `attack`, `idle` | 0/0/1 | Keep as Spine (Spirit) — Battle spirit companion with `attack`/`idle` animations. |
| **B** | `Shiva/Shiva_SkeletonData.asset` | 0.07 | `276x276` | 38 | 19 | `attack`, `idle` | 0/0/1 | Keep as Spine (Spirit) — Battle spirit companion with `attack`/`idle` animations. |
| **B** | `Windy Tales/Windy Tales_SkeletonData.asset` | 0.07 | `240x240` | 81 | 26 | `attack`, `idle` | 0/0/1 | Keep as Spine (Spirit) — Battle spirit companion with `attack`/`idle` animations. |

### 4.12. `Assets/Spines/CharacterV2/` (57 SkeletonData)

| Class | SkeletonData | Linked PNG MB | Atlas Dims | Bones | Regions | Anims | Usage (BS/SC/PF) | Recommendation / C# Verification |
|---|---|---:|---|---:|---:|---|---|---|
| **B** | `Cursed Warlock/Cursed Warlock_SkeletonData.asset` | 3.10 | `2584x2584` | 101 | 79 | `attack`, `attack2`, `attack3` (+2) | 0/0/0 | Keep as Spine (Hero) — Playable character rig with multi-state combat animations. Apply TextureImporter maxTextureSize cap (2048 p1 / 1024 p2+). |
| **B** | `U-78/Mushroom Vagabond_SkeletonData.asset` | 2.69 | `1940x1940` | 55 | 28 | `attack`, `attack3`, `damage` (+1) | 0/0/0 | Keep as Spine (Hero) — Playable character rig with multi-state combat animations. Apply TextureImporter maxTextureSize cap (2048 p1 / 1024 p2+). |
| **B** | `U-90/Terra Guardian_SkeletonData.asset` | 2.60 | `1804x1804` | 163 | 53 | `attack`, `attack1`, `damage` (+1) | 0/0/0 | Keep as Spine (Hero) — Playable character rig with multi-state combat animations. Apply TextureImporter maxTextureSize cap (2048 p1 / 1024 p2+). |
| **B** | `Burning Striker/Burning Striker_SkeletonData.asset` | 2.54 | `1724x1724` | 55 | 90 | `attack`, `attack2`, `attack3` (+2) | 0/0/0 | Keep as Spine (Hero) — Playable character rig with multi-state combat animations. Apply TextureImporter maxTextureSize cap (2048 p1 / 1024 p2+). |
| **B** | `Orc Necromancer/Orc Necromancer_SkeletonData.asset` | 2.50 | `2612x2612` | 138 | 62 | `attack`, `attack2`, `attack3` (+2) | 0/0/0 | Keep as Spine (Hero) — Playable character rig with multi-state combat animations. Apply TextureImporter maxTextureSize cap (2048 p1 / 1024 p2+). |
| **B** | `Griffin Defender/Griffin Defender_SkeletonData.asset` | 2.31 | `1796x1796` | 156 | 30 | `attack`, `attack2`, `attack3` (+2) | 0/1/0 | Keep as Spine (Hero) — Playable character rig with multi-state combat animations. Apply TextureImporter maxTextureSize cap (2048 p1 / 1024 p2+). |
| **B** | `Rampage Executioner/Rampage Executioner_SkeletonData.asset` | 1.69 | `1404x1404` | 75 | 44 | `attack1`, `attack2`, `attack3` (+2) | 0/0/0 | Keep as Spine (Hero) — Playable character rig with multi-state combat animations. Apply TextureImporter maxTextureSize cap (2048 p1 / 1024 p2+). |
| **B** | `Tornado Capturer/Tornado Capturer_SkeletonData.asset` | 1.68 | `1792x1792` | 95 | 53 | `attack`, `attack2`, `attack3` (+3) | 0/0/0 | Keep as Spine (Hero) — Playable character rig with multi-state combat animations. Apply TextureImporter maxTextureSize cap (2048 p1 / 1024 p2+). |
| **B** | `Nightblade Hunter/Nightblade Hunter_SkeletonData.asset` | 1.61 | `1316x1316` | 391 | 42 | `attack`, `attack2`, `attack3` (+2) | 0/0/0 | Keep as Spine (Hero) — Playable character rig with multi-state combat animations. Apply TextureImporter maxTextureSize cap (2048 p1 / 1024 p2+). |
| **B** | `Big Wolf/Armored Werewolf_SkeletonData.asset` | 1.53 | `1196x1196` | 104 | 37 | `attack`, `attack2`, `attack3` (+3) | 0/0/0 | Keep as Spine (Hero) — Playable character rig with multi-state combat animations. Apply TextureImporter maxTextureSize cap (2048 p1 / 1024 p2+). |
| **B** | `U-72/Eldur’S Servant_SkeletonData.asset` | 1.42 | `2674x1049` | 91 | 47 | `attack`, `attack2`, `buff` (+2) | 0/0/0 | Keep as Spine (Hero) — Playable character rig with multi-state combat animations. Apply TextureImporter maxTextureSize cap (2048 p1 / 1024 p2+). |
| **B** | `Forest Archer/Forest Archer_SkeletonData.asset` | 1.37 | `1208x1208` | 145 | 63 | `attack`, `attack2`, `attack3` (+2) | 0/0/0 | Keep as Spine (Hero) — Playable character rig with multi-state combat animations. Apply TextureImporter maxTextureSize cap (2048 p1 / 1024 p2+). |
| **B** | `Werepolar Bear/Werepolar Bear_SkeletonData.asset` | 1.05 | `972x972` | 85 | 28 | `attack`, `attack2`, `attack3` (+2) | 0/0/0 | Keep as Spine (Hero) — Playable character rig with multi-state combat animations. Apply TextureImporter maxTextureSize cap (2048 p1 / 1024 p2+). |
| **B** | `Corrupted Flaming Knight/Corrupted Flaming Knight_SkeletonData.asset` | 0.92 | `1140x1140` | 177 | 34 | `attack`, `attack1`, `attack2` (+2) | 0/0/0 | Keep as Spine (Hero) — Playable character rig with multi-state combat animations. Apply TextureImporter maxTextureSize cap (2048 p1 / 1024 p2+). |
| **B** | `U-89/Phalanx Vessel_SkeletonData.asset` | 0.90 | `4076x255` | 35 | 42 | `attack`, `attack2`, `attack3` (+2) | 0/0/0 | Keep as Spine (Hero) — Playable character rig with multi-state combat animations. Apply TextureImporter maxTextureSize cap (2048 p1 / 1024 p2+). |
| **B** | `Vanguard Centaur/Vanguard Centaur_SkeletonData.asset` | 0.90 | `1184x1184` | 54 | 32 | `attack`, `attack2`, `attack3` (+3) | 0/0/0 | Keep as Spine (Hero) — Playable character rig with multi-state combat animations. Apply TextureImporter maxTextureSize cap (2048 p1 / 1024 p2+). |
| **B** | `Dwarven Warrior/Dwarven Warrior_SkeletonData.asset` | 0.83 | `1012x1012` | 19 | 23 | `attack`, `attack2`, `attack3` (+2) | 0/0/0 | Keep as Spine (Hero) — Playable character rig with multi-state combat animations. Apply TextureImporter maxTextureSize cap (2048 p1 / 1024 p2+). |
| **B** | `U-79/Nightfall Ranger_SkeletonData.asset` | 0.81 | `988x2056` | 96 | 50 | `attack`, `attack2`, `damage` (+1) | 0/0/0 | Keep as Spine (Hero) — Playable character rig with multi-state combat animations. Apply TextureImporter maxTextureSize cap (2048 p1 / 1024 p2+). |
| **B** | `U-87/Permafrost Wyvern_SkeletonData.asset` | 0.80 | `1532x560` | 24 | 20 | `attack`, `attack2`, `attack3` (+2) | 0/0/0 | Keep as Spine (Hero) — Playable character rig with multi-state combat animations. Apply TextureImporter maxTextureSize cap (2048 p1 / 1024 p2+). |
| **B** | `Swamp Marionette/Swamp Marionette_SkeletonData.asset` | 0.77 | `1340x1340` | 190 | 87 | `attack`, `attack2`, `attack3` (+2) | 0/0/0 | Keep as Spine (Hero) — Playable character rig with multi-state combat animations. Apply TextureImporter maxTextureSize cap (2048 p1 / 1024 p2+). |
| **B** | `U-75/Swamp Marionette_SkeletonData.asset` | 0.77 | `1340x1340` | 190 | 87 | `attack`, `attack3`, `damage` (+1) | 0/0/0 | Keep as Spine (Hero) — Playable character rig with multi-state combat animations. Apply TextureImporter maxTextureSize cap (2048 p1 / 1024 p2+). |
| **B** | `Bloody Vestal/Bloody Vestal_SkeletonData.asset` | 0.75 | `1240x1240` | 88 | 23 | `attack`, `attack1`, `attack2` (+3) | 0/0/0 | Keep as Spine (Hero) — Playable character rig with multi-state combat animations. Apply TextureImporter maxTextureSize cap (2048 p1 / 1024 p2+). |
| **B** | `U-71/Holy Flaming Knight_SkeletonData.asset` | 0.61 | `1273x556` | 63 | 36 | `attack`, `attack2`, `buff` (+2) | 0/0/0 | Keep as Spine (Hero) — Playable character rig with multi-state combat animations. Apply TextureImporter maxTextureSize cap (2048 p1 / 1024 p2+). |
| **B** | `U-73/Darkflame Ancestor_SkeletonData.asset` | 0.60 | `956x956` | 72 | 20 | `attack`, `attack3`, `damage` (+1) | 0/0/0 | Keep as Spine (Hero) — Playable character rig with multi-state combat animations. Apply TextureImporter maxTextureSize cap (2048 p1 / 1024 p2+). |
| **B** | `Elven High Mage/Elven High Mage_SkeletonData.asset` | 0.58 | `1052x1052` | 127 | 22 | `attack`, `attack2`, `attack3` (+2) | 0/0/0 | Keep as Spine (Hero) — Playable character rig with multi-state combat animations. Apply TextureImporter maxTextureSize cap (2048 p1 / 1024 p2+). |
| **B** | `Forge Master/Forge Master_SkeletonData.asset` | 0.58 | `696x696` | 30 | 31 | `attack1`, `attack2`, `attack3` (+2) | 0/0/0 | Keep as Spine (Hero) — Playable character rig with multi-state combat animations. Apply TextureImporter maxTextureSize cap (2048 p1 / 1024 p2+). |
| **B** | `U-91/Aqua Guardian_SkeletonData.asset` | 0.51 | `912x912` | 84 | 42 | `attack`, `attack1`, `attack3` (+2) | 0/0/0 | Keep as Spine (Hero) — Playable character rig with multi-state combat animations. Apply TextureImporter maxTextureSize cap (2048 p1 / 1024 p2+). |
| **B** | `Troops/Sol Deity/atlas/Sol Deity_SkeletonData.asset` | 0.44 | `1044x1044` | 4 | 6 | `idle` | 0/0/0 | Keep as Spine (Hero) — Playable character rig with multi-state combat animations. Apply TextureImporter maxTextureSize cap (2048 p1 / 1024 p2+). |
| **B** | `Troops/Yam Deity/atlas/Yam Deity_SkeletonData.asset` | 0.42 | `1056x1056` | 4 | 9 | `animation`, `idle` | 0/0/0 | Keep as Spine (Hero) — Playable character rig with multi-state combat animations. Apply TextureImporter maxTextureSize cap (2048 p1 / 1024 p2+). |
| **B** | `U-82/Imperial Priest_SkeletonData.asset` | 0.39 | `748x748` | 81 | 37 | `attack`, `attack2`, `damage` (+1) | 0/0/0 | Keep as Spine (Hero) — Playable character rig with multi-state combat animations. Apply TextureImporter maxTextureSize cap (2048 p1 / 1024 p2+). |
| **B** | `U-77/Dingdong Outsider_SkeletonData.asset` | 0.37 | `708x708` | 111 | 29 | `attack`, `attack3`, `damage` (+1) | 0/0/0 | Keep as Spine (Hero) — Playable character rig with multi-state combat animations. Apply TextureImporter maxTextureSize cap (2048 p1 / 1024 p2+). |
| **B** | `Troops/Shu Deity/atlas/Shu_SkeletonData.asset` | 0.37 | `900x900` | 33 | 15 | `idle`, `damage`, `attack` | 0/0/0 | Keep as Spine (Hero) — Playable character rig with multi-state combat animations. Apply TextureImporter maxTextureSize cap (2048 p1 / 1024 p2+). |
| **B** | `U-88/Ancient Guardian_SkeletonData.asset` | 0.35 | `1540x308` | 136 | 20 | `attack`, `attack1`, `damage` (+1) | 0/0/0 | Keep as Spine (Hero) — Playable character rig with multi-state combat animations. Apply TextureImporter maxTextureSize cap (2048 p1 / 1024 p2+). |
| **B** | `Fairy Frog/Fairy Frog_SkeletonData.asset` | 0.35 | `672x672` | 76 | 40 | `attack`, `attack2`, `attack3` (+2) | 0/0/0 | Keep as Spine (Hero) — Playable character rig with multi-state combat animations. Apply TextureImporter maxTextureSize cap (2048 p1 / 1024 p2+). |
| **B** | `U-80/Fairy Frog_SkeletonData.asset` | 0.35 | `672x672` | 76 | 40 | `attack`, `attack3`, `damage` (+1) | 0/0/0 | Keep as Spine (Hero) — Playable character rig with multi-state combat animations. Apply TextureImporter maxTextureSize cap (2048 p1 / 1024 p2+). |
| **B** | `U-84/Phantom Horsemen-1-Recovered_SkeletonData.asset` | 0.34 | `776x776` | 57 | 29 | `attack`, `attack3`, `damage` (+1) | 0/0/0 | Keep as Spine (Hero) — Playable character rig with multi-state combat animations. Apply TextureImporter maxTextureSize cap (2048 p1 / 1024 p2+). |
| **B** | `U-74/Aquatoid Chaperon_SkeletonData.asset` | 0.33 | `808x808` | 45 | 15 | `attack`, `attack3`, `damage` (+1) | 0/0/0 | Keep as Spine (Hero) — Playable character rig with multi-state combat animations. Apply TextureImporter maxTextureSize cap (2048 p1 / 1024 p2+). |
| **B** | `Elden Graces/Elden Graces_SkeletonData.asset` | 0.32 | `940x940` | 31 | 21 | `attack`, `attack1`, `attack2` (+3) | 0/0/0 | Keep as Spine (Hero) — Playable character rig with multi-state combat animations. Apply TextureImporter maxTextureSize cap (2048 p1 / 1024 p2+). |
| **B** | `U-83/Orc Chieftain_SkeletonData.asset` | 0.32 | `588x588` | 98 | 36 | `attack`, `attack2`, `damage` (+1) | 0/0/0 | Keep as Spine (Hero) — Playable character rig with multi-state combat animations. Apply TextureImporter maxTextureSize cap (2048 p1 / 1024 p2+). |
| **B** | `Troops/Shu Deity/atlas/Shu Deity_SkeletonData.asset` | 0.32 | `660x660` | 4 | 2 | `idle` | 0/0/0 | Keep as Spine (Hero) — Playable character rig with multi-state combat animations. Apply TextureImporter maxTextureSize cap (2048 p1 / 1024 p2+). |
| **B** | `Woodland Prophet/Woodland Prophet_SkeletonData.asset` | 0.31 | `736x736` | 51 | 13 | `attack`, `attack2`, `attack3` (+4) | 0/0/0 | Keep as Spine (Hero) — Playable character rig with multi-state combat animations. Apply TextureImporter maxTextureSize cap (2048 p1 / 1024 p2+). |
| **B** | `Troops/Undine/atlas/Undine_SkeletonData.asset` | 0.30 | `236x2390` | 104 | 45 | `attack`, `damage`, `idle` | 0/0/0 | Keep as Spine (Hero) — Playable character rig with multi-state combat animations. Apply TextureImporter maxTextureSize cap (2048 p1 / 1024 p2+). |
| **B** | `Troops/Sol Deity/atlas/Sol_SkeletonData.asset` | 0.30 | `860x860` | 18 | 8 | `idle`, `damage`, `attack` | 0/0/0 | Keep as Spine (Hero) — Playable character rig with multi-state combat animations. Apply TextureImporter maxTextureSize cap (2048 p1 / 1024 p2+). |
| **B** | `Troops/Pan Deity/atlas/Pan_SkeletonData.asset` | 0.29 | `852x852` | 26 | 11 | `damage`, `idle` | 0/0/0 | Keep as Spine (Hero) — Playable character rig with multi-state combat animations. Apply TextureImporter maxTextureSize cap (2048 p1 / 1024 p2+). |
| **B** | `U-76/Missy Melody_SkeletonData.asset` | 0.28 | `672x672` | 128 | 30 | `attack`, `attack2`, `attack3` (+3) | 0/0/0 | Keep as Spine (Hero) — Playable character rig with multi-state combat animations. Apply TextureImporter maxTextureSize cap (2048 p1 / 1024 p2+). |
| **B** | `Troops/Pan Deity/atlas/Pan Deity_SkeletonData.asset` | 0.26 | `732x732` | 4 | 2 | `idle` | 0/0/0 | Keep as Spine (Hero) — Playable character rig with multi-state combat animations. Apply TextureImporter maxTextureSize cap (2048 p1 / 1024 p2+). |
| **B** | `U-70/Inferno Skydrake_SkeletonData.asset` | 0.25 | `668x668` | 125 | 35 | `attack`, `attack3`, `damage` (+1) | 0/0/0 | Keep as Spine (Hero) — Playable character rig with multi-state combat animations. Apply TextureImporter maxTextureSize cap (2048 p1 / 1024 p2+). |
| **B** | `U-86/Dwarven Markman_SkeletonData.asset` | 0.20 | `556x556` | 108 | 25 | `attack`, `attack2`, `attack3` (+2) | 0/0/0 | Keep as Spine (Hero) — Playable character rig with multi-state combat animations. Apply TextureImporter maxTextureSize cap (2048 p1 / 1024 p2+). |
| **B** | `Troops/Yam Deity/atlas/Yam_SkeletonData.asset` | 0.19 | `776x776` | 44 | 7 | `idle`, `damage` | 0/0/0 | Keep as Spine (Hero) — Playable character rig with multi-state combat animations. Apply TextureImporter maxTextureSize cap (2048 p1 / 1024 p2+). |
| **B** | `Squirrel Fencer/Squirrel Fencer_SkeletonData.asset` | 0.19 | `1100x256` | 63 | 25 | `attack`, `attack1`, `damage` (+1) | 0/0/0 | Keep as Spine (Hero) — Playable character rig with multi-state combat animations. Apply TextureImporter maxTextureSize cap (2048 p1 / 1024 p2+). |
| **B** | `Goblin Shaman/Goblin Shaman_SkeletonData.asset` | 0.17 | `468x468` | 70 | 25 | `attack`, `attack1`, `attack2` (+3) | 0/0/0 | Keep as Spine (Hero) — Playable character rig with multi-state combat animations. Apply TextureImporter maxTextureSize cap (2048 p1 / 1024 p2+). |
| **B** | `U-81/Lazuli Pilgrim_SkeletonData.asset` | 0.16 | `536x536` | 193 | 15 | `attack`, `attack1`, `attack2` (+2) | 0/0/0 | Keep as Spine (Hero) — Playable character rig with multi-state combat animations. Apply TextureImporter maxTextureSize cap (2048 p1 / 1024 p2+). |
| **B** | `Woodland Prophet/Ball_SkeletonData.asset` | 0.13 | `480x480` | 13 | 2 | `1 ball heal`, `1 idle`, `2 ball heal` (+5) | 0/0/3 | Keep as Spine (Hero) — Playable character rig with multi-state combat animations. Apply TextureImporter maxTextureSize cap (2048 p1 / 1024 p2+). |
| **B** | `Troops/Wind/TinhLinhGio_SkeletonData.asset` | 0.09 | `400x400` | 3 | 6 | `damage`, `idle`, `in` (+1) | 0/0/0 | Keep as Spine (Hero) — Playable character rig with multi-state combat animations. Apply TextureImporter maxTextureSize cap (2048 p1 / 1024 p2+). |
| **B** | `Troops/Water/TinhLinhNuoc_SkeletonData.asset` | 0.09 | `392x392` | 3 | 9 | `damage`, `idle`, `in` (+1) | 0/0/0 | Keep as Spine (Hero) — Playable character rig with multi-state combat animations. Apply TextureImporter maxTextureSize cap (2048 p1 / 1024 p2+). |
| **B** | `Troops/Earth/TinhLinhDat_SkeletonData.asset` | 0.08 | `432x432` | 3 | 6 | `damage`, `idle`, `in` (+1) | 0/0/0 | Keep as Spine (Hero) — Playable character rig with multi-state combat animations. Apply TextureImporter maxTextureSize cap (2048 p1 / 1024 p2+). |
| **B** | `Troops/Fire/TinhLinhLua_SkeletonData.asset` | 0.07 | `368x368` | 3 | 6 | `damage`, `idle`, `in` (+1) | 0/0/0 | Keep as Spine (Hero) — Playable character rig with multi-state combat animations. Apply TextureImporter maxTextureSize cap (2048 p1 / 1024 p2+). |

### 4.13. `Assets/Spines/Enemy/` (60 SkeletonData)

| Class | SkeletonData | Linked PNG MB | Atlas Dims | Bones | Regions | Anims | Usage (BS/SC/PF) | Recommendation / C# Verification |
|---|---|---:|---|---:|---:|---|---|---|
| **B** | `Treant Guardian/Treant Guardian_SkeletonData.asset` | 1.39 | `1232x1232` | 22 | 14 | `attack`, `damage`, `idle` | 0/0/0 | Keep as Spine (Enemy) — Enemy combat rig. Apply TextureImporter maxTextureSize=1024. |
| **B** | `Winged Outrider/Winged Outrider_SkeletonData.asset` | 1.22 | `1608x1608` | 41 | 19 | `attack`, `damage`, `idle` | 0/0/0 | Keep as Spine (Enemy) — Enemy combat rig. Apply TextureImporter maxTextureSize=1024. |
| **B** | `Wanderer/Wanderer_SkeletonData.asset` | 1.12 | `1700x1700` | 53 | 28 | `attack`, `damage`, `idle` | 0/0/0 | Keep as Spine (Enemy) — Enemy combat rig. Apply TextureImporter maxTextureSize=1024. |
| **B** | `Phantom Blade/Phantom Blade_SkeletonData.asset` | 1.09 | `1120x1120` | 40 | 15 | `attack`, `damage`, `idle` | 0/0/0 | Keep as Spine (Enemy) — Enemy combat rig. Apply TextureImporter maxTextureSize=1024. |
| **B** | `Hedgehog/Whirlwind Djin_SkeletonData.asset` | 0.95 | `908x908` | 89 | 67 | `attack`, `damage`, `idle` | 0/0/0 | Keep as Spine (Enemy) — Enemy combat rig. Apply TextureImporter maxTextureSize=1024. |
| **B** | `Undead Soldier/Undead Soldier_SkeletonData.asset` | 0.72 | `1184x1184` | 37 | 32 | `attack`, `damage`, `idle` | 0/0/0 | Keep as Spine (Enemy) — Enemy combat rig. Apply TextureImporter maxTextureSize=1024. |
| **B** | `Undead Soldier/xuong_SkeletonData.asset` | 0.72 | `1184x1184` | 37 | 32 | `attack`, `damage`, `idle` | 0/0/0 | Keep as Spine (Enemy) — Enemy combat rig. Apply TextureImporter maxTextureSize=1024. |
| **B** | `Earthsmasher/Earthsmasher_SkeletonData.asset` | 0.70 | `2072x2072` | 43 | 35 | `attack`, `damage`, `idle` | 0/0/0 | Keep as Spine (Enemy) — Enemy combat rig. Apply TextureImporter maxTextureSize=1024. |
| **B** | `Grave Digger/Grave Digger_SkeletonData.asset` | 0.60 | `884x884` | 60 | 24 | `attack`, `damage`, `idle` | 0/0/0 | Keep as Spine (Enemy) — Enemy combat rig. Apply TextureImporter maxTextureSize=1024. |
| **B** | `Storming Banshee/Storming Banshee_SkeletonData.asset` | 0.51 | `1412x1412` | 44 | 22 | `attack`, `damage`, `idle` | 0/0/0 | Keep as Spine (Enemy) — Enemy combat rig. Apply TextureImporter maxTextureSize=1024. |
| **B** | `Deep-Sea Sentinel/Deep-Sea Sentinel_SkeletonData.asset` | 0.47 | `864x864` | 32 | 17 | `attack`, `damage`, `idle` | 0/0/0 | Keep as Spine (Enemy) — Enemy combat rig. Apply TextureImporter maxTextureSize=1024. |
| **B** | `Fire Unicorn/Fire Unicorn_SkeletonData.asset` | 0.46 | `840x840` | 37 | 34 | `attack`, `damage`, `idle` | 0/0/0 | Keep as Spine (Enemy) — Enemy combat rig. Apply TextureImporter maxTextureSize=1024. |
| **B** | `Frozen Owlbear/Frozen Owlbear_SkeletonData.asset` | 0.44 | `1020x1020` | 28 | 12 | `attack`, `damage`, `idle` | 0/0/0 | Keep as Spine (Enemy) — Enemy combat rig. Apply TextureImporter maxTextureSize=1024. |
| **B** | `quai hai san/Quái hải sản_SkeletonData.asset` | 0.43 | `720x720` | 34 | 19 | `attack`, `damage`, `idle` | 0/0/0 | Keep as Spine (Enemy) — Enemy combat rig. Apply TextureImporter maxTextureSize=1024. |
| **B** | `Frost Wildboar/Frost Wildboar_SkeletonData.asset` | 0.42 | `648x648` | 33 | 10 | `attack`, `damage`, `idle` | 0/0/0 | Keep as Spine (Enemy) — Enemy combat rig. Apply TextureImporter maxTextureSize=1024. |
| **B** | `The Claymore/The Claymore_SkeletonData.asset` | 0.42 | `804x804` | 147 | 45 | `attack`, `damage`, `idle` | 0/0/0 | Keep as Spine (Enemy) — Enemy combat rig. Apply TextureImporter maxTextureSize=1024. |
| **B** | `Melting Cyclops/Melting Cyclops_SkeletonData.asset` | 0.40 | `748x748` | 41 | 107 | `attack`, `damage`, `idle` | 0/0/0 | Keep as Spine (Enemy) — Enemy combat rig. Apply TextureImporter maxTextureSize=1024. |
| **B** | `Blazing Salamander/Blazing Salamander_SkeletonData.asset` | 0.39 | `764x764` | 66 | 54 | `attack`, `damage`, `idle` | 0/0/0 | Keep as Spine (Enemy) — Enemy combat rig. Apply TextureImporter maxTextureSize=1024. |
| **B** | `Magma Golem/Magma Golem_SkeletonData.asset` | 0.39 | `676x676` | 25 | 24 | `attack`, `damage`, `idle` | 0/0/0 | Keep as Spine (Enemy) — Enemy combat rig. Apply TextureImporter maxTextureSize=1024. |
| **B** | `Elder Titan/Elder Titan_SkeletonData.asset` | 0.38 | `684x684` | 62 | 26 | `attack`, `damage`, `idle` | 0/0/0 | Keep as Spine (Enemy) — Enemy combat rig. Apply TextureImporter maxTextureSize=1024. |
| **B** | `Plague Wraith/Plague Wraith_SkeletonData.asset` | 0.35 | `688x688` | 104 | 26 | `attack`, `damage`, `idle` | 0/0/0 | Keep as Spine (Enemy) — Enemy combat rig. Apply TextureImporter maxTextureSize=1024. |
| **B** | `Warden Merfolk/Warden Merfolk_SkeletonData.asset` | 0.34 | `780x780` | 120 | 29 | `attack`, `damage`, `idle` | 0/0/0 | Keep as Spine (Enemy) — Enemy combat rig. Apply TextureImporter maxTextureSize=1024. |
| **B** | `Soul Eater/Soul Eater_SkeletonData.asset` | 0.33 | `700x700` | 49 | 25 | `attack`, `damage`, `idle` | 0/0/0 | Keep as Spine (Enemy) — Enemy combat rig. Apply TextureImporter maxTextureSize=1024. |
| **B** | `Spring Leshy/Spring Leshy_SkeletonData.asset` | 0.32 | `868x868` | 61 | 20 | `attack`, `damage`, `idle` | 0/0/0 | Keep as Spine (Enemy) — Enemy combat rig. Apply TextureImporter maxTextureSize=1024. |
| **B** | `Chemara/Chimera_SkeletonData.asset` | 0.31 | `648x648` | 86 | 35 | `attack`, `damage`, `idle` | 0/0/0 | Keep as Spine (Enemy) — Enemy combat rig. Apply TextureImporter maxTextureSize=1024. |
| **B** | `Jungle Mammoth/Jungle Mammoth_SkeletonData.asset` | 0.30 | `640x640` | 84 | 13 | `attack`, `damage`, `idle` | 0/0/0 | Keep as Spine (Enemy) — Enemy combat rig. Apply TextureImporter maxTextureSize=1024. |
| **B** | `Morass Widow/Morass Widow_SkeletonData.asset` | 0.29 | `632x632` | 265 | 16 | `attack`, `damage`, `idle` | 0/0/0 | Keep as Spine (Enemy) — Enemy combat rig. Apply TextureImporter maxTextureSize=1024. |
| **B** | `Sau bang/ICE WORM_SkeletonData.asset` | 0.29 | `716x716` | 25 | 29 | `attack`, `damage`, `idle` | 0/0/0 | Keep as Spine (Enemy) — Enemy combat rig. Apply TextureImporter maxTextureSize=1024. |
| **B** | `Rotten Leshy/Rotten Leshy_SkeletonData.asset` | 0.29 | `652x652` | 94 | 26 | `attack`, `damage`, `idle` | 0/0/0 | Keep as Spine (Enemy) — Enemy combat rig. Apply TextureImporter maxTextureSize=1024. |
| **B** | `Wicked Deacon/Wicked Deacon_SkeletonData.asset` | 0.28 | `616x616` | 54 | 14 | `attack`, `damage`, `idle` | 0/0/0 | Keep as Spine (Enemy) — Enemy combat rig. Apply TextureImporter maxTextureSize=1024. |
| **B** | `Winking Frog/Winking Frog_SkeletonData.asset` | 0.27 | `656x656` | 134 | 18 | `attack`, `damage`, `idle` | 0/0/0 | Keep as Spine (Enemy) — Enemy combat rig. Apply TextureImporter maxTextureSize=1024. |
| **B** | `Khi/Monkey_SkeletonData.asset` | 0.27 | `672x672` | 40 | 22 | `attack`, `damage`, `idle` | 0/0/0 | Keep as Spine (Enemy) — Enemy combat rig. Apply TextureImporter maxTextureSize=1024. |
| **B** | `Hybrid Golem/Hybrid Golem_SkeletonData.asset` | 0.26 | `548x548` | 26 | 11 | `attack`, `damage`, `idle` | 0/0/0 | Keep as Spine (Enemy) — Enemy combat rig. Apply TextureImporter maxTextureSize=1024. |
| **B** | `Bloodless Devourer/Bone Demon_SkeletonData.asset` | 0.25 | `640x640` | 69 | 33 | `attack`, `damage`, `idle` | 0/0/0 | Keep as Spine (Enemy) — Enemy combat rig. Apply TextureImporter maxTextureSize=1024. |
| **B** | `Tree turtle/Tree turtle_SkeletonData.asset` | 0.25 | `592x592` | 60 | 15 | `attack`, `damage`, `idle` | 0/0/1 | Keep as Spine (Enemy) — Enemy combat rig. Apply TextureImporter maxTextureSize=1024. |
| **B** | `Slime/Slime_SkeletonData.asset` | 0.25 | `876x876` | 79 | 12 | `attack`, `damage`, `idle` | 0/0/0 | Keep as Spine (Enemy) — Enemy combat rig. Apply TextureImporter maxTextureSize=1024. |
| **B** | `Twin Headed Serpent/Twin Headed Serpent_SkeletonData.asset` | 0.24 | `620x620` | 117 | 14 | `attack`, `attack2`, `buff` (+2) | 0/0/0 | Keep as Spine (Enemy) — Enemy combat rig. Apply TextureImporter maxTextureSize=1024. |
| **B** | `Southern Meteoroid/Southern Meteoroid_SkeletonData.asset` | 0.24 | `768x768` | 49 | 26 | `attack`, `damage`, `idle` | 0/0/0 | Keep as Spine (Enemy) — Enemy combat rig. Apply TextureImporter maxTextureSize=1024. |
| **B** | `Jailer Harpy/Jailer Harpy_SkeletonData.asset` | 0.24 | `516x516` | 106 | 32 | `attack`, `attack2`, `damage` (+1) | 0/0/0 | Keep as Spine (Enemy) — Enemy combat rig. Apply TextureImporter maxTextureSize=1024. |
| **B** | `Treasure Living/Treasure Living_SkeletonData.asset` | 0.22 | `564x564` | 45 | 13 | `attack`, `damage`, `idle` | 0/0/0 | Keep as Spine (Enemy) — Enemy combat rig. Apply TextureImporter maxTextureSize=1024. |
| **B** | `GLITTER ANTGUARD/GLITTER ANTGUARD_SkeletonData.asset` | 0.22 | `632x632` | 44 | 24 | `attack`, `damage`, `idle` | 0/0/0 | Keep as Spine (Enemy) — Enemy combat rig. Apply TextureImporter maxTextureSize=1024. |
| **B** | `Water Unicorn/Water Unicorn_SkeletonData.asset` | 0.22 | `556x556` | 83 | 18 | `attack`, `Damage`, `idle` | 0/0/0 | Keep as Spine (Enemy) — Enemy combat rig. Apply TextureImporter maxTextureSize=1024. |
| **B** | `Undead Archer/Undead Archer_SkeletonData.asset` | 0.21 | `568x568` | 79 | 29 | `attack`, `damage`, `idle` | 0/0/0 | Keep as Spine (Enemy) — Enemy combat rig. Apply TextureImporter maxTextureSize=1024. |
| **B** | `Wisdom Bringer/Wisdom Bringer_SkeletonData.asset` | 0.21 | `528x528` | 43 | 18 | `attack`, `damage`, `idle` | 0/0/0 | Keep as Spine (Enemy) — Enemy combat rig. Apply TextureImporter maxTextureSize=1024. |
| **B** | `INFESTED TOTEM/INFESTED TOTEM_SkeletonData.asset` | 0.20 | `588x588` | 49 | 10 | `attack`, `damage`, `idle` | 0/0/0 | Keep as Spine (Enemy) — Enemy combat rig. Apply TextureImporter maxTextureSize=1024. |
| **B** | `Brutal Witness/Brutal Witness_SkeletonData.asset` | 0.20 | `556x556` | 259 | 14 | `attack`, `damage`, `idle` | 0/0/0 | Keep as Spine (Enemy) — Enemy combat rig. Apply TextureImporter maxTextureSize=1024. |
| **B** | `Morbid Spider/Morbid Spider_SkeletonData.asset` | 0.20 | `528x528` | 48 | 33 | `attack`, `damage`, `idle` | 0/0/0 | Keep as Spine (Enemy) — Enemy combat rig. Apply TextureImporter maxTextureSize=1024. |
| **B** | `Eastern Sylvan/Eastern Sylvan_SkeletonData.asset` | 0.20 | `528x528` | 33 | 14 | `attack`, `damage`, `idle` | 0/0/0 | Keep as Spine (Enemy) — Enemy combat rig. Apply TextureImporter maxTextureSize=1024. |
| **B** | `Assasin Goblin/Assassin Goblin_SkeletonData.asset` | 0.17 | `596x596` | 59 | 13 | `attack`, `damage`, `idle` | 0/0/0 | Keep as Spine (Enemy) — Enemy combat rig. Apply TextureImporter maxTextureSize=1024. |
| **B** | `Unicorn/Unicorn_SkeletonData.asset` | 0.16 | `476x476` | 43 | 11 | `attack`, `damage`, `idle` | 0/0/0 | Keep as Spine (Enemy) — Enemy combat rig. Apply TextureImporter maxTextureSize=1024. |
| **B** | `fire slime/IGNIS SLIME_SkeletonData.asset` | 0.15 | `480x480` | 70 | 15 | `attack`, `damage`, `idle` | 0/0/0 | Keep as Spine (Enemy) — Enemy combat rig. Apply TextureImporter maxTextureSize=1024. |
| **B** | `Icetail Stinger/ICETAIL STINGER_SkeletonData.asset` | 0.15 | `468x468` | 56 | 11 | `attack`, `damage`, `idle` | 0/0/0 | Keep as Spine (Enemy) — Enemy combat rig. Apply TextureImporter maxTextureSize=1024. |
| **B** | `Grunt Chocobo/Grunt_Chocobo_SkeletonData.asset` | 0.15 | `472x472` | 45 | 16 | `attack`, `damage`, `idle` | 0/0/0 | Keep as Spine (Enemy) — Enemy combat rig. Apply TextureImporter maxTextureSize=1024. |
| **B** | `Crystal Gargoyle/Crystal Gargoyle_SkeletonData.asset` | 0.14 | `404x404` | 52 | 19 | `attack`, `damage`, `idle` | 0/0/0 | Keep as Spine (Enemy) — Enemy combat rig. Apply TextureImporter maxTextureSize=1024. |
| **B** | `Hunger Hyenas/Hunger Hyenas_SkeletonData.asset` | 0.13 | `528x528` | 100 | 15 | `attack`, `damage`, `idle` | 0/0/0 | Keep as Spine (Enemy) — Enemy combat rig. Apply TextureImporter maxTextureSize=1024. |
| **B** | `Bao To/Whirlwind Djin_SkeletonData.asset` | 0.12 | `404x404` | 89 | 14 | `attack`, `damage`, `idle` | 0/0/0 | Keep as Spine (Enemy) — Enemy combat rig. Apply TextureImporter maxTextureSize=1024. |
| **B** | `aqua slime/Grunt_Slime nuoc_SkeletonData.asset` | 0.09 | `380x380` | 26 | 6 | `attack`, `damage`, `idle` | 0/0/0 | Keep as Spine (Enemy) — Enemy combat rig. Apply TextureImporter maxTextureSize=1024. |
| **B** | `aer slime/Grunt Slime Cay_SkeletonData.asset` | 0.08 | `512x512` | 19 | 5 | `attack`, `damage`, `idle` | 0/0/0 | Keep as Spine (Enemy) — Enemy combat rig. Apply TextureImporter maxTextureSize=1024. |
| **B** | `terra slime/Slime Sat_SkeletonData.asset` | 0.08 | `512x512` | 22 | 5 | `attack`, `damage`, `idle` | 0/0/0 | Keep as Spine (Enemy) — Enemy combat rig. Apply TextureImporter maxTextureSize=1024. |
| **B** | `Grunt Spore/Grunt_Spore_SkeletonData.asset` | 0.05 | `268x268` | 29 | 7 | `attack`, `damage`, `idle` | 0/0/0 | Keep as Spine (Enemy) — Enemy combat rig. Apply TextureImporter maxTextureSize=1024. |

---

## 5. Additional `SkeletonDataAsset` Files Outside `Assets/Spines/` (41 assets)

| Class | Asset Path | Linked PNG MB | Atlas Dims | Usage (BS/SC/PF) | Notes |
|---|---|---:|---|---|---|
| **C** | `Assets/Libraries/NhanThanh93/Spine Egg/Egg_SkeletonData.asset` | 12.33 | `4028x4028, 3796x3796, 4088x4088, 3012x3012, 3236x3236` | 0/0/0 | Artist sign-off (gacha showcase) — High-impact gacha egg crack/hatch VFX (`12.33 MB` duplicated across 3 folders!). Deduplicate + cap atlas to 1024-2048. |
| **C** | `Assets/Prefabs/Eggs/EggBiAn/Egg_SkeletonData.asset` | 12.33 | `4028x4028, 3796x3796, 4088x4088, 3012x3012, 3236x3236` | 0/0/1 | Artist sign-off (gacha showcase) — High-impact gacha egg crack/hatch VFX (`12.33 MB` duplicated across 3 folders!). Deduplicate + cap atlas to 1024-2048. |
| **C** | `Assets/Libraries/NhanThanh93/Spine Card/GhepCard_SkeletonData.asset` | 9.32 | `4020x4020, 1652x1652` | 0/0/2 | Artist sign-off (9.32 MB card merge VFX) — Large Spine outside `Assets/Spines/` — cap atlas or simplify. |
| **B** | `Assets/Libraries/Hieu/Rune Effects/UC-64/Soul Extract_SkeletonData.asset` | 5.30 | `2808x2808` | 0/0/1 | Keep as Spine — Complex/skill/combat animation or external library VFX. |
| **B** | `Assets/Libraries/Hieu/Rune Effects/UC-71/Urgency_SkeletonData.asset` | 4.22 | `2348x2348` | 0/0/1 | Keep as Spine — Complex/skill/combat animation or external library VFX. |
| **B** | `Assets/Libraries/Hieu/Rune Effects/UC-73/Knighthood_SkeletonData.asset` | 3.62 | `2612x2612` | 0/0/1 | Keep as Spine — Complex/skill/combat animation or external library VFX. |
| **B** | `Assets/Libraries/Hieu/Rune Effects/UC-74/Rockskin_SkeletonData.asset` | 3.09 | `2472x2472` | 0/0/1 | Keep as Spine — Complex/skill/combat animation or external library VFX. |
| **C** | `Assets/Libraries/NhanThanh93/Logo Egg/Logo Egg_SkeletonData.asset` | 2.54 | `3164x3164` | 0/0/4 | Artist sign-off (gacha showcase) — High-impact gacha egg crack/hatch VFX (`12.33 MB` duplicated across 3 folders!). Deduplicate + cap atlas to 1024-2048. |
| **B** | `Assets/Libraries/Hieu/Rune Effects/UC-68/Venom Leaf_SkeletonData.asset` | 2.31 | `2616x2616` | 0/0/1 | Keep as Spine — Complex/skill/combat animation or external library VFX. |
| **B** | `Assets/Libraries/Hieu/Rune Effects/UC-69/Ferocity_SkeletonData.asset` | 1.79 | `2084x2084` | 0/0/1 | Keep as Spine — Complex/skill/combat animation or external library VFX. |
| **B** | `Assets/Libraries/Hieu/Rune Effects/wasteland/Wasteland_SkeletonData.asset` | 1.42 | `2244x2244` | 0/0/1 | Keep as Spine — Complex/skill/combat animation or external library VFX. |
| **A** | `Assets/Libraries/NhanThanh93/Spine Card/Glow/BaiGlow_SkeletonData.asset` | 1.16 | `1924x1924` | 0/0/2 | Candidate (card glow) — 1.16 MB card glow behind `MysteriousCardReward*.prefab` -> Sprite + `SimpleSpriteMotion` pulse/alpha. |
| **C** | `Assets/Effect VFX/t_chest_closed/RuongDong.asset` | 1.02 | `844x2052` | 0/1/2 | Artist sign-off (reward chest) — Chest open/front-back layers (`Ruong1..6`, `Ruong Vang`, `RuongDong`). Keep or replace with DOTween/Animator sequence. |
| **B** | `Assets/Libraries/Hieu/Rune Effects/totem fire/totem lua_SkeletonData.asset` | 0.90 | `1768x1768` | 0/0/1 | Keep as Spine — Complex/skill/combat animation or external library VFX. |
| **B** | `Assets/Libraries/Hieu/Rune Effects/UC-65/Injecttion_SkeletonData.asset` | 0.86 | `1580x1580` | 0/0/1 | Keep as Spine — Complex/skill/combat animation or external library VFX. |
| **B** | `Assets/Images/Arena/Xuat (1)/EffectButtonClaim/button fx_SkeletonData.asset` | 0.83 | `177x3614` | 0/0/1 | Keep as Spine — Complex/skill/combat animation or external library VFX. |
| **B** | `Assets/Libraries/Hieu/Rune Effects/HC-71/Spine HC-71/Black Iron_SkeletonData.asset` | 0.81 | `1552x1552` | 0/0/1 | Keep as Spine — Complex/skill/combat animation or external library VFX. |
| **B** | `Assets/Libraries/Hieu/Rune Effects/totem dat/VirginIdol_SkeletonData.asset` | 0.65 | `1332x1332` | 0/0/1 | Keep as Spine — Complex/skill/combat animation or external library VFX. |
| **B** | `Assets/Libraries/Hieu/Rune Effects/HC-73/Spine/Bear Trap_SkeletonData.asset` | 0.63 | `1312x1312` | 0/0/1 | Keep as Spine — Complex/skill/combat animation or external library VFX. |
| **B** | `Assets/Images/Arena/Xuat (1)/PopupReward/Popup_SkeletonData.asset` | 0.58 | `1284x700` | 0/0/1 | Keep as Spine — Complex/skill/combat animation or external library VFX. |
| **B** | `Assets/RuneSeeker/Skill Rune/Nam Dam/Nam Dam_SkeletonData.asset` | 0.55 | `1684x1400` | 0/0/1 | Keep as Spine — Complex/skill/combat animation or external library VFX. |
| **B** | `Assets/Libraries/Hieu/Rune Effects/HC-68/Spine/Water Mine_SkeletonData.asset` | 0.50 | `1228x1228` | 0/0/1 | Keep as Spine — Complex/skill/combat animation or external library VFX. |
| **B** | `Assets/Libraries/Hieu/Rune Effects/Quick Draw/Quick Draw_SkeletonData.asset` | 0.47 | `634x3256` | 0/0/1 | Keep as Spine — Complex/skill/combat animation or external library VFX. |
| **B** | `Assets/Libraries/Hieu/Rune Effects/UC-72/Holy work_SkeletonData.asset` | 0.39 | `448x1412` | 0/0/1 | Keep as Spine — Complex/skill/combat animation or external library VFX. |
| **B** | `Assets/RuneSeeker/Ultimate Text/Ultimate_SkeletonData.asset` | 0.29 | `644x579` | 0/0/1 | Keep as Spine — Complex/skill/combat animation or external library VFX. |
| **B** | `Assets/Effect VFX/t_lock/Block_SkeletonData.asset` | 0.21 | `1592x144` | 3/2/2 | Keep (interactive unlock VFX) — `GameFeature.cs` plays `'idle'` and `'break'` on 3 BaseScene buttons. |
| **C** | `Assets/Libraries/NhanThanh93/Logo Egg/LogoEggBiAn_SkeletonData.asset` | 0.21 | `1836x1836` | 0/0/1 | Artist sign-off (gacha showcase) — High-impact gacha egg crack/hatch VFX (`12.33 MB` duplicated across 3 folders!). Deduplicate + cap atlas to 1024-2048. |
| **B** | `Assets/Libraries/Hieu/Rune Effects/UC-62/Flash cut_SkeletonData.asset` | 0.20 | `900x544` | 0/0/1 | Keep as Spine — Complex/skill/combat animation or external library VFX. |
| **B** | `Assets/Libraries/Hieu/Rune Effects/Pinchshot/Pinchshot_SkeletonData.asset` | 0.14 | `308x556` | 0/0/1 | Keep as Spine — Complex/skill/combat animation or external library VFX. |
| **B** | `Assets/Libraries/Hieu/Rune Effects/Slience/Slience_SkeletonData.asset` | 0.14 | `536x308` | 0/0/1 | Keep as Spine — Complex/skill/combat animation or external library VFX. |
| **B** | `Assets/Libraries/Hieu/Rune Effects/Lone Wolf/Lone Wolf_SkeletonData.asset` | 0.13 | `544x320` | 0/0/1 | Keep as Spine — Complex/skill/combat animation or external library VFX. |
| **B** | `Assets/Libraries/Hieu/Rune Effects/Hyperaware/Hyperaware_SkeletonData.asset` | 0.12 | `540x308` | 0/0/1 | Keep as Spine — Complex/skill/combat animation or external library VFX. |
| **B** | `Assets/Libraries/Hieu/Rune Effects/UC-63/Blade break_SkeletonData.asset` | 0.11 | `800x176` | 0/0/1 | Keep as Spine — Complex/skill/combat animation or external library VFX. |
| **B** | `Assets/Libraries/Hieu/Rune Effects/Power Rob/Power Rob_SkeletonData.asset` | 0.10 | `456x308` | 0/0/1 | Keep as Spine — Complex/skill/combat animation or external library VFX. |
| **B** | `Assets/Libraries/Hieu/Rune Effects/UC-76/Cover_SkeletonData.asset` | 0.06 | `584x208` | 0/0/0 | Keep as Spine — Complex/skill/combat animation or external library VFX. |
| **B** | `Assets/Libraries/Hieu/Rune Effects/UC-67/Fountain_SkeletonData.asset` | 0.05 | `304x164` | 0/0/1 | Keep as Spine — Complex/skill/combat animation or external library VFX. |
| **B** | `Assets/Libraries/Hieu/Rune Effects/UC-66/Titan touch_SkeletonData.asset` | 0.04 | `224x156` | 0/0/1 | Keep as Spine — Complex/skill/combat animation or external library VFX. |
| **B** | `Assets/Libraries/Hieu/Rune Effects/Old Sifu/Old Sifu_SkeletonData.asset` | 0.02 | `180x116` | 0/0/1 | Keep as Spine — Complex/skill/combat animation or external library VFX. |
| **A** | `Assets/Animation Spine/Effect UI/NoteReward/NoteReward_SkeletonData.asset` | 0.01 | `352x124` | 0/0/2 | Candidate (prefab audit needed) — 0.01 MB UI notification icon (`NoteReward.prefab`, `RewardNotifier.prefab`). |
| **A** | `Assets/Effect VFX/NoteQuest/NoteQuest_SkeletonData.asset` | 0.01 | `368x124` | 3/2/5 | Safe (Auto-replaced in BaseScene & Notifier) — 3 bones, 3 slots, 0 mesh; scale/alpha pulse only. `BattlePass/Prediction/QuestButtonNotify` only call `.SetActive()`. |
| **C** | `Assets/Prefabs/Eggs/Egg_SkeletonData.asset` | 0.00 | `-` | 0/0/0 | Artist sign-off (gacha showcase) — High-impact gacha egg crack/hatch VFX (`12.33 MB` duplicated across 3 folders!). Deduplicate + cap atlas to 1024-2048. |

---

## 6. Deliverables & Execution

- **Runtime script:** `Assets/Scripts/Common/Mono/Common/SimpleSpriteMotion.cs` (pure `UnityEngine` + `UnityEngine.UI.Graphic`, zero alloc per frame, no `HaremSeeker.Offline` ref).
- **Editor batch tool:** `Assets/Editor/Scripts/SimpleSpineReplacementTool.cs`
  - MenuItem: `Tools/HaremSeeker/Replace Wasteful Spines`
  - Batch method: `HaremSeeker.Editor.SimpleSpineReplacementTool.ReplaceWastefulSpinesBatch`
  - Report output: `Logs/QA/VERIFY-PULL/spine_replace_report.txt`
  - Extracted standalone sprites (un-premultiplied from PMA source sheets without touching source atlas PNGs): `Assets/Images/Common/ReplacedSpines/{NoteQuest_Icon,BanhRang_Gear1,BanhRang_Gear2,LevelUpArrow}.png`.
- **C# grep verification references checked before marking Class (A):**
  - `BattlePassButtonNotify.cs`, `PredictionButtonNotify.cs`, `QuestButtonNotify.cs` → `ExclamationIcon.SetActive(...)` only (SAFE).
  - `BuildingTooltip.cs` → `gearIcon.SetActive(...)` only (SAFE); `bellProductionCompletedIcon.TryGetComponent<SkeletonAnimation>` (SKIPPED).
  - `HeroDesk.cs` → `LevelUpNotificationIcon.SetActive(...)` + `Common.SetSortingLayer(..., "Modals", order)` which supports `SpriteRenderer` (SAFE).
  - `NPCWalkController.cs` → `GetComponent<SkeletonAnimation>()` + DOTween `anim.Skeleton.A` (SKIPPED).
  - `SelectedSlotHighLight.cs` → typed `SkeletonAnimation backFx/baseFx/frontFx` (SKIPPED).
  - `GameFeature.cs` → `Locker.TryGetComponent(out _lockerSkeletonAnimation)` (`idle`/`break`) (KEEP).
  - `CardDesk.cs` / `CardDeskNavigationIndicator.cs` → typed `SkeletonAnimation indicator_next/indicator_prev/indicator` (SKIPPED).
  - `Game02Drag.cs:269` → `unitCircle.circleLight.GetComponent<SkeletonAnimation>().unscaledTime = true` (SKIPPED).
  - `BuildingConfig.json` → `CivicCenter/Trees/*` dynamic Addressable URIs loaded by `BuildingSlotController.RenderBuildingSpine` (SKIPPED).
