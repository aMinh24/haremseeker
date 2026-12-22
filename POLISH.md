# HaremSeeker Offline Port · POLISH Backlog (Flow v3 — Không chặn `DONE`)

Danh sách các góp ý **P2/P3** không cản trở chơi offline, không crash, không lỗi compile/material hồng và không mất dữ liệu save.

| Mức | Màn / ID | Mô tả cần tinh chỉnh | Giai đoạn xử lý | Trạng thái |
|---|---|---|---|---|
| P2 | `BaseScene` / `PORT-03` | Khung `REWARD` bên phải hơi đè lên chữ `"gn mode."` phía sau trên `basescene_boot.png`. | `PORT-08` | OPEN |
| P2 | `Game01` / `PORT-05` | `BattleUnit.InitDebugInfo` hiển thị nhãn `???` dưới thanh HP khi `ServerController.IsDevServer == true`. | `PORT-08` | DONE (`113efbdf`) |
| P2 | `Game01` / `PORT-05` | Banner `VICTORY` trong `battle_result.png` bị lệch/cắt phải (`"VICTOR"`) dưới batchmode `Screen=640x480` 4:3 `CanvasScaler`; kiểm lại trên build Windows `1920x1080` thật. | `PORT-08` | OPEN |
| P3 | `Game01` / `PORT-05` | Cảnh báo nhẹ `DOTweenTMPAnimator`, `PlayOneShot` null `AudioClip` (đã chặn `ChatController.AutoReload` chạy nền khi offline trong `0db7c5f6`). | Hậu kỳ | PARTIAL (`0db7c5f6`) |
| P2 | `TowerMode` / `PORT-07` | Trong `tower_battle.png`, 2 header đều hiện `SEEKER` thay vì tên bot đối thủ bên phải; ảnh chụp trúng fade scrim `COMMAND PHASE`. | `PORT-08` | OPEN |
| P3 | `WaveDefense` / `PORT-07` | `wavedefense_init.png` hiện `3/2` vé do `R-33 = 3` khởi tạo sẵn lớn hơn trần `/2` trên UI. | `PORT-08` | OPEN |
| P3 | `Win64 Build` / `PORT-08` | Log build giảm từ `6 → 1` lỗi không chặn (`CivicCentreUI.unity` đã hết hẳn 2 lỗi missing prefab `Level Up Clam Effect` và 3 lỗi `-nographics`); còn duy nhất `AllIn1VfxBuiltIn.shader(302)` thiếu include `AllIn1VfxFunctions.cginc`. | Hậu kỳ | PARTIAL (`9d375355`) |
| P3 | `OfflineCleanup` / `PORT-08` | Đã xóa `using System.Net.Http;` (`Common.cs`), khóa 4 `AutoUpdate.OpenURL`, chống spam `R-32` (`49 → 1` log), tắt verbose log mặc định (`player_smoke.log` giảm `227 → 82` dòng); còn cảnh báo missing script cũ (`IAP_Manager`, `user rank`, `Global Volume`, `AuthMgr`). | Wave 2–3 | PARTIAL (`3b2c14ce`) |
| P1 | `GameEndScene` / `LOCAL-FULL` | Crash `ArgumentException: An item with the same key has already been added. Key: R-01` khi tổng kết sau trận + `CS0019` fallback `DateTime`. Đã cộng dồn reward trùng key và sửa `DateTime.UtcNow`. | Wave 1 & 3 | DONE (`01366ea4`, `9d375355`) |
| P1 | `EggHatching` / `LOCAL-FULL` | Race `Task.WhenAll(Collect, Stop)` và hero ID rỗng/thô (`UNIT-x`). Đã tuần tự hóa `Collect → Reload → Stop`, roll hero thật `U-xx` theo `Units.json` (`UNIT-0..4`), thêm idempotent `StopProduceToMap`. | Wave 1 | DONE (`01366ea4`, `142a3a19`) |
| P1 | `CivicCentre` / `LOCAL-FULL` | Kẹt `Loader`, `InvalidOperationException`, missing prefab `Level Up Clam Effect`, và dải trắng ngang che giữa `CivicCentreLevel` (do `SpriteRenderer` bật nhầm trên GO `SpriteMask` `Mask`). Đã sửa hết và verified qua `civic_centre.png`. | Wave 1 & 3 | DONE (`01366ea4`, `9d375355`) |
| P1 | `LandInfo` / `Building` / `Tutorial` | `LandInformation` `JsonReaderException`, `BuildingSelectGroupItem` `ArgumentNullException`, `ModalMissionReward` thiếu key `'tutorial'`, `TutorialController` log lỗi sai thứ tự, `Common.Assets` key `XP.png` sai chữ hoa (`xp.png`). Đã sửa toàn bộ. | Wave 1 & 3 | DONE (`01366ea4`, `142a3a19`, `9d375355`) |
| P1 | `Perf` / `LOCAL-FULL` | Loại bỏ VSync/60FPS cap, tắt shadow URP 3D, sửa `NPCWalkController.Update` spawn coroutine mỗi frame, cache `_modalCache` tĩnh (`8 → 8`), cache `OfflineStorageRepository` zero-JSON clone, throttle async `UnloadUnusedAssets` (`30s`), tắt log storm. `BaseScene`: `59.81 → 111.53 FPS (+86.5%)`; `Game01`: `59.19 → 79.25 FPS (+33.9%)`. | Wave 2 | DONE (`3b2c14ce`, `72f18784`) |
| P3 | `Quest` / `LOCAL-FULL` | `quest_and_tutorial.png` hiển thị `Reset time: 20810d:16h:59m` (timestamp fallback epoch). | Hậu kỳ | OPEN |
| P3 | `CivicCentre` / `LOCAL-FULL` | Thẻ khóa 3–4 hiện dấu `-` nhỏ dưới ổ khóa; hàng 4 item ở thẻ 3 hơi sát icon khóa; nền modal tối. | Hậu kỳ | OPEN |
| P3 | `HatchingEgg` / `LOCAL-FULL` | Rìa trái ảnh thác nước trong `hatching_altar.png` lộ nhẹ mép nền scene phía sau. | Hậu kỳ | OPEN |
| P3 | `Perf` / `LOCAL-FULL` | Còn tối ưu tùy chọn: `BaseScene` `m_RenderPostProcessing: 1`, `Game01` `Camera-BattleUnit` RenderTexture mỗi frame & `m_AllowMSAA: 1`, `GameGeneratorScene.cs:42` cap `30 FPS`, `GeneralSettingsModalController` hiển thị `-1` thay vì `"Uncapped"`, `avgTransitionMs ~3.17s` / `gen2GcDelta=9`. | Hậu kỳ | OPEN |
