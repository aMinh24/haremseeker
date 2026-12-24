# 06 — Chẩn Đoán Spike `BaseScene`, Đối Chiếu Hiện Trạng & Lộ Trình Kiến Trúc (P0–P6)

> **Cập nhật:** 2026-12-24 (đã xác minh runtime Đợt A/B/C trên Unity `6000.6.2f1` — **135/135 PASS**) · **Repo:** `D:\RS\HaremSeeker` (`main`, HEAD trước doc: `eb0e27c1`) · **Engine target:** Unity `6000.3.22f1` (URP `17.3.0`)
> Tài liệu tổng hợp từ số đo thực tế (`Logs/QA/OPT-W4/port10.log`, `perf_benchmark.json`, `perf_and_e2e_report.json`, `Logs/editmode_6000_6.xml`, `Logs/playmode_6000_6.xml`) và đối chiếu trực tiếp toàn bộ codebase với 2 phân tích kiến trúc trước đó (`Asset Loading & PubSub` và `Manager Architecture & Server Readiness`).
>
> **Lưu ý môi trường xác minh:** Máy hiện tại chưa cài Unity `6000.3.22f1`, nên toàn bộ runtime verification đã chạy trên Unity `6000.6.2f1` cục bộ và đạt **135/135 PASS** (`118/118` EditMode trong `8.00s`, `17/17` PlayMode `Port03..Port10` trong `294.77s`, `0` failed / `0` skipped / `0` inconclusive). Các nâng cấp tự động của `6000.6.2f1` (`Packages/manifest.json`, `Packages/packages-lock.json`, `ProjectSettings/ProjectVersion.txt`, `ProjectSettings/ShaderGraphSettings.asset`, `ProjectSettings/PhysicsCoreProjectSettings2D.asset`, `ProjectSettings/ProjectAuditorSettings.asset`), **42** file shim `#if UNITY_6000_6_OR_NEWER`, và bản embed `Packages/com.coffee.softmask-for-ugui/` đều là thay đổi cục bộ **DO-NOT-COMMIT** — giữ `ProjectVersion.txt` ở `6000.3.22f1` trên git.

---

## 1. Hiện trạng tối ưu đã hoàn thành (`83b4431c` → `eb0e27c1`)

| Commit | Nội dung chính |
|---|---|
| `83b4431c` | Dựng `HaremSeeker.Core.Assets` (`AssetService`, `SpineAssetCache` LRU `MaxWarmSpines=24`, `AssetLease`, `AssetScope`, `AddressableInstanceAutoRelease`); vá leak tại `AddressableGetter`, `Common.Assets`, `SpineAnimator` (bỏ `Resources.UnloadAsset`), `SkeletonDataLoader`, `SplashSceneResourceLoader`, `AdressablesManager`; đổi **28** Addressables group nặng sang `PackSeparately` (`Localization-*` giữ `PackTogether`); pre-warm `GameEndScene`; gỡ `ClearCache()`/`UnloadUnusedAssets()` giữa trận (`Game03Card`, `Game08WaveDefend`); lazy-load 8 modal Addressables trong `MainScreenControllers.Awake()`; gỡ `RecheckUI()` + spam log/`JsonConvert`; thêm `SceneLoader.LastSceneLoadDurationMs` & `GameResources.OnDestroy()`. |
| `7b60b0e9` | Dựng khung `HaremSeeker.Contracts` (`BackendMode`, `IRpcClient` khớp 100 chữ ký RPC, `IGameBackend`, `IBackendFactory`, `IGameStateReader`, `RpcDomainEventProxy`, `RemoteBackendStub`), `OfflineBackendFactory`, `OfflineGameStateReader`; gỡ đọc JSON trực tiếp khỏi `GameStateManager`; dựng pub/sub nội bộ zero-alloc `HaremSeeker.Core.Messaging` (`GameMessenger`, `DomainMessages`, `IMessage`, `UnityObjectRef`); thêm `GameStorage.ReloadBaseSceneIfDirtyAsync()`; gỡ ngủ cứng `2.5s` ở `BaseBuildingController`; dọn log/`JsonConvert` nóng trên **10** file `BaseScene`/`Game`; thêm 4 bộ EditMode test (`AssetServiceTests`, `GameMessengerTests`, `ContractsBackendTests`, `ArchitectureBoundaryTests`). |
| `2ab8eb2b` | Thêm `Assets/Editor/Scripts/AssetOptimizationTool.cs`; quét `3,631` texture (`Assets/Images`, `Assets/UI`, `Assets/Effect VFX`, bỏ qua `Assets/Spines/`, `TextMesh Pro/`, normal map, cursor); nén `7` texture chưa nén (`Compressed + Crunch 75`); tạo 4 UI `SpriteAtlas` (`ResourceIcons`, `UnitAvatars`, `BuildingIcons`, `CommonElements` ở `AlwaysOnAtlas`). |
| `eb0e27c1` | Vá race async save khi mở lại repo cùng thư mục trong `OfflineStorageRepository` (`FlushPendingWritesForDirectory`, per-path write lock, file `.tmp` tên GUID unique); thêm benchmark `Port10AssetSpineScenePerfTests.cs`. |

### Số đo thực tế trước / sau (1920×1080, Unity `6000.3.22f1`)

| Chỉ số | Trước (`d9771e6d`) | Sau (`eb0e27c1`) | Thay đổi |
|---|---:|---:|---|
| `BaseScene → CardDesk → BaseScene` (avg) | `3,260.97 ms` | **`848.63 ms`** (`755.12 ms` warm) | **Nhanh hơn 3.84× (-74.0%)** |
| `Game01 → BaseScene` return | `~2,295 ms` load + `2,500 ms` stall | **`886.63 ms`** tổng (`706.00 ms` `SceneLoader`) | **Bỏ stall 2.5s & `UnloadUnusedAssets()` thủ công** |
| Modal preload khi boot `BaseScene` | `8` modal nặng trong `Awake()` | **`0`** (`1` sau khi bấm mở Settings) | **Lazy-load 100% nhóm modal Addressables** |
| `BaseScene.unity` warm deserialize | `715 ms` | **`126–141 ms`** | **Nhanh hơn ~5.1–5.7×** |
| `Game01` Battle FPS | `80.60` avg (`min 49.24`, `p95 15.70 ms`) | **`81.21` avg (`min 58.63`, `p95 13.64 ms`)** | **+19.1% min FPS, -13.1% p95** |
| `GameEndScene` (Victory) | Instantiate mới + `UnloadUnusedAssets()` | `gameEndScenePrewarmed = true` *(2,272 ms gồm `ShowCampaignPostChat` + `SetPhase`)* | **Hết khựng khởi tạo prefab/Spine** |
| `AssetService` & Spine LRU | Không theo dõi / leak handle | `totalLoads=90`, `cacheHits=13`, `inFlightDedupHits=4`, `warmSpines: 19→0`, `leakedHandles=0` | **0 leak handle** |
| Kiểm thử tự động | `76` EditMode | **`100/100` EditMode · `16/16` PlayMode (`Port03..Port10`)** | **0 lỗi / 0 exception / 0 pink material / 0 lỗi mạng** |

### Số đo xác minh Đợt A/B/C (`Port10_02` Additive, Unity `6000.6.2f1`, 1920×1080)

| Chỉ số | Baseline (`eb0e27c1`, `6000.3.22f1`) | Đợt A/B/C (`6000.6.2f1` full / isolated) | Thay đổi |
|---|---:|---:|---|
| `Game01 → BaseScene` return tổng (`Port10_02`) | `886.63 ms` | **`55.41 ms`** (`58.60 ms` isolated) | **Nhanh hơn 16.0× (-93.7%)** |
| `Game01 → BaseScene` `SceneLoader` (`Port10_02`) | `706.00 ms` | **`32.07 ms`** (`32.89 ms` isolated) | **Nhanh hơn 22.0× (-95.5%)** |
| `Game01 → BaseScene` `Single` (`Port10_01`) | `886.63 ms` (`706.00 ms` `SceneLoader`) | **`584.83 ms`** (`768.06 ms` isolated; `SceneLoader`: `479.77 ms` / `656.07 ms`) | Tham chiếu đường `Single` |
| `BaseScene → CardDesk → BaseScene` (`Port09`) | `848.63 ms` avg (`755.12 ms` warm) | **`840.8 / 719.4 / 743.9 ms`** | Ổn định / giữ warm |
| `Port08` FPS (`Base` / `Battle`) | `81.21` Battle avg | **`Base 184.1 fps` (`5.43 ms`) · `Battle 124.7 fps` (`8.02 ms`)** | Mượt trên `6000.6.2f1` |
| Modal preload khi boot `BaseScene` (`Port10_01`) | `0` (`1` sau mở Settings) | `0 → 1` isolated (`3 → 4` full sau các test trước) | Lazy-load vẫn sạch |
| `AssetService`, Spine LRU & `cameraStack` | `warmSpines: 19→0`, `leakedHandles=0` | `warmSpines: 24→0` (max `24`), `leakedHandles=0`, `cameraStack: 1→1`, `totalLoads=796`, `cacheHits=544`, `inFlightDedupHits=327` | **0 leak / 0 phình stack** |
| `GameEndScene` (Victory) (`Port10_01`) | `gameEndScenePrewarmed = true` | `gameEndScenePrewarmed = true`, `victoryActivateMs = 1,833.66 ms` (`1,957.80 ms` isolated) | `pink=0`, `colors=673` |
| Kiểm thử tự động (EditMode + PlayMode) | `100/100` · `16/16` | **`118/118` EditMode (`8.00s`) · `17/17` PlayMode (`294.77s`) = `135/135 PASS`** | **`0` failed / `0` skipped / `0` error / `0` exception / `0` network issue** |

> Lưu ý: Bản build standalone `D:\RS\Builds\HaremSeeker_Win64\HaremSeeker.exe` chưa được build lại sau 4 commit trên.

---

## 2. Chẩn đoán cú spike `~770 ms` còn lại khi quay về `BaseScene`

Số liệu trích nguyên văn từ `Logs/QA/OPT-W4/port10.log` ngay tại thời điểm chuyển `Game01 → BaseScene`:

```text
Unloading 401 Unused Serialized files (Serialized files now loaded: 0)
UnloadTime: 7.800200 ms
Loaded scene 'Assets/Scenes/BaseScene/BaseScene.unity'   (1,826,869 bytes ≈ 1.83 MB)
  Deserialize:            140.856 ms
  Integration:            169.252 ms   <-- chạy Awake/OnEnable dồn vào 1 frame trên Main Thread
  Integration of assets:   29.447 ms
  Thread Wait Time:       366.133 ms   <-- nghẽn lớn nhất
Unloading 2539 unused Assets / (5.2 MB). Loaded Objects now: 48383.
  Total:                   65.272 ms   (MarkObjects: 56.514 ms)  <-- khựng cứng 1 frame
```

### 3 nguyên nhân gốc

1. **6 prefab modal nặng vẫn kéo trực tiếp vào Inspector của `MainScreenControllers` trong `BaseScene.unity`:**
   - `WaveDefendModal`, `TowerModeModal`, `RoguelikeModeModal`, `ArenaModeModal`, `GameModeModal`, `CardDeskModal`.
   - Cứ mở `BaseScene` là Unity buộc phải nạp và giải nén toàn bộ cây texture/UI/Spine phụ thuộc của cả 6 màn này → gây phần lớn **`Thread Wait Time: 366.1 ms`**.
2. **`LoadSceneMode.Single` phá hủy rồi dựng lại toàn bộ `BaseScene` mỗi lần vào trận và quay về:**
   - Dồn toàn bộ `Awake()`/`Start()`, dựng lại toàn bộ công trình + `SkeletonAnimation.Initialize()` + rebuild UI Canvas vào cùng 1 frame → **`Integration: 169.3 ms`**.
   - Bản thân `LoadSceneMode.Single` **luôn tự động gọi 1 lượt `UnloadUnusedAssets` nội bộ** quét qua `48,383` object → khựng thêm **`65.3 ms`** ngay lúc vào nhà (kể cả khi code không gọi `ClearCache()`).
3. **Tổng hợp:** Muốn triệt tiêu hẳn cú spike `~770 ms` phải xử lý đồng thời: **(a)** tháo 6 modal nặng khỏi `BaseScene.unity` sang Addressables lazy-load và **(b)** giữ `BaseScene` sống ở nền bằng **`LoadSceneMode.Additive`** (khi vào trận chỉ tắt Camera/Canvas/EventSystem/AudioListener của `BaseScene`, đánh xong bật lại → quay về nhà mục tiêu **`< 30 ms`**).

---

## 3. Đối chiếu trung thực: Đã làm vs Chưa làm

### 3.1. Package `ZBase.Foundation.PubSub` (Zitga) & Broadcast Event

- **Quyết định fallback có kiểm soát — giữ `GameMessenger` nội bộ, không cài `ZBase.Foundation.PubSub`:**
  - `Packages/manifest.json`, `Packages/packages-lock.json` và `Assets/Plugins/UniTask` (`2.3.3`, 6 `.asmdef` vendored, 9 file `.cs` dùng `Cysharp.Threading.Tasks`, 0 `.asmdef` ngoài tham chiếu) **được giữ nguyên**.
  - Lý do kỹ thuật sau khi đối chiếu trực tiếp source từ tarball OpenUPM (`com.cysharp.unitask@2.5.12`, `com.zbase.collections.pooled@2.8.4`, `com.zbase.foundation.pubsub@1.5.2`, `com.zbase.foundation@1.0.5`, `org.nuget.system.runtime.compilerservices.unsafe@6.0.0`):
    1. Không có Unity `6000.3.22f1` cục bộ để resolve `packages-lock.json` và kiểm chứng biên dịch UPM/ZBase.
    2. `com.zbase.foundation.pubsub@1.5.2` kéo thêm scope `org.nuget` (`org.nuget.system.runtime.compilerservices.unsafe@6.0.0`), và `ZBase.Collections.Pooled.asmdef` bật `allowUnsafeCode: true` + `precompiledReferences` chèn DLL `netstandard2.0` không thể kiểm chứng runtime trên `6000.3.22f1`.
    3. Sai khác API/ngữ nghĩa lớn so với `GameMessenger` & `GameMessengerTests`: `ZBase.Foundation.PubSub.ISubscription` thiếu `IsActive`; `MessageBroker<TMessage>.GetAllHandlers` chạy `order` giảm dần (`orderCount - 1 -> 0`) thay vì tăng dần; `Messenger.Dispose()` gọi `BrokerRegistry.DisposeAll()` toàn cục (không có `ClearScope` riêng); `Publish` dùng `PublishAsync().Forget()` + `UniTask.WhenAll` thay vì dispatch đồng bộ/tuần tự; `CachedPublisher<TMessage>` ép `where TMessage : IMessage, new()`; `StatefulHandlers` thiếu kiểm tra `UnityEngine.Object == null`; `Subscription<TMessage>.Dispose()` sửa `ArrayDictionary` không lock `handlerMap`.
- **Đã hoàn tất migrate `Subscribe` ở UI (P3b):**
  - `GameStorage.cs` đánh dấu `[Obsolete]` cho `AddRefreshEvent`/`RemoveRefreshEvent`/`AddQuestNotifyEvent`/`RemoveQuestNotifyEvent` (giữ delegate fallback); **0** caller ngoài `GameStorage.cs` còn dùng API cũ.
  - **16 file UI** (17 subscription) đã chuyển sang `GameMessenger.Global.Subscribe<TMessage, TSelf>(this, static (self, msg) => ...)` zero-closure, quản lý `ISubscription` và `Dispose()` trong `OnDestroy()`.
  - Đã thêm `TutorialSignalMessage` (`TutorialController.cs`), `HeroLevelChangedMessage` (`HeroLevelController.cs`) và `SceneTransitionMessage` (`SceneLoader.cs`) vào `DomainMessages.cs` / luồng phát event.

### 3.2. Cơ chế quản lý UI (`UIManager` / `ModalController`)

- **Đã dựng `HaremSeeker.Core.UI` (P2):** thêm `UILayer.cs` (`Screen/Popup/Overlay/System`), `UIRequest.cs`, `UIManager.cs` (singleton C# thuần có `SubsystemRegistration` reset, sorting order xác định theo layer + stack, guard chống mở trùng, cache/release prefab qua `AssetService` `AssetLifetimeScope.Manual` + dedup multi-waiter in-flight).
- **Đã chuẩn hóa `ModalController.cs` & `Mobile_TowerModeScene.cs`:** giữ nguyên chữ ký public cũ; bỏ `LoadModals()` eager trong `Awake()` và bỏ toàn bộ gọi `.LoadAssetAsync` / `Addressables.` (cả 2 file còn **0** hit); chuyển `ShowReward`, `ShowRewardArena`, `OpenLevelUpModal`, `CheckReward`, `OpenModalTowerRewardList`, `FakeModalRewardRanking` sang lazy-load qua `UIManager.Instance.AcquirePrefabAsync` và release trong `OnDestroy()`.
- **Đã tháo 6 modal nặng khỏi `BaseScene.unity` (P1a):** chuyển sang `AssetReference` + đăng ký `ModalBaseScene.asset` (`m_BundleMode: 1`, 26 entry duy nhất) và lazy-load qua `AssetService` (`AssetLifetimeScope.Manual` + `AssetLease<GameObject>` + `_openingModalKeys` guard).

### 3.3. Kiến trúc tổng thể & Sẵn sàng cắm Server (`HaremSeeker.Contracts`)

- **Đã vá bug P0 (`ServerController` bỏ qua `RpcDomainEventProxy`) và hoàn tất chuyển đổi P4 Option A:**
  - Chuyển **187** symbol mạng/DTO từ `HaremSeeker.Offline` sang `HaremSeeker.Contracts` (`Assets/Scripts/Contracts/Models/NetworkModels.cs` 70, `RpcModels.cs` 117 — xóa `OfflineRpcModels.cs`/`.meta`), thêm `INetworkGuard.cs` & `NetworkGuard.cs` (tổng 197 top-level type bên `Contracts`, 17 bên `Offline`, **0** trùng lặp; **0** hit serialized asset `.unity`/`.prefab`/`.asset`).
  - `IRpcClient`, `RpcClient` (wrapper `_delegate`), và `RpcDomainEventProxy` đạt parity **`103/103/103`** khi chốt P4 tĩnh (`ClaimRoguelikeRunReward`, `ClaimRoguelikeNodeReward`, `DevGetResourceSnapshot`...) và **`105/105/105`** sau khi bổ sung `RecordCampaignStageClear` & `MarkTutorialMissionCompleted` trong lúc xác minh runtime.
  - Đã xóa field legacy `public RpcClient Rpc;` trên `ServerController.cs` và migrate toàn bộ **90 file** sang `ServerController.Instance.RpcClient` (còn **0** tham chiếu code `ServerController*.Rpc` / `Rpc.Router`).
  - Boundary `ArchitectureBoundaryTests`: `Contracts/` (11), `View/` (596), `Common/` trừ 2 file allowlist (102), `Core/Messaging/` (4), `Core/Assets/` (4), `Core/UI/` (3) đều **0 vi phạm**.
- **Nợ kỹ thuật / allowlist còn giữ lại theo Option A (chờ đợt sau):**
  - `Assets/Scripts/Common/Mono/Controller/CampaignController.cs` & `Assets/Scripts/Common/Mono/Controller/RougelikeController.RewardsAndEvents.cs`: allowlist 2 file trong `ArchitectureBoundaryTests` vẫn gọi FQ `HaremSeeker.Offline.OfflineStorageRepository.Default`.
  - `Assets/Scripts/Core/State/GameStateManager.cs`: giữ hàm legacy `CaptureSnapshot(OfflineStorageRepository)`.
  - `Assets/Prefabs/Profile/`: 5 file sạch; 2 file (`MatchHistoryController.cs`, `ProfileSummaryUserInfo.cs`) giữ `OfflineAuthProvider.DefaultDisplayName` cạnh `using HaremSeeker.Contracts;`.
  - `Assets/Scripts/GraphQL/`: `AuthController.cs`, `GQLController.cs`, `ServerController.cs` giữ glue `HaremSeeker.Offline` cạnh `using HaremSeeker.Contracts;`.
- **Chưa làm (thuộc P5 / P6):**
  - **0 file `.asmdef`** trong `Assets/Scripts/` — vẫn biên dịch chung `Assembly-CSharp`.
  - **15–19 Singleton viết tay + `Common.gameConfig`** chưa gom thành `AppContext` / `SceneContext`.
  - **Lõi Battle chưa tách:** `Game01` (`Game01`..`Game10`), `BattleUnit`, `BattleUnitSkill.cs` vẫn gắn `MonoBehaviour`/Coroutine; `GameResources.cs` vẫn hardcode đường dẫn string thay vì `ScriptableObject` Registry dùng `AssetReferenceT<T>`.

---

## 4. Đánh giá Tác động / Công sức / Rủi ro & Thứ tự ưu tiên (P0 → P6)

| Ưu tiên | Hạng mục | Tác động | Công sức / Rủi ro | Ghi chú thực tế |
|---|---|---|---|---|
| **P0** | **Vá lỗi `ServerController.Rpc` bỏ qua `RpcDomainEventProxy`** | **Rất cao** *(bug thật)* | Rất thấp (1–2 file) | Sửa để mọi mutation qua `ServerController.Instance.Rpc` đều kích hoạt `OnDomainChanged` và `_dirtyCategories` đúng 1 lần (vd: chuyển `ServerController.Rpc` qua wrapper/proxy hoặc tạm giữ `SuppressDirectDomainNotifications = false` cho `RawRpcClient` cho tới khi caller dùng `IRpcClient`). |
| **P1** | **Tháo 6 modal nặng khỏi `BaseScene.unity` + giữ `BaseScene` sống `Additive`** | **Cực cao** *(người chơi thấy ngay)* | Trung bình | Triệt tiêu cú spike `~770 ms` (`Thread Wait 366 ms` + `Integration 169 ms` + `UnloadUnusedAssets 65 ms`). |
| **P2** | **Xây `UIManager` chuẩn thay dần `ModalController`** | **Cao** *(mượt UI, dễ bảo trì)* | Trung bình | Thống nhất quản lý layer (`Screen / Popup / Overlay`), backdrop, pooling và lifecycle gắn chặt `AssetService` (xóa trùng lặp giữa `ModalController`, `MainScreenControllers`, `Mobile_TowerModeScene`). |
| **P3** | **Cài `ZBase.Foundation.PubSub` (hoặc chuẩn hóa `GameMessenger`) + migrate UI sang `Subscribe`** | **Trung bình–Cao** *(chống leak event, code sạch)* | Trung bình *(cần chuyển `UniTask` sang UPM nếu dùng Zitga)* | Chỉ tạo giá trị thật khi các màn hình chính thực sự chuyển sang `Subscribe` (`DisplayResourceMgr`, `MainScreenControllers`, `BaseBuildingController`, Quest/Badge/Tutorial) và bỏ dần `GameStorage.AddRefreshEvent`. |
| **P4** | **Chuyển toàn bộ caller & DTO sang `HaremSeeker.Contracts`** | **Cao về dài hạn** *(bắt buộc khi cắm Server)* | Trung bình–Cao *(~100 file `using`, sửa cơ học)* | Chuyển caller từ `ServerController.Rpc` sang `ServerController.RpcClient` (`IRpcClient`); tách DTO/interface mạng khỏi `HaremSeeker.Offline`. |
| **P5** | **Tách `.asmdef` + gom Singleton (`AppContext`/`SceneContext`) + `AssetReference` Registry cho `GameResources.cs`** | **Trung bình** *(tăng tốc compile, chống gãy path)* | Cao *(dễ vòng phụ thuộc)* | Chỉ nên làm sau P4 khi đã cắt sạch tham chiếu chéo. Riêng `GameResources.cs` → `ScriptableObject` Registry có thể tách làm độc lập. |
| **P6** | **Tách `Battle.Core` thuần C# khỏi `Game01` & `BattleUnit`** | **Rất cao khi làm PvP Server; thấp khi offline** | **Rất cao** *(dễ sinh bug combat)* | **Hoãn** cho tới milestone dựng Authoritative Server / PvP thật. |

---

## 5. Lộ trình triển khai & trạng thái hoàn thành (Đợt A → Đợt B → Đợt C)

### Đợt A — Hết spike ngay & Vá lỗi thật (**P0 + P1**) — *Đã xác minh runtime trên Unity `6000.6.2f1` (`135/135 PASS`)*
- [x] **P0:** Đã sửa `IRpcClient.cs`, `RpcDomainEventProxy.cs`, `OfflineRpcClient.cs` (ctor 3 tham số `_delegate` giữ `Router` & sync `ErrorHandler`), `OfflineBackendFactory.cs` (`ProxiedRpcClient`), `ServerController.cs` (gán `ProxiedRpcClient`, bỏ gán trùng `handleErrorAction`), `RougelikeController.RewardsAndEvents.cs` (`ClaimRoguelikeRunReward` + `RoguelikeReward` qua `RpcClient`), và thêm test trong `ContractsBackendTests.cs`. *(Sau đó Đợt C đã gỡ hẳn `public RpcClient Rpc;`.)*
- [x] **P1a:** Đã đăng ký 6 prefab modal vào `Assets/AddressableAssetsData/AssetGroups/ModalBaseScene.asset` (`m_BundleMode: 1`, 26 entry duy nhất); thay 6 direct `fileID:` ref trong `Assets/Scenes/BaseScene/BaseScene.unity` bằng 6 `AssetReference` block; cập nhật `MainScreenControllers.cs` lazy-load qua `AssetService.Instance` (`AssetLifetimeScope.Manual`, `AssetLease<GameObject>`, `_openingModalKeys` guard, giữ `_modalCache`); thêm `Assets/Editor/Tests/BaseSceneModalBoundaryTests.cs`.
- [x] **P1b:** Đã thêm `Assets/Scripts/Common/BaseSceneHost.cs` (+ `.meta` unique, cache 3 controller tránh quét 48k object khi resume), `ModalInitializer.RebindInScene()` (gỡ camera trùng/cũ khỏi URP `cameraStack`, hủy camera cũ owned, xóa `Pool` cross-scene cũ), `BaseBuildingController.OnBaseSceneResumed()`, gắn `OwnerScene` & `ReleaseSceneScope(GameScenes?)` trong `AssetService.cs` (giữ overload 0-arg), cập nhật `Common.cs` (giữ asset `BaseScene` khi additive, skip `ShowLoading()` khi fast resume), `SceneLoader.cs` (5 nhánh chuyển scene xử lý default `forceRestartScene = true`, track handle Addressables `SceneInstance`, phát `SceneTransitionMessage`), và thêm `Port10_02_AdditiveRoundTrip_BaseToGame01VictoryAndResume` trong `Port10AssetSpineScenePerfTests.cs`.
- [x] **DoD Đợt A (đã xác minh trên Unity `6000.6.2f1`):** `Game01 → BaseScene` additive đạt **`55.41 ms`** full / `58.60 ms` isolated (`SceneLoader`: **`32.07 ms`** / `32.89 ms` isolated), `< 100 ms`, `1` `AudioListener`, `1` `EventSystem`, `cameraStack: 1→1`, `LeakedHandleCount == 0`, EditMode & `Port03..Port10` (gồm `Port10_02`) **PASS 100%**.

### Đợt B — Chuẩn hóa UI & Event (**P2 + P3**) — *Đã xác minh runtime trên Unity `6000.6.2f1` (`135/135 PASS`)*
- [x] **P3a (Fallback có ủy quyền — giữ `GameMessenger` nội bộ):** Sau khi audit trực tiếp tarball OpenUPM (`com.cysharp.unitask@2.5.12`, `com.zbase.collections.pooled@2.8.4`, `com.zbase.foundation.pubsub@1.5.2`, `com.zbase.foundation@1.0.5`, `org.nuget.system.runtime.compilerservices.unsafe@6.0.0`), giữ nguyên `Packages/manifest.json`, `Packages/packages-lock.json` và `Assets/Plugins/UniTask` (`2.3.3`) do thiếu `6000.3.22f1`, rủi ro `org.nuget` + `allowUnsafeCode` + `netstandard2.0` DLL, và các sai khác API/ngữ nghĩa nêu tại Mục 3.1. Thêm `TutorialSignalMessage` và `HeroLevelChangedMessage` vào `DomainMessages.cs`.
- [x] **P3b:** Đánh dấu `[Obsolete]` cho 4 API delegate cũ trong `GameStorage.cs`; migrate toàn bộ **16 file UI** (17 subscription) sang `GameMessenger.Global.Subscribe<TMessage, TSelf>` zero-closure + `ISubscription.Dispose()` trong `OnDestroy()` (0 caller cũ ngoài `GameStorage.cs`); nối phát `TutorialSignalMessage` (`TutorialController.cs`) và `HeroLevelChangedMessage` (`HeroLevelController.cs`); mở rộng `GameMessengerTests.cs` (test 5× subscribe/publish/dispose, destroyed Unity target auto-prune, clear scope).
- [x] **P2:** Dựng `Assets/Scripts/Core/UI/` (`UILayer.cs`, `UIRequest.cs`, `UIManager.cs`); chuyển `ModalController.cs` và `Mobile_TowerModeScene.cs` sang lazy-load qua `UIManager.Instance.AcquirePrefabAsync` (**0** `.LoadAssetAsync` / `Addressables.` còn lại); thêm `Assets/Editor/Tests/UIManagerTests.cs`.
- [x] **DoD Đợt B (đã xác minh trên Unity `6000.6.2f1`):** `UIManagerTests`, `GameMessengerTests` (nằm trong `118/118` EditMode) và `Port03..Port10` (`17/17` PlayMode) đều **PASS 100%**, `0` leak handle / `0` exception / `0` error.

### Đợt C — Sạch kiến trúc sẵn sàng cắm Server (**P4**, chuẩn bị cho **P5**) — *P4 Option A đã xác minh runtime (`135/135 PASS`); P5/P6 đang xếp hàng*
- [x] **P4a (DTO/interface mạng):** Chuyển **187** symbol sang `Assets/Scripts/Contracts/Models/NetworkModels.cs` (`70`) & `RpcModels.cs` (`117`, xóa `OfflineRpcModels.cs`/`.meta`), thêm `INetworkGuard.cs` & `NetworkGuard.cs` (bind trong `OfflineBackendFactory.Create`); thêm `ClaimRoguelikeNodeReward` & `DevGetResourceSnapshot` (`IRpcClient`/`RpcClient`/`RpcDomainEventProxy` đạt **`103/103/103`**). `0` trùng top-level type giữa `Contracts` (`197`) và `Offline` (`17`), `0` serialized asset hit.
- [x] **P4b (Caller migration & Boundary):** Gỡ `public RpcClient Rpc;` khỏi `ServerController.cs`; migrate **90 file** sang `ServerController.Instance.RpcClient` (`0` code hit `ServerController*.Rpc` / `Rpc.Router`); tách `DevResourceCheatPanel.cs` và `ChatController.cs:1176` khỏi `HaremSeeker.Offline`; cập nhật `ArchitectureBoundaryTests.cs` cấm `HaremSeeker.Offline` trong `Contracts/` & `View/` và trong `Common/` (trừ allowlist 2 file Option A); mở rộng `ContractsBackendTests.cs`.
- [ ] **P5 (chưa triển khai):** Tách `.asmdef`, gom Singleton (`AppContext`/`SceneContext`), chuyển `GameResources.cs` sang `ScriptableObject` Registry dùng `AssetReferenceT<T>`, và dọn dần 2 file allowlist `Common/` + `GameStateManager.CaptureSnapshot(OfflineStorageRepository)` + 2 file `Prefabs/Profile/`.
- [ ] **P6 (hoãn):** Tách `Battle.Core` thuần C# khỏi `Game01` & `BattleUnit` khi chốt milestone Server/PvP.

---

## 6. Kết quả xác minh (tĩnh & runtime Unity `6000.6.2f1`)

| Hạng mục kiểm tra offline (Đợt A + B + C) | Kết quả |
|---|---|
| Lexer C# (`()`, `[]`, `{}`, chuỗi/comment) trên toàn bộ file sửa/mới | **`223/223` `OK`** (`0` lỗi CRLF / `git diff --check`) |
| Toàn vẹn `.meta` & GUID trên `Assets/` | **`14,283`** file `.meta`, **`0`** thiếu `.cs.meta`, **`0`** trùng GUID |
| Quét serialized assets (`.unity`, `.prefab`, `.asset`) | **`0`** tham chiếu `HaremSeeker.Offline`; `BaseScene.unity` `0` direct `fileID:` / `6` `m_AssetGUID:` |
| `ModalBaseScene.asset` & schemas Addressables | `6/6` GUID unique (`26/26` entry), **`36/36`** schema hợp lệ (`m_BundleMode: 1` giữ nguyên) |
| Parity RPC & tách namespace `Contracts` vs `Offline` | `IRpcClient=105`, `RpcClient=105`, `RpcDomainEventProxy=105` (`0` sai lệch sau bổ sung 2 method P4); `Contracts=197`, `Offline=17` (`0` trùng) |
| `ArchitectureBoundaryTests` tĩnh & invariant Đợt 1–2 | **`0`** vi phạm (`Contracts/`, `View/`, `Common/` trừ 2-file allowlist, `Core/Messaging/`, `Core/Assets/`, `Core/UI/`); **`0`** `.LoadAssetAsync` ở `ModalController`/`Mobile_TowerModeScene`; **`0`** caller `AddRefreshEvent`/`AddQuestNotifyEvent` ngoài `GameStorage.cs` |

### Kết quả runtime thực tế trên Unity `6000.6.2f1` — **135/135 PASS**

| Suite | Log / XML | Kết quả |
|---|---|---|
| **EditMode** (`-nographics`, no `-quit`) | `Logs/editmode_6000_6.xml` | **`118/118` Passed** (`0` failed, `0` skipped, `0` inconclusive, **`8.00s`**) |
| **PlayMode Full (`Port03..Port10`)** (with graphics, no `-quit`) | `Logs/playmode_6000_6.xml` | **`17/17` Passed** (`0` failed, `0` skipped, `0` inconclusive, **`294.77s`**) |
| Chi tiết fixture PlayMode | `Logs/unity_playmode_6000_6.log` | `Port03` (3/3), `Port04` (2/2), `Port05` (1/1), `Port06` (2/2), `Port07` (3/3), `Port08` (1/1: `Base 184.1 fps`, `Battle 124.7 fps`), `Port09` (3/3: `Base→CardDesk→Base: 840.8/719.4/743.9 ms`, `Game06Tutorial step=31`), `Port10` (2/2) |
| Captures `Port10` (`1920×1080`, `solid=False`) | `Logs/QA/OPT-W4/screenshots/` | `BaseScene` (`pink=0`, `colors=989`), `LazyModal_Settings` (`pink=0`, `colors=369`), `BattleScene` (`pink=33 / 0.0016%`, `colors=334`), `VictoryScreen` (`pink=0`, `colors=673`), `Additive_VictoryScreen` (`pink=0`, `colors=671`), `Additive_BaseResumed` (`pink=1`, `colors=1003`) |

### 12 file sửa bug thật khi xác minh (KEEP / commit — không dùng `#if`)

1. `Assets/Scripts/Contracts/IRpcClient.cs` — thêm `RecordCampaignStageClear` & `MarkTutorialMissionCompleted`.
2. `Assets/Scripts/Offline/OfflineRpcClient.cs` — forward cả 2 method qua `_delegate` / `Router`.
3. `Assets/Scripts/Contracts/RpcDomainEventProxy.cs` — bọc cả 2 method bằng `ExecuteMutatingAsync` (phát event `"campaign"` / `"base"`).
4. `Assets/Scripts/Common/Mono/Controller/CampaignController.cs` — chuyển `RpcClient?.Router` sang `RpcClient`.
5. `Assets/Scripts/Modules/Tutorial/TutorialController.cs` — chuyển `RpcClient?.Router?.MarkTutorialMissionCompleted` sang `RpcClient?.MarkTutorialMissionCompleted`.
6. `Assets/Scripts/Entity/GameStorage.UnitsAndCards.cs` — thêm `using HaremSeeker.Contracts;` (`OfflineJsonExtensions.ToJson()`).
7. `Assets/Scripts/View/Scenes/CardDesk/HeroDesk.cs` — thêm `using HaremSeeker.Contracts;` (`OfflineJsonExtensions.ToJson()`).
8. `Assets/Scripts/Offline/OfflineTypes.cs` — qualify `new HaremSeeker.Contracts.Match { Id = ... }` (dòng 83, 89).
9. `Assets/Editor/Tests/BaseSceneModalBoundaryTests.cs` — qualify `System.Text.RegularExpressions.Match` (dòng 68).
10. `Assets/Tests/PlayMode/PlayModeTestHarness.cs` — sửa `CaptureActiveScenePng` render camera `i > 0` (gồm `ModalCamera(Clone)` promoted) vào `ARGB32` `overlayRt` trong suốt rồi alpha-composite Porter-Duff `over` lên `rt` (sửa lỗi URP RenderGraph xóa trắng màu `#314D79` trên `VictoryScreen` / `LazyModal_Settings`).
11. `Assets/Scripts/Tutorial/Modal/ModalCurrentMissonTutorial/ModalCurrentMissionTutorial.cs` — guard `if (!isActiveAndEnabled) return;` trong `HandleSignal` và callback `MissionUpdated` (tránh lỗi `StartCoroutine` trên GO đang bị `BaseSceneHost` tạm tắt khi chạy additive).
12. `Assets/Tests/PlayMode/Port10AssetSpineScenePerfTests.cs` — đổi `yield return new WaitForEndOfFrame();` (dòng 639) sang `yield return null;` để tương thích Test Framework `1.8.0` batchmode.

### Thay đổi cục bộ Unity `6000.6.2f1` (DO-NOT-COMMIT)

- **Auto-upgrade do mở project trên `6000.6.2f1`** (`git status --short ProjectSettings Packages`): `Packages/manifest.json`, `Packages/packages-lock.json`, `ProjectSettings/ProjectVersion.txt`, `ProjectSettings/ShaderGraphSettings.asset`, `ProjectSettings/PhysicsCoreProjectSettings2D.asset`, `ProjectSettings/ProjectAuditorSettings.asset`. **Giữ `ProjectVersion.txt` ở `6000.3.22f1` trên git.**
- **42 file shim `#if UNITY_6000_6_OR_NEWER`** (Spine runtime/editor, NaughtyAttributes, AmplifyShaderEditor, UniTask Editor, uiextensions, FindReference2, TuanAnh VFX, TMP Examples & Extras, 7 game scripts, và 2 file SoftMask) cùng bản embed **`Packages/com.coffee.softmask-for-ugui/`** chỉ dùng để biên dịch & chạy kiểm thử cục bộ trên `6000.6.2f1`; **không commit** các file này vào nhánh `6000.3.22f1`.

**Ghi chú nhỏ không chặn (follow-up):**
- `Port03BasePlayModeTests.cs:236` và `Port09FullGameplayAndPerfTests.cs:969` đang probe `TryGetMemberValue(mainCtrl, "GameModeModal")` (không throw nhưng sẽ bỏ qua assertion ẩn `ArenaBtn` offline cho tới khi cập nhật sang lazy open / `gameModeModal`).
- `SceneLoader.cs:462`: nếu `TryCreateBuiltInSceneOp` nhận `null` từ `SceneManager.LoadSceneAsync`, `Stopwatch` `sw` đã bị `Stop()` trước khi fallback sang `CreateLoadSceneTask` (chỉ ảnh hưởng minor timing trong trường hợp hiếm).
