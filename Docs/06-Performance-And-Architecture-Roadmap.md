# 06 — Chẩn Đoán Spike `BaseScene`, Đối Chiếu Hiện Trạng & Lộ Trình Kiến Trúc (P0–P6)

> **Cập nhật:** 2026-12-24 · **Repo:** `D:\RS\HaremSeeker` (`main`, HEAD trước doc: `eb0e27c1`) · **Engine:** Unity `6000.3.22f1` (URP `17.3.0`)
> Tài liệu tổng hợp từ số đo thực tế (`Logs/QA/OPT-W4/port10.log`, `perf_benchmark.json`, `perf_and_e2e_report.json`) và đối chiếu trực tiếp toàn bộ codebase với 2 phân tích kiến trúc trước đó (`Asset Loading & PubSub` và `Manager Architecture & Server Readiness`).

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

- **Chưa cài `ZBase.Foundation.PubSub`:** `Packages/manifest.json` chưa có ZBase hay OpenUPM. Lý do đợt trước chưa cài: `Assets/Plugins/UniTask` đang được vendor cục bộ (6 file `.asmdef`); cài ZBase qua OpenUPM sẽ kéo `com.cysharp.unitask` và gây lỗi trùng assembly nếu không gỡ `Assets/Plugins/UniTask` sang UPM trước.
- **Đã có giải pháp thay thế nội bộ (`GameMessenger`):** `Assets/Scripts/Core/Messaging/GameMessenger.cs` và `DomainMessages.cs` đã implement đầy đủ API tương đương (`Global`/`Scope`/`UnityScope`, `CachedPublisher`, `WeakReference` zero-closure, `UniTask`, `ArrayPool` re-entrancy safe).
- **Nhưng CHƯA migrate phần nghe (`Subscribe`) ở UI:** toàn bộ `Assets/Scripts` hiện chỉ có **4 dòng `Publish`**:
  - `Assets/Scripts/Core/State/GameStateManager.cs:101`
  - `Assets/Scripts/Entity/GameStorage.cs:424`
  - `Assets/Scripts/Entity/GameStorage.Resources.cs:221` và `:412`
  - **0 file UI nào đang `Subscribe` `GameMessenger`.** Toàn bộ UI vẫn đang dùng hệ delegate rời rạc cũ (`GameStorage.AddRefreshEvent`, `AddQuestNotifyEvent`, `Tutorial.OnNewSignal`, `event Action`...).

### 3.2. Cơ chế quản lý UI (`UIManager` / `ModalController`)

- **Chưa tái kiến trúc quản lý UI.**
- `Assets/Scripts/View/Scenes/CampaignMapScene/ModalController.cs` **không được sửa** trong 4 commit tối ưu vừa rồi (lần sửa gần nhất là `3b2c14ce`) — vẫn trộn prefab kéo thẳng Inspector + `LoadModal` Addressables không release, quản lý stack/backdrop kiểu cũ.
- 6 modal nặng nêu ở Mục 2 vẫn nằm trực tiếp trong `BaseScene.unity`.
- `Mobile_TowerModeScene` vẫn giữ bản `LoadModal` copy-paste riêng.

### 3.3. Kiến trúc tổng thể & Sẵn sàng cắm Server (`HaremSeeker.Contracts`)

- **Mới dừng ở mức "dựng khung vỏ", chưa chuyển đổi caller/DTO bên trong:**
  - Ngoài `Contracts/` và `Offline/`, hiện chỉ có `GameStateManager.cs` và `ServerController.cs` tham chiếu `HaremSeeker.Contracts`.
  - **BUG THẬT CẦN VÁ NGAY (P0) tại `Assets/Scripts/GraphQL/ServerController.cs:100-108`:**
    ```csharp
    _backend = new OfflineBackendFactory().Create(backendMode);
    Client = _backend.Client;

    if (_backend is OfflineGameBackend offline)
    {
        Rpc = offline.RawRpcClient; // <-- BỎ QUA RpcDomainEventProxy!
        Rpc.handleErrorAction = HandleRpcError;
    }

    RpcClient.ErrorHandler = HandleRpcError; // <-- Chỉ RpcClient mới đi qua proxy
    ```
    Vì `OfflineBackendFactory` đã bật `rawRpc.Router.SuppressDirectDomainNotifications = true` (kỳ vọng mọi RPC đi qua `RpcDomainEventProxy`), nên toàn bộ lời gọi cũ `ServerController.Instance.Rpc.*` hiện tại đang **không bắn `GameStateManager.OnDomainChanged`** → làm tê liệt luôn cơ chế đánh dấu `_dirtyCategories` trong `GameStorage` khi chơi thật!
  - **DTO & interface mạng** (`RpcResource`, `ISession`, `IClient`, `ISocket`...) vẫn nằm trong `HaremSeeker.Offline` (`OfflineTypes.cs`, `OfflineRpcModels.cs`), chưa chuyển sang `HaremSeeker.Contracts`.
  - **0 file `.asmdef`** trong `Assets/Scripts/` — toàn bộ ~147k dòng vẫn biên dịch chung trong `Assembly-CSharp`.
  - **15–19 Singleton viết tay + `Common.gameConfig`** chưa được quy hoạch lại thành `AppContext` / `SceneContext`.
  - **Lõi Battle chưa tách:** `Game01` (`Game01`..`Game10`, ~11.8k dòng), `BattleUnit` (~8.1k dòng), `BattleUnitSkill.cs` (~2.5k dòng) vẫn gắn chặt `MonoBehaviour`/Coroutine; `GameResources.cs` vẫn hardcode đường dẫn string thay vì `ScriptableObject` Registry dùng `AssetReferenceT<T>`.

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

## 5. Lộ trình triển khai đề xuất (Đợt A → Đợt B → Đợt C)

### Đợt A — Hết spike ngay & Vá lỗi thật (**P0 + P1**)
- [ ] **P0:** Sửa `ServerController.cs` + `OfflineBackendFactory.cs` để mọi mutation qua `ServerController.Instance.Rpc` đều phát `GameStateManager.OnDomainChanged` và đánh dấu `_dirtyCategories` đúng **1 lần** (viết unit test kiểm chứng gọi qua `ServerController.Instance.Rpc` và `RpcClient`).
- [ ] **P1a:** Chuyển 6 prefab (`WaveDefendModal`, `TowerModeModal`, `RoguelikeModeModal`, `ArenaModeModal`, `GameModeModal`, `CardDeskModal`) từ kéo cứng Inspector trong `BaseScene.unity` sang `AssetReference` lazy-load qua `AssetService`.
- [ ] **P1b:** Thiết kế chế độ giữ `BaseScene` sống nền (`LoadSceneMode.Additive`) khi vào `Game01` / `CardDesk` / sub-scene: ẩn/bật root Camera, Canvas, EventSystem, AudioListener, raycaster; tránh `LoadSceneMode.Single` phá hủy và dựng lại 48,383 object.
- [ ] **DoD Đợt A:** `Game01 → BaseScene` `< 100 ms` (mục tiêu `< 30 ms` warm); `0` lỗi audio/raycast/EventSystem kép; EditMode & `Port03..Port10` PASS 100%.

### Đợt B — Chuẩn hóa UI & Event chuẩn Zitga (**P2 + P3**)
- [ ] **P3 (nếu chọn đúng package Zitga):**
  1. Gỡ `Assets/Plugins/UniTask` (6 `.asmdef` vendored).
  2. Thêm scoped registry OpenUPM và cài `com.cysharp.unitask`, `com.zbase.collections.pooled`, `com.zbase.foundation.pubsub` vào `Packages/manifest.json`.
  3. Bọc adapter mỏng hoặc thay `GameMessenger` sang `ZBase.Foundation.PubSub.Messenger` (tái dùng `DomainMessages`).
  4. Migrate các màn chính (`DisplayResourceMgr`, `MainScreenControllers`, `BaseBuildingController`, Quest/Badge/Tutorial) sang `Subscribe` + `CancellationToken` (`destroyCancellationToken`).
  *(Nếu không muốn đụng `Assets/Plugins/UniTask`, giữ `GameMessenger` nội bộ nhưng vẫn phải hoàn thành bước 4.)*
- [ ] **P2:** Dựng `UIManager` tập trung theo layer (`Screen / Popup / Overlay`), quản lý stack, backdrop blur/dim dùng chung, caching/release qua `AssetService`; migrate dần `ModalController`, `MainScreenControllers` và `Mobile_TowerModeScene`.
- [ ] **DoD Đợt B:** 0 trùng assembly, 0 event leak khi đổi scene lặp lại 5 lần, 0 `ModalController` gọi `Addressables.LoadAssetAsync` không release.

### Đợt C — Sạch kiến trúc sẵn sàng cắm Server (**P4**, chuẩn bị cho **P5**)
- [ ] Chuyển DTO/interface mạng (`RpcResource`, `ISession`, `IClient`, `ISocket`, ...) từ `HaremSeeker.Offline` sang `HaremSeeker.Contracts`.
- [ ] Đổi toàn bộ caller UI/Gameplay từ `ServerController.Instance.Rpc` sang `ServerController.Instance.RpcClient` (`IRpcClient`).
- [ ] Cập nhật `ArchitectureBoundaryTests` để cấm UI/View gọi trực tiếp `using HaremSeeker.Offline;`.
- [ ] Sau khi Đợt C ổn định mới xét **P5** (`.asmdef`, `AppContext`/`SceneContext`, `GameResources` `AssetReference` Registry). **P6** (`Battle.Core`) chỉ khởi động khi chốt milestone Server/PvP.
