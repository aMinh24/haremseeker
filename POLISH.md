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
| P3 | `Win64 Build` / `PORT-08` | Log build còn 6 cảnh báo/lỗi không chặn từ asset cũ (3× `-nographics` no view, 2× missing prefab `Level Up Clam Effect` trong `CivicCentreUI.unity`, 1× `AllIn1VfxBuiltIn.shader` thiếu include). | Hậu kỳ | OPEN |
| P3 | `OfflineCleanup` / `PORT-08` | Đã xóa `using System.Net.Http;` (`Common.cs`), khóa 4 `AutoUpdate.OpenURL`, chống spam `R-32` (`49 → 1` log trong `player_smoke.log`); còn `IAP_Manager` missing script không chặn. | Refactor (`0db7c5f6`) | PARTIAL (`0db7c5f6`) |
