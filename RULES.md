# HaremSeeker Offline Port · Quy trình Flow v3 (Unity `6000.3.22f1`)

Đọc file này, [TASKS.md](TASKS.md) và nguồn chuẩn kiến trúc [04-Offline-Port-Migration-Plan.md](../Docs/05-Technical-Architecture/04-Offline-Port-Migration-Plan.md) (`TECH-04`) trước mỗi lượt. Các chỉ dẫn mới của chủ dự án luôn ưu tiên cao nhất. Bản cũ trước khi reset đã được lưu tại nhánh Git **`archive/raw-lite-v2`** (`3edc207`).

## 1. Mục tiêu & Nguyên tắc bất biến

1. **Nguồn chỉ đọc:** `D:\RS\mb-runeseeker-unity-game-mobile\RuneSeeker` (tuyệt đối không sửa dự án cũ).
2. **Đích:** `D:\RS\HaremSeeker` trên **Unity `6000.3.22f1`** (`URP 17.3.0`, `uGUI 2.0.0`, **`com.unity.pipeline: 1.2.0`**).
3. **100% Offline:** Gỡ sạch `Nakama`, `Firebase`, `Facebook`, `IAP`/`UnityPurchasing`, `Sentry`, `Tenjin`, `HotReload`, `Analytics`, `ExternalDependencyManager`. Không còn kết nối mạng/socket/DNS/HTTP nào trong Play Mode hoặc bản build.
4. **Local Offline Backend Shim (`Assets/Scripts/Offline/`):** Giữ nguyên chữ ký facade `ServerController` / `GQLController` / `AuthController`, thay ruột bằng `OfflineAuthProvider`, `OfflineStorageRepository` (`Application.persistentDataPath/OfflineSave/`), `OfflineRpcRouter`, `OfflineNetworkGuard` và dữ liệu tĩnh `Assets/Resources/Jsons/`.
5. **Giữ tối đa chơi đơn:** Base Building, CivicCentre, ProductionBuilding, ArtworkConstruction, CardDesk, Inventory, BrokkForge, HatchingEgg, Campaign, Roguelike, Wave Defense, Tower Mode, Quick Battle/Simulation, Tutorial, Spine 2D, VFX và Audio. Ẩn/tắt sạch `Login`, `Register`, `RecoverPassword`, `Arena PvP`, `Chat`, `Friends`, `Leaderboard`, `BettingHouse`, `IAP`.
6. **URP 17 sạch:** `0` lỗi compile, `0` material/shader hồng trên `BaseScene`, `Game01` và các màn chơi đơn chính.

## 2. Vai trò, Coordinator Swarm & Khóa độc quyền

| Trạng thái | Người thực hiện | Quy tắc |
|---|---|---|
| `WAIT` | Quản lý | Mở task `READY` khi đủ phụ thuộc, chốt rõ **3–5 DoD đo được**. |
| `READY` / `REWORK` | Coordinator | Nhận việc, ghi `DOING`, giờ UTC+7 và phạm vi file. Với `REWORK`, tái hiện lỗi P0/P1 trước khi sửa. |
| `DOING` | Coordinator | **Scope Freeze:** Manager không can thiệp/soi ảnh trung gian khi đang `DOING` (trừ quá **45 phút** không cập nhật log/commit thì kiểm tra lại, trả `READY` hoặc `BLOCKED`). |
| `BLOCKED` | Người gặp trở ngại | Ghi rõ nguyên nhân, lệnh/bước gây lỗi, file đang giữ và bước mở khóa cụ thể. Không spam nhật ký lặp. |
| `REVIEW` | Quản lý | Duyệt bằng **checklist `PASS/FAIL` từng DoD** (diff, `Logs/QA/<ID>/<lần>/agent/test_results.json`, ảnh thực tế, Console). Đạt → `DONE` (**giữ nguyên DoD gốc trên bảng cho tới khi archive**). Góp ý nhẹ P2/P3 ghi sang [POLISH.md](POLISH.md). Chỉ trả `REWORK` cho P0/P1 (**tối đa 1 vòng/task**, vòng 2 vẫn lỗi → `BLOCKED`). |
| `DONE` | Quản lý | Đã nghiệm thu. Khi đạt **3 dòng `DONE`**, chạy `powershell -NoProfile -File Tools/Archive-Tasks.ps1`. |

- **Coordinator Swarm:** `1` Coordinator duy nhất điều phối tối đa `1` luồng chính chạm Unity/Scene + tối đa `3` worker độc lập (`Core/Offline`, `Shader/URP`, `RPC/Data/Tests`) qua `Workspace: "share"` / phạm vi path tách biệt. Worker **cấm sửa `TASKS.md`, cấm `git commit`, cấm điều khiển Unity Editor**. Dọn worktree phụ ngay sau khi tích hợp.
- **1 Manager duy nhất:** Có thể gọi sub-reviewer chỉ đọc song song (`research`) rồi tự tổng hợp `1` kết luận duy nhất. Không sửa code game.

## 3. Quy tắc Unity CLI & Preflight bắt buộc

- **CẤM GẮN CỜ `--caller plugin --skill ...`** khi gọi `unity command ...` (gây từ chối quyền ngoài sandbox). Luôn dùng đúng lệnh chuẩn:
  - `unity status`
  - `unity open D:\RS\HaremSeeker` (chỉ khi chưa có `Unity.exe` đang chạy)
  - `unity cmd console status`
  - `unity command script recompile` / `unity command script recompile_status`
  - `unity command editor invoke_menu --path "<Menu/Path>"`
  - `unity command test run --mode editor|playmode ...`
  - `unity command editor.playmode start|stop`
  - `unity command capture game_view --width <W> --height <H> --output-path <path>`
- **Unity Preflight đầu mỗi task chạm Editor:** Chạy `unity status`, `unity cmd console status` và xác nhận `unity command script recompile` chạy được **TRƯỚC** khi viết/giao code. Nếu bị từ chối quyền → chuyển `BLOCKED` ngay, cấm viết dồn code chưa commit.
- **Bằng chứng kiểm thử cố định:** Lưu log test tại `Logs/QA/<ID>/<lần>/agent/test_results.json` (không chỉ dựa `Temp/pipeline_test_status.json`). Chụp ảnh theo đúng tỷ lệ gốc Game View của `RuneSeeker` và lưu tại `Logs/QA/<ID>/<lần>/agent/`. Trả Editor về trạng thái sạch (`stopped`) trước khi gửi `REVIEW`.

## 4. Git, Git LFS & Nhật ký siêu gọn

1. **Git LFS đã bật** (`.gitattributes`): ảnh, model, audio, video, font, binary DLL tự đi qua LFS; giữ `.asset`, `.prefab`, `.unity`, `.mat`, `.meta`, `.json`, `.cs` là text thường.
2. **Stage chính xác:** Kiểm `git status --short`, `git diff`, `git diff --cached`. Chỉ `git add -- <paths>` (kèm `.meta`). **Cấm `git add .` / `-A`**. Không đưa `Logs/`, `TASKS.md`, `RULES.md`, `POLISH.md`, `Archive/` vào commit code game. Không tự `push`, `reset`, `clean`, `amend`, `force`.
3. **Commit trước `REVIEW`:** `chore(PORT-xx): ...`, `feat(PORT-xx): ...`, `fix(PORT-xx): ...`.
4. **Nhật ký tối đa 3–4 dòng/lượt** (giữ đúng bảng `TASKS.md` **3 cột**):
   ```text
   - YYYY-MM-DD HH:mm | ID | Vai trò | TRẠNG THÁI | Tóm tắt 1 câu | Hash: <short>
     KQ: checklist DoD / test / Console / ảnh
     Bằng chứng/Polish: Logs/QA/... hoặc mục POLISH.md
   ```

## 5. Quy chuẩn Automation

- Prompt sidecar giữ ngắn gọn, trỏ về `RULES.md`, `TASKS.md` và `TECH-04` làm nguồn chuẩn.
- Cả Coordinator (`:00,:10,:20,:30,:40,:50`) và Manager (`:05,:15,:25,:35,:45,:55`, múi giờ `Asia/Bangkok`) dùng **`--model=gemini-pro-orchestrator-neon`**.
- Không dùng `--reuse-conversation` — mỗi lượt mở hội thoại mới đọc thẳng `RULES.md` + `TASKS.md`.
