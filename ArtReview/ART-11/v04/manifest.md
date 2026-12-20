# ART-11 (`v04`) — Khảo sát & Bảng tách lớp bố cục dọc từ `CONCEPT-02`

> **Phạm vi:** `D:\RS\HaremSeeker\ArtReview\ART-11\v04\` (chỉ tài liệu đặc tả & sơ đồ bố cục ở chuẩn rộng `360px`; **không** sửa `v01/v02/v03`, `CONCEPT-01`, `Assets/`, scene, prefab hay C#).
> **Tài liệu nguồn & dữ liệu thật đối chiếu:**
> - Phong cách & quy tắc: [CONCEPT-02/README.md](file:///D:/RS/HaremSeeker/ArtReview/CONCEPT-02/README.md) (`03-squad.png`, `05-deck.png`, `08-battle.png` — `1024×1536`, tỉ lệ `2:3`)
> - Danh sách tướng thật: [HeroCatalog.cs](file:///D:/RS/HaremSeeker/Assets/Scripts/Core/Heroes/HeroCatalog.cs) (`HERO_01..HERO_06`)
> - Danh sách bài thật: [CardCatalog.cs](file:///D:/RS/HaremSeeker/Assets/Scripts/Core/Cards/CardCatalog.cs) & [CardModels.cs](file:///D:/RS/HaremSeeker/Assets/Scripts/Core/Cards/CardModels.cs) (`CARD_01..CARD_12`, `UH_01..12`, `TH_01..12`)
> - Quái & cấu hình trận: [EnemyModels.cs](file:///D:/RS/HaremSeeker/Assets/Scripts/Core/Battle/EnemyModels.cs), [BattleConfig.cs](file:///D:/RS/HaremSeeker/Assets/Scripts/Core/Battle/BattleConfig.cs), [HexBoard.cs](file:///D:/RS/HaremSeeker/Assets/Scripts/Core/Board/HexBoard.cs)
> - Game View tham chiếu 3D + SafeArea: `Logs/QA/HS-04/1/agent/02_Battle_9x16.png` (`540×960`) & `02_Battle_9x20.png` (`540×1200`)

---

## 1. Bộ ảnh sơ đồ tách lớp đã xuất (tỉ lệ thực `1:1` ở rộng `360px`)

| File | Kích thước | Tỉ lệ | Nội dung |
| :--- | :--- | :--- | :--- |
| [overview_v04_layers.png](file:///D:/RS/HaremSeeker/ArtReview/ART-11/v04/overview_v04_layers.png) | `2400×1100` | Bảng tổng hợp | Chú giải màu 10 thẻ lớp + 6 bản vẽ `1:1` (`360px`) + tóm tắt phân bổ `+160px` & popup `08` |
| [blueprint_03_squad_360_9x16.png](file:///D:/RS/HaremSeeker/ArtReview/ART-11/v04/blueprint_03_squad_360_9x16.png) | `360×640` | `9:16` | Sơ đồ tách lớp `03 Squad` (`10` ô `3–2–3–2`, `3/3` huy hiệu, `6` tướng thật) |
| [blueprint_03_squad_360_9x20.png](file:///D:/RS/HaremSeeker/ArtReview/ART-11/v04/blueprint_03_squad_360_9x20.png) | `360×800` | `9:20` | Sơ đồ tách lớp `03 Squad` với SafeArea `24/16` & phân bổ `+160px` |
| [blueprint_05_deck_360_9x16.png](file:///D:/RS/HaremSeeker/ArtReview/ART-11/v04/blueprint_05_deck_360_9x16.png) | `360×640` | `9:16` | Sơ đồ tách lớp `05 Deck` (Sổ Inspector `Solar Zenith` + lưới `3×2` / `12` lá) |
| [blueprint_05_deck_360_9x20.png](file:///D:/RS/HaremSeeker/ArtReview/ART-11/v04/blueprint_05_deck_360_9x20.png) | `360×800` | `9:20` | Sơ đồ tách lớp `05 Deck` với SafeArea `24/16` & thanh `Pair Workbench` |
| [blueprint_08_battle_360_9x16.png](file:///D:/RS/HaremSeeker/ArtReview/ART-11/v04/blueprint_08_battle_360_9x16.png) | `360×640` | `9:16` | Sơ đồ tách lớp `08 Battle` (20 hex 3D, Intent, Block, Draw/Disc, FX, Turn HUD) |
| [blueprint_08_battle_360_9x20.png](file:///D:/RS/HaremSeeker/ArtReview/ART-11/v04/blueprint_08_battle_360_9x20.png) | `360×800` | `9:20` | Sơ đồ tách lớp `08 Battle` không khoảng trống chết `1/5` màn |

### Bảng màu thẻ lớp trên sơ đồ (`Legend`)
- `[BG]` (`#3B82F6`): Lớp nền bầu trời, mây, kiến trúc đảo bay giữ đúng tỉ lệ.
- `[SAFE AREA]` (`#EC4899`): Vùng tai thỏ trên (`24px`) & thanh cử chỉ dưới (`16px`) trên `9:20` (`0px` trên `9:16`).
- `[FIXED 9-SLICE]` (`#F59E0B`): Khung da xanh cổ vịt khâu chỉ, cuộn giấy ngà, nút đồng mờ, bìa sách, thanh điều hướng.
- `[SEAL-BIRD]` (`#DC2626`): Sáp niêm phong / ruy-băng đỏ rượu có **đúng 1 biểu tượng chim duy nhất mỗi màn**.
- `[DYNAMIC]` (`#10B981`): Chữ TMP, chỉ số, chân dung thật `hero_01..06`, tranh bài `uh_xx`/`th_xx`, ô hex, tay bài.
- `[INTENT]` (`#F97316`): Ý định hành động của địch (`ATK 9`, `ATK 11`, `ATK 8 +6B`).
- `[BLOCK]` (`#06B6D4`): Khiên + số Block thống nhất 1 chỗ bên trái thanh HP.
- `[DRAW/DISCARD]` (`#8B5CF6`): Nọc rút & Nọc bỏ (`48×46 >= 44×44` vùng chạm).
- `[FX ZONE]` (`#84CC16`): Dải status dưới unit, đường ngắm kéo bài, số sát thương nổi, toast chuyển lượt.
- `[TURN HUD]` (`#EAB308`): Thanh trạng thái trận (`Turn N`, `Tower N`, `x1/x2`, `FX`, `RPL`, `SET`).

---

## 2. Quy chuẩn chất liệu & Bảng màu `CONCEPT-02` (áp dụng chung cho `03 / 05 / 08`)

Tuân thủ nguyên văn `CONCEPT-02/README.md`:
- **Da xanh cổ vịt khâu chỉ (`Teal Stitched Leather`):** Nền `#163C47`, viền tối `#0E2830`, viền sáng trên `#245562`, đường chỉ khâu `#A68A56` (lùi vào trong tối thiểu `4px` khỏi mép, **không bao giờ đè lên chữ**).
- **Giấy ngà (`Ivory Parchment`):** Mặt giấy `#F3E7CE`, mép rách/bóng gập `#D6C19A`, chữ mực nâu đậm `#2B1D12`, chữ phụ `#5C442D`.
- **Đá sáng (`Sunlit Hex Stone`):** Mặt ô `#E4D5B7`, vát khe `#B9A686`; viền dày phe Ta `#496C75`, viền dày phe Địch `#7E473C`.
- **Đồng mờ (`Muted Brushed Brass`):** Mặt nút `#C29D59`, vát tối `#7E5F2A`, đinh tán sáng `#E8CD8C` (**cấm viền cyan phát sáng, cấm hộp phẳng, cấm khung vàng lặp**).
- **Đỏ rượu (`Wine-Red Seal & Ribbon`):** Nền `#8B232C`, bóng `#5A141A`, dấu chim vàng mờ `#E8CD8C`.
- **Quy tắc 1 điểm nhấn chim mỗi màn:**
  - `03 Squad`: Chỉ đặt ở **ruy-băng góc phải `TopBar`** (`x=320..350`). Tab `Squad` ở `BottomNav` chỉ dùng ruy-băng đỏ rượu + mũ giáp, **không lặp chim**.
  - `05 Deck`: Chỉ đặt ở **dấu sáp niêm phong nắp gài sách Inspector** (`x=322..354`). Tab `Deck` ở `BottomNav` không lặp chim.
  - `08 Battle`: Chỉ đặt ở **ruy-băng góc trái `TopBattleHUD`** (`x=8..32`). Nút `Draw`, `End Turn` và nền sau không lặp chim.

---

## 3. Phân tách 4 nhóm lớp chung & quy tắc 9-Slice (`[FIXED 9-SLICE]`)

### 3.1. Nhóm 1 — Lớp Nền (`[BG]`) & Thích ứng dọc `2:3` → `9:16` / `9:20` (Tuyệt đối KHÔNG kéo giãn)
Mẫu `CONCEPT-02` có kích thước `1024×1536` (`2:3 = 0.667`). Nếu kéo giãn vào `360×640` (`0.5625`) hoặc `360×800` (`0.45`), ảnh bị bóp ngang/kéo dài dọc `1.18×` đến `1.48×`. Cách tách lớp chuẩn:

1. **`BG-Sky-Static` (Trời tĩnh toàn màn):** Gradient dọc `#3A6CAA → #7AAED8 → #D8E2EE → #AEC4D8` phủ `0..H` (`640` hoặc `800`). Không dùng ảnh raster 2:3 để stretch.
2. **`BG-Mid-Parallax` (Đảo bay & cổng vòm xa — giữ nguyên tỉ lệ `1:1`):**
   - Lấy dải kiến trúc hai bên từ `CONCEPT-02` theo tỉ lệ thu đồng dạng `scale = 360 / 1024 = 0.3515625` (nếu chiều cao mẫu là `1536`, chiều cao tự nhiên giữ nguyên tỉ lệ là `540px`; tuyệt đối không nén/kéo riêng trục `Y`).
   - Neo theo **đường chân trời của nội dung** (`y = SafeTop + 38` ở `03/05`, `y = SafeTop + 44` ở `08`), di chuyển `parallax = 0.20×` khi mở popup hoặc cuộn.
   - Đám mây giữa sân dùng lớp sương sáng bán trong suốt phủ nhẹ để tách mặt sân đá hex khỏi nền trời.
3. **`BG-Fore-Dais` (Bệ đá tiền cảnh):** Khối đá dưới sân `3–2–3–2` neo trực tiếp theo đáy cụm hex, không neo cứng vào đáy màn hình để tránh hở khoảng trống ở `9:20`.
4. **Xử lý `SafeArea` (`9:16` vs `9:20`):**
   - **`9:16` (`360×640`):** `SafeTop = 0px`, `SafeBottom = 0px` (`Usable H = 640px`).
   - **`9:20` (`360×800`):** `SafeTop = 24px` (vùng tai thỏ/thanh trạng thái), `SafeBottom = 16px` (thanh cử chỉ hệ thống) → `Usable H = 760px`. Lớp da xanh cổ vịt của `TopBar` và `BottomNav/CommandDock` **tràn bleed ra sát mép `y=0..24` và `y=784..800`**, còn mọi nút chạm & chữ nằm trọn trong `y=24..784`.

### 3.2. Nhóm 2 — Vùng không kéo giãn (`[FIXED 9-SLICE]` & `[SEAL-BIRD]`)

| Thành phần UI | Kích thước nguồn đề xuất (`px` @ 3x) | Kích thước đích ở rộng `360` | Vùng 9-Slice `(L, R, B, T)` | `Unity Sprite.border (L, B, R, T)` | Ghi chú chống méo |
| :--- | :--- | :--- | :--- | :--- | :--- |
| `ui_leather_bar_top` | `256×114` | `360×38` (+bleed `24`) | `(24, 24, 18, 18)` | `(24, 18, 24, 18)` | `Image.Type.Sliced`, đường chỉ cách mép `12px` nguồn (`4px` @360) |
| `ui_leather_tray_bottom` | `256×256` | `360×148..168` | `(28, 28, 28, 28)` | `(28, 28, 28, 28)` | Giữ nguyên độ dày nẹp đồng trên/dưới |
| `ui_parchment_scroll` | `320×220` | `204×116..144` | `(44, 44, 34, 38)` | `(44, 34, 44, 38)` | Thanh cuộn đồng hai đầu + mép rách không giãn |
| `ui_parchment_strip` | `280×108` | `344×36..44` | `(32, 32, 16, 16)` | `(32, 16, 32, 16)` | Dải lọc `All / 1★..3★ / Hệ` |
| `ui_tome_open_book` | `512×320` | `344×172..204` | `(64, 64, 48, 48)` | `(64, 48, 64, 48)` | Gáy sách giữa khóa tỉ lệ, dùng `Sliced` hoặc 2 trang tách |
| `btn_brass_primary` | `220×112` | `106..130×42..46` | `(26, 26, 18, 18)` | `(26, 18, 26, 18)` | Giữ nguyên đinh tán 2 đầu, vát góc 45° |
| `btn_teal_secondary` | `180×96` | `40..76×28..40` | `(22, 22, 16, 16)` | `(22, 16, 22, 16)` | Dùng cho `Team A/B`, `Clear`, `x1`, `FX`, `RPL` |
| `card_frame_parchment` | `288×408` | `80..134×110..182` | `(24, 24, 36, 26)` | `(24, 36, 24, 26)` | Khóa dải viền ngà & thanh chia giữa `UH/TH` |
| `hex_stone_ally / enemy` | `256×220` | `66×54` (`rx=33, ry=27`) | **Fixed-Aspect** (không 9-slice) | `(0, 0, 0, 0)` | `PreserveAspect = true`, chỉ scale đồng dạng |
| `seal_bird_ribbon / wax` | `96×128` / `96×96` | `28×38` / `28×28` | **Fixed-Aspect** (không 9-slice) | `(0, 0, 0, 0)` | Chỉ 1 instance kích hoạt mỗi màn |

### 3.3. Nhóm 3 — Phần động (`[DYNAMIC]`) & Đối chiếu dữ liệu Core thật
- **Typography TMP:** Tiêu đề Serif cổ điển (`17px` TopBar/Tên lớn, `14px` subhead); chỉ số & mô tả Sans rõ nét (`13px` Cost/Energy/CTA, `10–11px` HP/ATK/Filter, `8–9px` nhãn bài/status, tuyệt đối `>= 8px` ở chuẩn `360` để chữ nét trên điện thoại).
- **Chân dung thật `hero_01..06` (`256×256` tại `Assets/Art/UI/Portraits/hero_01..06.png`):**
  - Ảnh nguồn hiện có khung vuông viền cyan nạm ngọc sẵn ở rìa `0..42px` và `212..256px`.
  - **Quy tắc tách lớp trong UI mới:** Crop vùng nội khu `(x=44, y=42, w=168, h=168)` (loại bỏ hoàn toàn viền cyan cũ) rồi mask tròn/vòm vào khung đồng mờ `#C29D59` của `CONCEPT-02`.
  - **Chống đè thanh trên:** Khung Spotlight đặt từ `y >= TopBar.Bottom + 6px` (`y >= 44` trên `9:16`, `y >= 68` trên `9:20`), cắt mask đỉnh đầu nằm gọn trong khung, **không để tóc hay sừng chạm `TopBar`**.
  - **6 tướng thật từ `HeroCatalog.cs`:**
    1. `HERO_01` **Aurelia** — `Earth • Vanguard • 3★` (`HP 140, ATK 24, SPD 18, BLK 32`, Passive: *Bastion Counter*, Star: *Bastion Taunt*, Sun: *Citadel Sanctuary*)
    2. `HERO_02` **Kaira** — `Earth • Breaker • 2★` (`HP 116, ATK 32, SPD 24, BLK 16`, Passive: *Fault Step*, Star: *Terra Bloom*, Sun: *Tectonic Crush*)
    3. `HERO_03` **Ignis** — `Fire • Pyromancer • 3★` (`HP 98, ATK 40, SPD 26, BLK 10`, Passive: *Ember Exploit*, Star: *Solar Lance*, Sun: *Cinder Ruin*)
    4. `HERO_04` **Nereia** — `Water • Tideweaver • 2★` (`HP 112, ATK 22, SPD 28, BLK 22`, Passive: *Mist Veil*, Star: *Spring Tide*, Sun: *Tide Summon*)
    5. `HERO_05` **Sylpha** — `Wind • Duelist • 3★` (`HP 104, ATK 36, SPD 34, BLK 14`, Passive: *Gale Tempo*, Star: *Zephyr Cleave*, Sun: *Skyline Waltz*)
    6. `HERO_06` **Vespera** — `Fire • Hexblade • 3★` (`HP 106, ATK 38, SPD 30, BLK 12`, Passive: *Hex Strike*, Star: *Stupefy Hex*, Sun: *Eclipse Fang*)
- **Tranh & dữ liệu bài thật (`CardCatalog.cs` & `CardModels.cs`):**
  - 12 lá mặc định `CARD_01..CARD_12` ghép từ `uh_01..12.png` (trên) và `th_01..12.png` (dưới) (`768×512`, crop trung tâm đồng dạng theo khung bài, không bóp méo).
  - Giá `EnergyCost = Clamp(Max(UH.EnergyCost, TH.EnergyCost), 0, 2)` (`0 / 1 / 2`), Sao `Stars = Max(UH.Star, TH.Star)` (`1★..3★`), `CardLoad = UH.Star + TH.Star` (`2..6`).
  - **Tách lớp 100% khỏi tranh:** Viên ngọc Cost góc trái trên, dải Sao giữa trên, huy hiệu Hệ góc phải trên, tên bài trên dải ngà đáy lá bài, và toàn bộ mô tả Unit/Terrain nằm ở trang phải Inspector hoặc `Card Detail` popup — không in chữ đè lên tranh `uh_xx`/`th_xx`.

---

## 4. Đặc tả tọa độ chi tiết từng màn ở rộng `360` (`9:16` vs `9:20`)

### 4.1. Màn `03 Squad` (`Squad`)

**Phân bổ `+160px` ở `9:20` (`800 - 640`):**
- `+24px` `SafeTop` + `+16px` `SafeBottom` (bleed da xanh cổ vịt) = `40px`.
- `+28px` **Hero Spotlight** (`124 → 152px`): đủ chỗ cho bust rõ hơn (không chạm TopBar) + 3 dòng mô tả Passive & Star Skill trên cuộn giấy ngà.
- `+64px` **10-Hex Board `3–2–3–2`** (`256 → 320px`): tăng khoảng cách hàng `48 → 56px`, bệ đá thoáng và thêm pill trạng thái `"10 Hex (3-2-3-2) • 3 Deployed (Front->Back)"`.
- `+20px` **Roster Tray** (`148 → 168px`): hiện thêm nhãn role (`Tank`, `Brk`, `Pyro`, `Heal`, `Duel`, `Hex`) dưới tên 6 tướng + vùng chạm nút `Team A/B/Clear/Confirm` rộng rãi.
- `+8px` **BottomNav** (`64 → 70px`, kèm gap `2px`).

| Nhóm lớp | Thành phần | `9:16` (`360×640`) `(x, y, w, h)` | `9:20` (`360×800`) `(x, y, w, h)` | Ghi chú hành vi / Neo |
| :--- | :--- | :--- | :--- | :--- |
| `[SAFE AREA]` | Top / Bottom Bleed | `0 / 0` | `Top (0,0,360,24)` / `Bot (0,784,360,16)` | Leather bleed toàn chiều ngang |
| `[FIXED 9-SLICE]` | `TopBar` | `(0, 0, 360, 38)` | `(0, 24, 360, 38)` | Neo Top SafeArea |
| `[FIXED 9-SLICE]` | Nút `Back` | `(10, 5, 36, 28)` | `(10, 29, 36, 28)` | Hitbox mở rộng `44×38` |
| `[DYNAMIC]` | Tiêu đề `Squad \| 3/3` | `(56, 7, 110, 24)` | `(56, 31, 110, 24)` | TMP trắng ngà + vàng mờ |
| `[SEAL-BIRD]` | Ruy-băng chim duy nhất | `(320, 0, 30, 38)` | `(320, 24, 30, 38)` | Điểm nhấn chim duy nhất của `03` |
| `[DYNAMIC]` | Chân dung lớn `HERO_01..06` | `(12, 46, 124, 118)` | `(12, 70, 124, 146)` | Cách đáy `TopBar` ≥ `6px`; tóc không vượt đỉnh |
| `[FIXED 9-SLICE]` | Cuộn giấy ngà chỉ số | `(144, 46, 204, 116)` | `(144, 70, 204, 144)` | Tên, Hệ, Role, `★`, `HP/ATK/BLK`, Skill |
| `[DYNAMIC]` | Nhãn hướng `Enemy side` | `(46, 170, 268, 16)` | `(46, 222, 268, 16)` | Phân định hàng trước `X=-1` gần địch |
| `[DYNAMIC]` | Bàn cờ `10` ô `3–2–3–2` | `(18, 188, 324, 234)` | `(18, 240, 324, 278)` | `rx=33, ry=23/27`, `colPitch=68`, `rowPitch=48/56` |
| `[DYNAMIC]` | `3` huy hiệu giữa mặt ô | Tâm ô `(-1,0), (-2,-1), (-3,0)` (`34×34`) | Tâm ô `(-1,0), (-2,-1), (-3,0)` (`34×34`) | Tap chọn/đổi ô ≥ `44×44` |
| `[FIXED 9-SLICE]` | Khay da đáy `Roster Tray` | `(0, 428, 360, 148)` | `(0, 546, 360, 168)` | Chứa 6 tướng + hàng nút hành động |
| `[DYNAMIC]` | `6` ô tướng `hero_01..06` | `(16, 440, 328, 62)` (`pitch=54`) | `(16, 558, 328, 70)` (`pitch=54`) | Avatar tròn `42×42` + badge xanh đang ra trận |
| `[FIXED 9-SLICE]` | `Team A` / `Team B` / `Clear` | `y=518`: `(14,76), (96,76), (178,56)` `h=40` | `y=648`: `(14,76), (96,76), (178,56)` `h=40` | Hitbox mở rộng `h=44` |
| `[FIXED 9-SLICE]` | Nút CTA `Confirm` | `(242, 516, 106, 44)` | `(242, 646, 106, 44)` | Đồng mờ, chữ đậm `#2B1D12` |
| `[FIXED 9-SLICE]` | `BottomNav` (`4` tab) | `(0, 576, 360, 64)` | `(0, 714, 360, 70)` | `Home / Squad(active) / Deck / Heroes`, không chim |

---

### 4.2. Màn `05 Deck` (`Card Library`)

**Phân bổ `+160px` ở `9:20` (`800 - 640`):**
- `+24px` `SafeTop` + `+16px` `SafeBottom` = `40px`.
- `+32px` **Sổ Inspector (`Open Tome`)** (`172 → 204px`): lá xem trước cao hơn (`124×150 → 134×182`) và trang phải hiển thị trọn `PairKey: UH_11 + TH_11` không cắt chữ.
- `+8px` **Dải lọc (`Filter Strip`)** (`36 → 44px`): đạt chuẩn vùng chạm dọc `44px`.
- `+74px` **Khay lưới bài (`Grid Tray`)** (`314 → 388px`): giữ đúng **6 lá (`3×2`) trong vùng nhìn lưới** với lá cao hơn (`138 → 152px`) + thanh chân `Pair Workbench (12x12 = 144) • Showing 6 / 12` (`h=36px`), xóa bỏ khoảng trống thừa và báo rõ tính năng cuộn `12` lá & ghép cặp `144`.
- `+6px` **BottomNav** (`64 → 70px`).

| Nhóm lớp | Thành phần | `9:16` (`360×640`) `(x, y, w, h)` | `9:20` (`360×800`) `(x, y, w, h)` | Ghi chú hành vi / Neo |
| :--- | :--- | :--- | :--- | :--- |
| `[FIXED 9-SLICE]` | `TopBar` (`Card Library \| 12/12 • Load 42`) | `(0, 0, 360, 38)` | `(0, 24, 360, 38)` | Không lặp chim vì chim nằm ở sáp sách |
| `[FIXED 9-SLICE]` | Bìa & 2 trang `Open Tome Inspector` | `(8, 42, 344, 172)` | `(8, 66, 344, 204)` | Trang trái `(14..178)`, trang phải `(180..342)` |
| `[DYNAMIC]` | Lá lớn Inspector (`CARD_11 Solar Zenith`) | `(28, 53, 124, 150)` | `(28, 77, 134, 182)` | Tách `Cost 2`, `★★★`, `Fire`, `uh_11`, `th_11`, Title |
| `[DYNAMIC]` | Thông tin tách lớp trang phải | `(184, 52, 146, 152)` | `(184, 76, 146, 184)` | `UNIT UH_11` + `TERRAIN TH_11` + `PairKey` |
| `[SEAL-BIRD]` | Dấu sáp đỏ rượu trên khóa sách | `(324, 112, 28, 28)` | `(324, 152, 28, 28)` | Điểm nhấn chim duy nhất của `05` |
| `[FIXED 9-SLICE]` | Dải lọc `All / 1★ / 2★ / 3★ / 4 Hệ` | `(8, 218, 344, 36)` | `(8, 274, 344, 44)` | 4 chip sao + 4 ngọc hệ `Earth/Fire/Water/Wind` |
| `[FIXED 9-SLICE]` | Khay da lưới bài (`ScrollRect`) | `(8, 258, 344, 314)` | `(8, 322, 344, 388)` | Thanh cuộn bên phải `(342, y+14, 4, h-20)` |
| `[DYNAMIC]` | `6` lá trong lưới (`3×2`, cuộn `12` lá) | `w=96, h=138`, `x=24/132/240`, `y=270/418` | `w=96, h=152`, `x=24/132/240`, `y=334/498` | Mỗi lá tách Cost/Sao/Hệ/Title khỏi `uh_xx`+`th_xx` |
| `[DYNAMIC]` | Thanh `Pair Workbench` (9:20) | — (tích hợp trong TopBar/Modal) | `(22, 662, 316, 36)` | Mở popup ghép cặp `UH_i + TH_j` (`144` tổ hợp) |
| `[FIXED 9-SLICE]` | `BottomNav` (`Deck` active) | `(0, 576, 360, 64)` | `(0, 714, 360, 70)` | Không gắn chim trên ruy-băng tab |

---

### 4.3. Màn `08 Battle` (`Battle`) — Đặc tả đầy đủ các lớp bổ sung từ `CONCEPT-02`

**Phân bổ `+160px` ở `9:20` (`800 - 640`, giải quyết triệt để lỗi trống ~1/5 màn trong `02_Battle_9x20.png`):**
- `+24px` `SafeTop` + `+16px` `SafeBottom` = `40px`.
- `+24px` **Tower Horizon** (`46 → 70px`): Đẩy tháp pha lê địch lên cao, tách biệt hẳn khỏi thanh HP/Intent hàng sau `X=4`.
- `+32px` **Enemy 10-Hex Board (`2–3–2–3`)** (`172 → 204px`, `rowPitch: 39 → 47px`): Tách thoáng hàng để `Intent` không chạm thanh HP hàng trên.
- `+8px` **Divider / Toast / Drag Banner Lane** (`18 → 26px`): Dành riêng hành lang giữa sân cho `Turn Toast` và `Drag Target Banner` để không đè quân tiền tuyến.
- `+36px` **Ally 10-Hex Board (`3–2–3–2`)** (`182 → 218px`, `rowPitch: 41 → 49px`): Giữ toàn bộ bàn 20 hex ở trung tâm thị giác (`56%` khung nhìn), không hở khoảng trống giữa sân và tay bài.
- `+14px` **4-Card Hand** (`116 → 130px`): Lá bài cao hơn (`110 → 122px`), chia `UH/TH` và tiêu đề rõ hơn.
- `+6px` **Command Dock** (`58 → 64px`): Tăng đệm dọc quanh `Draw`, `Discard`, `Energy Orb`, `End Turn`.

#### A. Bảng tọa độ `08 Battle` (`360×640` vs `360×800`)

| Nhóm lớp | Thành phần | `9:16` (`360×640`) `(x, y, w, h)` | `9:20` (`360×800`) `(x, y, w, h)` | Quy tắc chống che & chạm |
| :--- | :--- | :--- | :--- | :--- |
| `[TURN HUD]` | Thanh HUD trận trên cùng | `(0, 0, 360, 38)` | `(0, 24, 360, 38)` | Bleed `y=0..24` trên `9:20` |
| `[SEAL-BIRD]` | Ruy-băng chim duy nhất | `(8, 0, 24, 36)` | `(8, 24, 24, 36)` | Điểm nhấn chim duy nhất của `08` |
| `[TURN HUD]` | `Turn N • Player` & `Tower N` | `(38, 4, 126, 30)` | `(38, 28, 126, 30)` | 2 dòng: `Turn 1 • Player` / `Tower 1 • Next: 2t` |
| `[TURN HUD]` | Cụm nút `x1` / `FX` / `RPL` / `SET` | `y=5, h=28`: `(168,40)`, `(212,44)`, `(260,44)`, `(308,44)` | `y=29, h=28`: cùng `x, w` | Hitbox dọc `38..44px`, tách rõ từng chức năng |
| `[BG]` | Vùng Tháp Địch (`Tower Horizon`) | `(124, 41, 140, 40)` | `(124, 65, 140, 64)` | Neo trên hàng `X=4`, không bị Intent hàng sau đè |
| `[DYNAMIC]` | Sân Địch `10` ô (`2–3–2–3` từ trên xuống) | `(22, 86, 316, 168)` (`pitch=39`) | `(22, 134, 316, 200)` (`pitch=47`) | Thứ tự hàng màn hình từ trên xuống: `X=4(2), X=3(3), X=2(2), X=1(3)` |
| `[DYNAMIC]` | **Mốc tiếp đất quân (Pivot 3D)** | Tâm mặt trên mỗi ô `(cx, cy)` | Tâm mặt trên mỗi ô `(cx, cy)` | Giữ nguyên model 3D hiện tại; chân model chạm `(cx, cy)` |
| `[DYNAMIC]` | Thanh HP Địch / Ta | `(cx-26, cy+5, 52, 10)` | `(cx-26, cy+5, 52, 10)` | Neo ở mép trước ô hex → **không che mặt/thân 3D** |
| `[INTENT]` | **Intent Địch (`ATK / +Block / Debuff`)** | `(cx+11, cy-22, 40..58, 12)` | `(cx+11, cy-22, 40..58, 12)` | Neo vai phải trên của ô: trên đáy HP hàng trên `2px` (9:16) / `10px` (9:20) & **không che mặt quân** |
| `[BLOCK]` | **Block thống nhất 1 chỗ (Khiên + Số)** | `(hp.x-9, hp.y-3, 18, 17)` | `(hp.x-9, hp.y-3, 18, 17)` | Snap sát mép trái thanh HP; ẩn khi `Block=0`, không lặp số ở chỗ khác |
| `[FX ZONE]` | **1. Dải Status/Stack dưới unit** | `(cx-28, cy+17, 56, 11)` | `(cx-28, cy+17, 56, 11)` | Hiện `COVER 2`, `HASTE 2`, `POISON 3` ngay dưới HP bar |
| `[FX ZONE]` | **2. Hành lang Divider / Toast / Drag Banner** | `(24, 256, 312, 18)` | `(24, 336, 312, 26)` | Hiện Toast lượt `0.9s` hoặc Preview nửa lá bài khi kéo |
| `[FX ZONE]` | **3. Đường ngắm kéo thả & Vùng sáng Hex** | Trên toàn mặt sân `(22..338, 86..456)` | Trên toàn mặt sân `(22..338, 134..580)` | Cung Bezier từ tâm lá tay bài tới hex mục tiêu + viền sáng hợp lệ |
| `[FX ZONE]` | **4. Vùng số Sát thương / Hồi máu nổi** | `(cx-34, cy-18, 28, 12)` trôi `-16px` | `(cx-34, cy-18, 28, 12)` trôi `-16px` | Lệch trái trên để tránh đè pill `[INTENT]` bên phải & thanh HP hàng trên |
| `[DYNAMIC]` | Sân Ta `10` ô (`3–2–3–2` từ trước ra sau) | `(22, 276, 316, 178)` (`pitch=41`) | `(22, 364, 316, 214)` (`pitch=49`) | `X=-1(3), X=-2(2), X=-3(3), X=-4(2)` |
| `[DYNAMIC]` | **Tay bài `4` lá (`UH + TH` tách lớp)** | `y=462, w=80, h=110`, `x=10,96,182,268` | `y=590, w=82, h=122`, `x=10,96,182,268` | Kéo lên `>= 28px` để kích hoạt drag-aim |
| `[DRAW/DISCARD]` | **Nọc rút (`Draw`)** | `(8, 588, 48, 46)` | `(8, 729, 48, 46)` | Vùng chạm `48×46 >= 44×44`; mở `Pile Viewer (Draw)` |
| `[DRAW/DISCARD]` | **Nọc bỏ (`Discard`)** | `(64, 588, 48, 46)` | `(64, 729, 48, 46)` | Cách `Draw` `8px`, cách `End Turn` **`110px`** → chống bấm nhầm |
| `[DYNAMIC]` | **Ngọc Năng lượng (`Energy 3/3`)** | `(150, 586, 52, 50)` | `(150, 727, 52, 50)` | Tâm `(176, dockCenter)` |
| `[FIXED 9-SLICE]` | **Nút `End Turn`** | `(222, 588, 130, 46)` | `(222, 729, 130, 46)` | Vát đồng mờ, cách `Discard` `110px` |

#### B. Đặc tả 3 Popup / Trạng thái phụ liên quan `08 Battle`

| Popup / Trạng thái | Kích hoạt | `9:16` (`360×640`) `(x, y, w, h)` | `9:20` (`360×800`) `(x, y, w, h)` | Cấu trúc & lớp chất liệu |
| :--- | :--- | :--- | :--- | :--- |
| **1. `Deploy` Bar (`Reset / Ready`)** | Pha tiền trận (trước Turn 1) | Tray: `(0, 516, 360, 124)`<br>Reset: `(14, 588, 108, 44)`<br>Ready: `(132, 588, 214, 44)` | Tray: `(0, 646, 360, 138)` (+16 bleed)<br>Reset: `(14, 728, 108, 44)`<br>Ready: `(132, 728, 214, 44)` | Thay thế tạm vùng Tay bài + Dock trong khi vẫn giữ lộ toàn bộ sân `20 hex` để kéo thả quân `hero_01..06` |
| **2. `Card Detail` Popup** | Chạm giữ / tap xem chi tiết lá bài | Backdrop: `(0, 0, 360, 640)`<br>Modal: `(24, 136, 312, 348)`<br>Close: `(296, 144, 44, 44)` | Backdrop: `(0, 0, 360, 800)`<br>Modal: `(24, 196, 312, 384)`<br>Close: `(296, 204, 44, 44)` | Khung `Open Tome / Parchment` `[FIXED 9-SLICE]` trên nền tối `rgba(10,22,28,0.72)`; tách rõ `UH` vs `TH`, `Cost/Stars/Load`, điều kiện target |
| **3. `Pile Viewer` (`Draw / Discard`)** | Tap `Draw (48×46)` hoặc `Discard (48×46)` | Backdrop: `(0, 0, 360, 640)`<br>Modal: `(16, 80, 328, 476)`<br>Tabs `Draw/Disc`: `h=40` tại `y=92`<br>Grid `3` cột: `(28, 140, 304, 356)`<br>Close: `(120, 504, 120, 44)` | Backdrop: `(0, 0, 360, 800)`<br>Modal: `(16, 108, 328, 576)`<br>Tabs `Draw/Disc`: `h=40` tại `y=120`<br>Grid `3` cột: `(28, 168, 304, 456)`<br>Close: `(120, 632, 120, 44)` | Khung da xanh cổ vịt `[FIXED 9-SLICE]`, lưới cuộn `3` cột `w=92`, thứ tự hiển thị ngẫu nhiên với `Draw` (không lộ thứ tự rút) và theo thứ tự bỏ với `Discard` |

---

## 5. Checklist nghiệm thu `v04` (trước khi chuyển sang giai đoạn sản xuất sprite/tích hợp Unity)
- [x] Không kéo giãn ảnh `2:3` (`1024×1536`) sang `9:16` hoặc `9:20`.
- [x] Đúng chất liệu `CONCEPT-02` (da xanh cổ vịt khâu chỉ, giấy ngà, đá sáng, đồng mờ, đỏ rượu) — không viền cyan phát sáng, không hộp phẳng, không lặp khung vàng, không chỉ đè chữ.
- [x] Giữ **đúng 1 biểu tượng chim mỗi màn** (`03`: ruy-băng TopRight, `05`: sáp niêm phong Tome, `08`: ruy-băng TopLeft HUD).
- [x] Dữ liệu khớp 100% Core: `6` tướng thật (`HeroCatalog`), `12` lá bài & thông số thật (`CardCatalog` + `CardModels`), `20` hex + `3` quái Quick Match (`EnemyCatalog` + `HexBoard`).
- [x] Đủ `Intent`, `Block` (1 chỗ thống nhất), `Draw` & `Discard` (`48×46 >= 44×44`, cách xa `End Turn`), `FX zones`, `Turn/Tower/x1/FX/RPL/SET`, 3 popup phụ của `08`, và phân bổ `+160px` cho `9:20` không thừa khoảng trống.
- [x] Toàn bộ 7 file ảnh đã kiểm tra trực quan ở `1:1` (`360px` rộng) bằng `read_file`: chữ nét, không đè mặt quân hay chân dung.
