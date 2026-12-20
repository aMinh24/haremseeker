# ART-11 (`v05`) — Bảng tách lớp bố cục dọc từ `CONCEPT-02` (Chuẩn mặt sân `~85%` & Liên kết tương đối)

> **Phạm vi:** `ArtReview/ART-11/v05/` (giữ nguyên `v01..v04`, `CONCEPT-01`, `CONCEPT-02`, không sửa `Assets/`, scene, prefab, C# hay `TASKS.md`).
> **Tài liệu nguồn & dữ liệu thật đối chiếu (liên kết tương đối):**
> - Phong cách & quy tắc: [CONCEPT-02/README.md](../../CONCEPT-02/README.md) · [03-squad.png](../../CONCEPT-02/03-squad.png) · [05-deck.png](../../CONCEPT-02/05-deck.png) · [08-battle.png](../../CONCEPT-02/08-battle.png) (`1024×1536`, tỉ lệ `2:3`)
> - Dữ liệu tướng thật: [HeroCatalog.cs](../../../Assets/Scripts/Core/Heroes/HeroCatalog.cs) (`HERO_01..HERO_06`)
> - Dữ liệu bài thật: [CardCatalog.cs](../../../Assets/Scripts/Core/Cards/CardCatalog.cs) · [CardModels.cs](../../../Assets/Scripts/Core/Cards/CardModels.cs) (`CARD_01..CARD_12`, `UH_01..12`, `TH_01..12`)
> - Quái & cấu hình trận: [EnemyModels.cs](../../../Assets/Scripts/Core/Battle/EnemyModels.cs) · [BattleConfig.cs](../../../Assets/Scripts/Core/Battle/BattleConfig.cs) · [HexBoard.cs](../../../Assets/Scripts/Core/Board/HexBoard.cs)
> - Game View tham chiếu 3D + SafeArea: [02_Battle_9x16.png](../../../Logs/QA/HS-04/1/agent/02_Battle_9x16.png) (`540×960`) · [02_Battle_9x20.png](../../../Logs/QA/HS-04/1/agent/02_Battle_9x20.png) (`540×1200`)

---

## 1. Bộ ảnh sơ đồ tách lớp `v05` (tỉ lệ `1:1` ở chuẩn rộng `360px`)

| File | Kích thước | Tỉ lệ | Nội dung |
| :--- | :--- | :--- | :--- |
| [overview_v05_layers.png](./overview_v05_layers.png) | `2400×1100` | Tổng hợp | Chú giải màu 10 thẻ lớp + 6 bản vẽ `1:1` (`360px`) + tóm tắt mặt sân `85%` & popup `08` |
| [blueprint_03_squad_360_9x16.png](./blueprint_03_squad_360_9x16.png) | `360×640` | `9:16` | Sơ đồ `03 Squad` — mặt sân thực `296px (82.2%)`, vùng chứa `332px`, `3` huy hiệu giữa ô |
| [blueprint_03_squad_360_9x20.png](./blueprint_03_squad_360_9x20.png) | `360×800` | `9:20` | Sơ đồ `03 Squad` — mặt sân thực `306px (85.0%)`, SafeArea `24/16`, phân bổ `+160px` |
| [blueprint_05_deck_360_9x16.png](./blueprint_05_deck_360_9x16.png) | `360×640` | `9:16` | Sơ đồ `05 Deck` — Open Tome `Solar Zenith` + lưới `3×2` tách Cost/Sao/Hệ khỏi tranh |
| [blueprint_05_deck_360_9x20.png](./blueprint_05_deck_360_9x20.png) | `360×800` | `9:20` | Sơ đồ `05 Deck` — SafeArea `24/16` + nút `Custom Pair Studio` thân thiện người chơi |
| [blueprint_08_battle_360_9x16.png](./blueprint_08_battle_360_9x16.png) | `360×640` | `9:16` | Sơ đồ `08 Battle` — mặt sân thực `306px (85.0%)`, Địch `2–3–2–3` / Ta `3–2–3–2` |
| [blueprint_08_battle_360_9x20.png](./blueprint_08_battle_360_9x20.png) | `360×800` | `9:20` | Sơ đồ `08 Battle` — mặt sân `306px (85.0%)`, phân bổ `+160px` không trống thừa `1/5` màn |

### Bảng màu thẻ lớp (`10pt+` sắc nét ở `360px`)
- `[BG]` (`#3B82F6`): Trời tĩnh, mây, kiến trúc đảo bay scale đồng dạng + vùng tháp địch.
- `[SAFE AREA]` (`#EC4899`): Tai thỏ trên (`24px`) & thanh cử chỉ dưới (`16px`) trên `9:20` (`0px` trên `9:16`).
- `[FIXED 9-SLICE]` (`#F59E0B`): Khung da xanh cổ vịt khâu chỉ, cuộn giấy ngà, nút đồng mờ, bìa sách, thanh điều hướng.
- `[SEAL-BIRD]` (`#DC2626`): Sáp niêm phong / ruy-băng đỏ rượu có **đúng 1 biểu tượng chim duy nhất mỗi màn**.
- `[DYNAMIC]` (`#10B981`): Chữ TMP, chỉ số, chân dung `hero_01..06`, tranh `uh_xx`/`th_xx`, bàn cờ hex, tay bài.
- `[INTENT]` (`#F97316`): Cụm ý định địch (`ATK 9`, `ATK 11`, `ATK 8 +6B`).
- `[BLOCK]` (`#06B6D4`): Khiên + số Block thống nhất 1 chỗ bên trái thanh HP.
- `[DRAW/DISCARD]` (`#8B5CF6`): Nọc rút & Nọc bỏ (`48×46 >= 44×44` vùng chạm).
- `[FX ZONE]` (`#65A30D`): Status dưới unit, hành lang Toast/Drag Banner, đường ngắm Bezier, số damage nổi.
- `[TURN HUD]` (`#D99F06`): Thanh điều khiển trận (`Turn N`, `Tower N`, `x1`, `FX`, `RPL`, `SET`).

---

## 2. Quy chuẩn chất liệu & Quy tắc 4 nhóm lớp (`CONCEPT-02`)

### 2.1. Chất liệu & Điểm nhấn chim
- **Da xanh cổ vịt khâu chỉ:** `#163C47` / viền `#0E2830` / sáng `#265866` / chỉ khâu `#A68A56` cách mép `4px` (**không đè chữ**).
- **Giấy ngà:** `#F3E7CE` / mép gập `#D6C19A` / mực `#2B1D12` & `#5C442D`.
- **Đá sáng hex:** Mặt trên `#E4D5B7` (Ta) & `#E2CEB8` (Địch), viền vát Ta `#496C75`, Địch `#7E473C`.
- **Đồng mờ & Đinh tán:** `#C29D59` / `#7E5F2A` / `#E8CD8C` (**cấm viền cyan phát sáng, hộp phẳng, khung vàng lặp**).
- **Đỏ rượu & Điểm nhấn chim duy nhất mỗi màn:** `#8B232C` / `#5A141A` (`03`: ruy-băng TopRight; `05`: dấu sáp khóa sách Inspector; `08`: ruy-băng TopLeft HUD).

### 2.2. Nhóm 1 — Lớp Nền (`[BG]`) & Thích ứng dọc `2:3` → `9:16` / `9:20` (Không kéo giãn)
- **Không** kéo giãn ảnh `1024×1536` (`2:3`).
- `BG-Sky-Static`: Gradient dọc `#3A6CAA → #7AAED8 → #D8E2EE → #AEC4D8` phủ full `0..H`.
- `BG-Mid-Parallax`: Dải kiến trúc hai bên cắt từ `CONCEPT-02` và scale **đồng dạng** `360 / 1024 = 0.3515625` (giữ nguyên tỉ lệ `1:1`), neo tại `y = SafeTop + 38` (`03/05`) hoặc `SafeTop + 44` (`08`).
- `SafeArea`: `9:16` (`360×640`) dùng `SafeTop = 0, SafeBottom = 0`; `9:20` (`360×800`) dùng `SafeTop = 24, SafeBottom = 16` với lớp da xanh cổ vịt bleed tràn sát mép `y=0..24` và `y=784..800`.

### 2.3. Nhóm 2 — Bảng 9-Slice (`[FIXED 9-SLICE]`)

| Thành phần UI | Kích thước nguồn (`px` @ 3x) | Kích thước đích @ `360` | 9-Slice `(L, R, B, T)` | `Unity Sprite.border (L, B, R, T)` | Ghi chú |
| :--- | :--- | :--- | :--- | :--- | :--- |
| `ui_leather_bar_top` | `256×114` | `360×38` (+bleed `24`) | `(24, 24, 18, 18)` | `(24, 18, 24, 18)` | `Sliced`, chỉ khâu cách mép `4px` @360 |
| `ui_leather_tray_bottom` | `256×256` | `360×166..186` | `(28, 28, 28, 28)` | `(28, 28, 28, 28)` | Bảo toàn nẹp đồng trên/dưới |
| `ui_parchment_scroll` | `320×220` | `204×112..140` | `(44, 44, 34, 38)` | `(44, 34, 44, 38)` | Thanh cuộn đồng hai đầu không giãn |
| `ui_parchment_strip` | `280×108` | `344×36..44` | `(32, 32, 16, 16)` | `(32, 16, 32, 16)` | Dải chip lọc `All / 1★..3★ / Hệ` |
| `ui_tome_open_book` | `512×320` | `344×172..204` | `(64, 64, 48, 48)` | `(64, 48, 64, 48)` | Giữ nguyên gáy sách giữa |
| `btn_brass_primary` | `220×112` | `106..130×44..46` | `(26, 26, 18, 18)` | `(26, 18, 26, 18)` | Đinh tán 2 đầu giữ tỉ lệ tròn |
| `btn_teal_secondary` | `180×96` | `40..76×28..42` | `(22, 22, 16, 16)` | `(22, 16, 22, 16)` | Nút phụ `Team A/B`, `Clear`, `x1/FX/RPL` |
| `card_frame_parchment` | `288×408` | `80..136×110..182` | `(24, 24, 36, 26)` | `(24, 36, 24, 26)` | Khóa dải viền & vách ngăn `UH/TH` |
| `hex_stone_ally / enemy` | `300×180` | `100×52..70` (`rx=56..58`) | **Fixed-Aspect** | `(0, 0, 0, 0)` | Không 9-slice, `PreserveAspect = true` |
| `seal_bird_ribbon / wax` | `96×128` / `96×96` | `28×38` / `28×28` | **Fixed-Aspect** | `(0, 0, 0, 0)` | Chỉ 1 instance mỗi màn |

### 2.4. Nhóm 3 — Phần động (`[DYNAMIC]`) & Dữ liệu thật từ Core
- **6 tướng thật ([HeroCatalog.cs](../../../Assets/Scripts/Core/Heroes/HeroCatalog.cs)):**
  - `HERO_01` **Aurelia** (`Earth • Vanguard • 3★`, `HP 140, ATK 24, BLK 32`, *Bastion Counter* / *Bastion Taunt* / *Citadel Sanctuary*)
  - `HERO_02` **Kaira** (`Earth • Breaker • 2★`, `HP 116, ATK 32, BLK 16`, *Fault Step* / *Terra Bloom* / *Tectonic Crush*)
  - `HERO_03` **Ignis** (`Fire • Pyromancer • 3★`, `HP 98, ATK 40, BLK 10`, *Ember Exploit* / *Solar Lance* / *Cinder Ruin*)
  - `HERO_04` **Nereia** (`Water • Tideweaver • 2★`, `HP 112, ATK 22, BLK 22`, *Mist Veil* / *Spring Tide* / *Tide Summon*)
  - `HERO_05` **Sylpha** (`Wind • Duelist • 3★`, `HP 104, ATK 36, BLK 14`, *Gale Tempo* / *Zephyr Cleave* / *Skyline Waltz*)
  - `HERO_06` **Vespera** (`Fire • Hexblade • 3★`, `HP 106, ATK 38, BLK 12`, *Hex Strike* / *Stupefy Hex* / *Eclipse Fang*)
  - Chân dung `hero_01..06.png` (`256×256`): crop nội khu `(44, 42, 168, 168)` bỏ viền cyan cũ, đóng khung tròn/vòm đồng mờ, giữ đỉnh đầu cách đáy `TopBar` ≥ `6px` (**không để tóc đè lên thanh trên**).
- **12 lá bài mẫu thật ([CardCatalog.cs](../../../Assets/Scripts/Core/Cards/CardCatalog.cs), [CardModels.cs](../../../Assets/Scripts/Core/Cards/CardModels.cs)):**
  - Ghép đôi `uh_01..12` (trên) + `th_01..12` (dưới). `Cost = Clamp(Max(UH.Cost, TH.Cost), 0, 2)`, `Stars = Max(UH.Star, TH.Star)`.
  - Ngọc Cost (trái trên), Sao (giữa trên), Hệ (phải trên), Tên bài (đáy) và mô tả Unit/Terrain **tách lớp hoàn toàn khỏi tranh bài**.
- **3 quái Quick Match thật ([EnemyModels.cs](../../../Assets/Scripts/Core/Battle/EnemyModels.cs)):**
  - `ENM_WISP` **Void Wisp** (`52/52`, Intent `ATK 9`), `ENM_KNIGHT` **Shadow Knight** (`86/86`, Intent `ATK 11`), `ENM_GOLEM` **Rune Golem** (`68/68`, Intent `ATK 8 +6B`).

---

## 3. Tách biệt 2 số đo mặt sân hex (`03 Squad` & `08 Battle`)

| Màn hình & Tỉ lệ | Thông số ô hex | **1. Kích thước thực mặt sân hex** *(cạnh ngoài ô trái → cạnh ngoài ô phải)* | **2. Vùng chứa bố cục** *(Board container / FX / Hitbox)* |
| :--- | :--- | :--- | :--- |
| `03 Squad` · `9:16` (`360×640`) | `rx=56, ry=29`, `W_hex=97px`, `colPitch=100px`, `rowPitch=45px` | **`296px / 360px` (`82.2%`)** (`x_left = 32`, `x_right = 328`) | **`332px`** (`x = 14 .. 346`, `y = 186 .. 402`) |
| `03 Squad` · `9:20` (`360×800`) | `rx=58, ry=35`, `W_hex=100px`, `colPitch=103px`, `rowPitch=54px` | **`306px / 360px` (`85.0%`)** (`x_left = 27`, `x_right = 333`) | **`332px`** (`x = 14 .. 346`, `y = 236 .. 500`) |
| `08 Battle` · `9:16` (`360×640`) | `rx=58, ry=26`, `W_hex=100px`, `colPitch=103px`, `rowPitch=40px` | **`306px / 360px` (`85.0%`)** (`x_left = 27`, `x_right = 333`) | **`332px`** (`x = 14 .. 346`, Địch `y=78..254`, Ta `y=280..460`) |
| `08 Battle` · `9:20` (`360×800`) | `rx=58, ry=29`, `W_hex=100px`, `colPitch=103px`, `rowPitch=46/48px` | **`306px / 360px` (`85.0%`)** (`x_left = 27`, `x_right = 333`) | **`332px`** (`x = 14 .. 346`, Địch `y=130..330`, Ta `y=362..574`) |

> **Xác nhận đo pixel thực tế trên ảnh xuất (`blueprint_08_battle_360_{9x16,9x20}.png`):** bề mặt đá hàng 3 ô đo từ mép trái tới mép phải đạt `305px` (mặt đá trong) + `2px` viền = **`307px` (`85.3%`)** ở `x = 27..333`, khớp chính xác mục tiêu `~306px (85.0%)`.

---

## 4. Bảng tọa độ chi tiết ở rộng `360` (`9:16` vs `9:20`)

### 4.1. Màn `03 Squad` (`Squad`)

**Phân bổ `+160px` ở `9:20` (`800 - 640`):** `+24px SafeTop` + `+16px SafeBottom` + `+28px Hero Spotlight` (`120→148px`) + `+68px 10-Hex Board` (`238→306px`) + `+20px Roster Tray` (`166→186px`) + `+6px BottomNav` (`64→70px`) − `2px` căn khe = `+160px`.

| Nhóm lớp | Thành phần | `9:16` (`360×640`) `(x, y, w, h)` | `9:20` (`360×800`) `(x, y, w, h)` | Ghi chú |
| :--- | :--- | :--- | :--- | :--- |
| `[SAFE AREA]` | Top / Bottom Bleed | `0 / 0` | `Top (0,0,360,24)` / `Bot (0,784,360,16)` | Leather bleed toàn chiều ngang |
| `[FIXED 9-SLICE]` | `TopBar` + nút `Back` | `(0, 0, 360, 38)` / `Back (10, 5, 36, 28)` | `(0, 24, 360, 38)` / `Back (10, 29, 36, 28)` | Hitbox Back `44×38` |
| `[DYNAMIC]` | Tiêu đề `Squad \| 3/3` | `(56, 7, 110, 24)` | `(56, 31, 110, 24)` | TMP trắng ngà + đồng sáng |
| `[SEAL-BIRD]` | Ruy-băng chim duy nhất | `(320, 0, 30, 38)` | `(320, 24, 30, 38)` | Điểm nhấn chim duy nhất của `03` |
| `[DYNAMIC]` | Chân dung lớn `HERO_01..06` | `(12, 46, 124, 114)` | `(12, 70, 124, 142)` | Cách đáy `TopBar` ≥ `6px`; tóc không chạm TopBar |
| `[FIXED 9-SLICE]` | Cuộn giấy ngà chỉ số | `(144, 46, 204, 112)` | `(144, 70, 204, 140)` | Tên, Hệ, Role, `★`, `HP/ATK/BLK`, Passive/Star |
| `[DYNAMIC]` | Nhãn hướng `Enemy side` | `(46, 166, 268, 16)` | `(46, 218, 268, 16)` | Phân định hàng trước `X=-1` |
| `[DYNAMIC]` | **Mặt sân thực `10` ô `3–2–3–2`** | **`(32, 188, 296, 207)` (`82.2%`)** | **`(27, 238, 306, 247)` (`85.0%`)** | Mép ngoài ô trái tới mép ngoài ô phải |
| `[DYNAMIC]` | **Vùng chứa bàn cờ & `3` huy hiệu** | `(14, 186, 332, 216)` | `(14, 236, 332, 264)` | `3` huy hiệu tròn `42×42` đặt giữa tâm ô |
| `[FIXED 9-SLICE]` | Khay da đáy `Roster Tray` | `(0, 410, 360, 166)` | `(0, 528, 360, 186)` | `6` tướng + nút hành động |
| `[DYNAMIC]` | `6` ô tướng `hero_01..06` | `(14, 424, 332, 66)` (`pitch=54`) | `(14, 542, 332, 78)` (`pitch=54`) | Tên + nhãn role `Tank/Brk/Pyro/Heal/Duel/Hex` (`10pt`) |
| `[FIXED 9-SLICE]` | `Team A / Team B / Clear / Confirm` | `y=514`: `(14,76), (96,76), (178,56), (242,106)` `h=42..44` | `y=644`: cùng `x, w, h` | Hitbox ≥ `44px` |
| `[FIXED 9-SLICE]` | `BottomNav` (`4` tab) | `(0, 576, 360, 64)` | `(0, 714, 360, 70)` | `Squad` active, không lặp chim |

---

### 4.2. Màn `05 Deck` (`Card Library`)

**Phân bổ `+160px` ở `9:20` (`800 - 640`):** `+24px SafeTop` + `+16px SafeBottom` + `+32px Open Tome Inspector` (`172→204px`) + `+8px Filter Strip` (`36→44px`) + `+74px Grid Tray` (`314→388px`) + `+6px BottomNav` (`64→70px`).
**Ngôn ngữ giao diện người chơi:** Đã loại bỏ hoàn toàn nhãn kỹ thuật nội bộ (`12x12 = 144`, `Showing 6/12`), thay bằng `"12 Cards"` trên TopBar và nút `"Custom Pair Studio • Tap 2 Halves to Combine"` ở chân lưới `9:20`.

| Nhóm lớp | Thành phần | `9:16` (`360×640`) `(x, y, w, h)` | `9:20` (`360×800`) `(x, y, w, h)` | Ghi chú |
| :--- | :--- | :--- | :--- | :--- |
| `[FIXED 9-SLICE]` | `TopBar` (`Card Library \| 12 Cards`) | `(0, 0, 360, 38)` | `(0, 24, 360, 38)` | Không lặp chim (chim ở dấu sáp Tome) |
| `[FIXED 9-SLICE]` | Bìa & 2 trang `Open Tome Inspector` | `(8, 42, 344, 172)` | `(8, 66, 344, 204)` | Trang trái `(14..178)`, trang phải `(180..342)` |
| `[DYNAMIC]` | Lá lớn Inspector (`Solar Zenith`) | `(26, 53, 126, 150)` | `(26, 77, 136, 182)` | Tách `Cost 2`, `★★★`, `Fire`, `uh_11`, `th_11`, Title |
| `[DYNAMIC]` | Thông tin tách lớp trang phải | `(182, 52, 150, 152)` | `(182, 76, 150, 184)` | `UNIT HALF` + `TERRAIN HALF` + gợi ý `Tap halves to swap pair` |
| `[SEAL-BIRD]` | Dấu sáp đỏ rượu khóa sách | `(324, 112, 28, 28)` | `(324, 152, 28, 28)` | Điểm nhấn chim duy nhất của `05` |
| `[FIXED 9-SLICE]` | Dải lọc `All / 1★..3★ / 4 Hệ` | `(8, 218, 344, 36)` | `(8, 274, 344, 44)` | Chip sao + 4 ngọc `Earth/Fire/Water/Wind` |
| `[FIXED 9-SLICE]` | Khay da lưới bài (`ScrollRect`) | `(8, 258, 344, 314)` | `(8, 322, 344, 388)` | Thanh cuộn bên phải `(342, y+14, 4, h-20)` |
| `[DYNAMIC]` | `6` lá trong lưới (`3×2`, cuộn `12` lá) | `w=96, h=138`, `x=24/132/240`, `y=270/418` | `w=96, h=152`, `x=24/132/240`, `y=334/498` | Giá/Sao/Hệ/Tên (`10pt`) tách hoàn toàn khỏi tranh |
| `[FIXED 9-SLICE]` | Nút `Custom Pair Studio` (9:20) | — (truy cập qua Inspector/Tab) | `(22, 662, 316, 36)` | `"Custom Pair Studio • Tap 2 Halves to Combine"` |
| `[FIXED 9-SLICE]` | `BottomNav` (`Deck` active) | `(0, 576, 360, 64)` | `(0, 714, 360, 70)` | Không gắn chim trên ruy-băng tab |

---

### 4.3. Màn `08 Battle` (`Battle`)

**Phân bổ `+160px` ở `9:20` (`800 - 640`, xóa hoàn toàn khoảng trống ~1/5 màn):** `+24px SafeTop` + `+16px SafeBottom` + `+28px Tower Horizon` (`38→66px`) + `+22px Enemy Board` (`182→204px`) + `+6px Divider/Toast` (`20→26px`) + `+32px Ally Board` (`184→216px`) + `+14px Hand` (`116→130px`) + `+6px Command Dock` (`58→64px`) + `+12px` khoảng đệm cân đối sân.

#### A. Bảng tọa độ `08 Battle` (`360×640` vs `360×800`)

| Nhóm lớp | Thành phần | `9:16` (`360×640`) `(x, y, w, h)` | `9:20` (`360×800`) `(x, y, w, h)` | Quy tắc chống che & chạm |
| :--- | :--- | :--- | :--- | :--- |
| `[TURN HUD]` | Thanh HUD trận trên cùng | `(0, 0, 360, 38)` | `(0, 24, 360, 38)` | Bleed `y=0..24` trên `9:20` |
| `[SEAL-BIRD]` | Ruy-băng chim duy nhất | `(8, 0, 24, 36)` | `(8, 24, 24, 36)` | Điểm nhấn chim duy nhất của `08` |
| `[TURN HUD]` | `Turn N • Player` & `Tower N` | `(38, 4, 126, 30)` | `(38, 28, 126, 30)` | `Turn 1 • Player` / `Tower 1 • Next: 2t` |
| `[TURN HUD]` | Cụm nút `x1` / `FX` / `RPL` / `SET` | `y=5, h=28`: `(168,40)`, `(212,44)`, `(260,44)`, `(308,44)` | `y=29, h=28`: cùng `x, w` | Hitbox dọc `38..44px` |
| `[BG]` | Vùng Tháp Địch (`Tower Horizon`) | `(112, 40, 152, 34)` | `(112, 64, 152, 62)` | Tách hẳn phía trên hàng `X=4` |
| `[DYNAMIC]` | **Mặt sân thực Địch `2–3–2–3`** | **`(27, 80, 306, 172)` (`85.0%`)** | **`(27, 132, 306, 196)` (`85.0%`)** | Mép ngoài ô trái `27` → phải `333`; hàng từ trên xuống: `X=4(2), X=3(3), X=2(2), X=1(3)` |
| `[DYNAMIC]` | **Vùng chứa Địch (Board/FX/Hitbox)** | `(14, 78, 332, 178)` (`pitch=40`) | `(14, 130, 332, 200)` (`pitch=46`) | Bao ngoài vùng chứa nút/Intent rìa |
| `[DYNAMIC]` | **Mốc tiếp đất quân (Pivot 3D)** | Tâm mặt trên mỗi ô `(cx, cy)` | Tâm mặt trên mỗi ô `(cx, cy)` | Giữ model 3D hiện tại; chân chạm `(cx, cy)` |
| `[DYNAMIC]` | Thanh HP Địch / Ta (`10pt`) | `(cx-29, cy+5, 58, 13)` | `(cx-29, cy+5, 58, 13)` | Nằm trong nửa dưới mặt ô hex, không che mặt 3D |
| `[INTENT]` | **Intent Địch (`ATK 9 / 11 / 8+6B`)** | `(cx+11, cy-23, 46..64, 14)` | `(cx+11, cy-23, 46..64, 14)` | Neo vai phải trên trong mặt ô → **không che mặt & tách HP hàng trên ≥ `4px`** |
| `[BLOCK]` | **Block thống nhất 1 chỗ (Khiên + Số)** | `(hp.x-9, hp.y-2, 22, 20)` | `(hp.x-9, hp.y-2, 22, 20)` | Snap sát mép trái HP bar; ẩn khi `Block=0`, không lặp số |
| `[FX ZONE]` | **1. Dải Status/Stack dưới unit** | `(cx-30, cy+20, 60, 13)` | `(cx-30, cy+20, 60, 13)` | `COVER 2`, `HASTE 2` dưới thanh HP |
| `[FX ZONE]` | **2. Hành lang Divider / Toast / Drag Banner** | `(20, 258, 320, 20)` | `(20, 332, 320, 26)` | Hiện Toast lượt `0.9s` hoặc Drag Preview Banner |
| `[FX ZONE]` | **3. Đường ngắm Bezier & Viền sáng Hex** | Trên toàn mặt sân `(14..346, 78..460)` | Trên toàn mặt sân `(14..346, 130..574)` | Kéo bài từ tay lên hex/unit mục tiêu |
| `[FX ZONE]` | **4. Số Sát thương / Hồi máu nổi** | `(cx-42, cy-18, 28, 15)` | `(cx-42, cy-18, 28, 15)` | Lệch trái trên, tránh pill `[INTENT]` bên phải |
| `[DYNAMIC]` | **Mặt sân thực Ta `3–2–3–2`** | **`(27, 282, 306, 172)` (`85.0%`)** | **`(27, 366, 306, 202)` (`85.0%`)** | `X=-1(3), X=-2(2), X=-3(3), X=-4(2)` |
| `[DYNAMIC]` | **Vùng chứa Ta (Board/FX/Hitbox)** | `(14, 280, 332, 180)` (`pitch=40`) | `(14, 364, 332, 212)` (`pitch=48`) | `3` tướng mẫu: Aurelia `(-1,0)`, Ignis `(-2,-1)`, Sylpha `(-3,0)` |
| `[DYNAMIC]` | **Tay bài `4` lá (`UH + TH` tách lớp)** | `y=466, w=80, h=110`, `x=10,96,182,268` | `y=588, w=82, h=122`, `x=10,96,182,268` | Kéo lên `>= 28px` để ngắm mục tiêu |
| `[DRAW/DISCARD]` | **Nọc rút (`Draw`)** | `(8, 588, 48, 46)` | `(8, 729, 48, 46)` | Hitbox `48×46 >= 44×44`; mở `Pile Viewer (Draw)` |
| `[DRAW/DISCARD]` | **Nọc bỏ (`Discard`)** | `(64, 588, 48, 46)` | `(64, 729, 48, 46)` | Cách `Draw` `8px`, cách `End Turn` **`110px`** |
| `[DYNAMIC]` | **Ngọc Năng lượng (`Energy 3/3`)** | `(150, 586, 52, 50)` | `(150, 727, 52, 50)` | Tâm `(176, dockCenter)` |
| `[FIXED 9-SLICE]` | **Nút `End Turn`** | `(222, 588, 130, 46)` | `(222, 729, 130, 46)` | Vát đồng mờ, cách `Discard` `110px` |

#### B. Đặc tả 3 Popup / Trạng thái phụ liên quan `08 Battle`

| Popup / Trạng thái | Kích hoạt | `9:16` (`360×640`) `(x, y, w, h)` | `9:20` (`360×800`) `(x, y, w, h)` | Cấu trúc & chất liệu |
| :--- | :--- | :--- | :--- | :--- |
| **1. `Deploy` Bar (`Reset / Ready`)** | Pha tiền trận (trước Turn 1) | Tray: `(0, 516, 360, 124)`<br>Reset: `(14, 588, 108, 44)`<br>Ready: `(132, 588, 214, 44)` | Tray: `(0, 646, 360, 138)` (+16 bleed)<br>Reset: `(14, 728, 108, 44)`<br>Ready: `(132, 728, 214, 44)` | Giữ lộ toàn bộ mặt sân `20 hex` (`306px`) để kéo thả quân `hero_01..06` |
| **2. `Card Detail` Popup** | Chạm giữ / tap xem chi tiết lá bài | Backdrop: `(0, 0, 360, 640)`<br>Modal: `(24, 136, 312, 348)`<br>Close: `(296, 144, 44, 44)` | Backdrop: `(0, 0, 360, 800)`<br>Modal: `(24, 196, 312, 384)`<br>Close: `(296, 204, 44, 44)` | Khung `Open Tome / Parchment` `[FIXED 9-SLICE]`, tách rõ `UH` vs `TH`, `Cost/Stars`, mục tiêu |
| **3. `Pile Viewer` (`Draw / Discard`)** | Tap `Draw (48×46)` hoặc `Discard (48×46)` | Backdrop: `(0, 0, 360, 640)`<br>Modal: `(16, 80, 328, 476)`<br>Tabs `Draw/Disc`: `h=40` tại `y=92`<br>Grid `3` cột: `(28, 140, 304, 356)`<br>Close: `(120, 504, 120, 44)` | Backdrop: `(0, 0, 360, 800)`<br>Modal: `(16, 108, 328, 576)`<br>Tabs `Draw/Disc`: `h=40` tại `y=120`<br>Grid `3` cột: `(28, 168, 304, 456)`<br>Close: `(120, 632, 120, 44)` | Khung da xanh cổ vịt `[FIXED 9-SLICE]`, lưới cuộn `3` cột `w=92` |

---

## 5. Checklist nghiệm thu REWORK `v05`
- [x] Mặt sân thực `08 Battle` (và `03 Squad 9:20`) đạt **`306px / 360px` (`85.0%`)** đo từ mép ngoài ô trái (`x=27`) tới mép ngoài ô phải (`x=333`), kiểm chứng pixel trên PNG (`305px` mặt đá + `2px` viền = `307px`).
- [x] Tách biệt rõ 2 số đo trong `manifest.md`: **kích thước thực mặt sân hex (`296–306px`)** vs **vùng chứa bố cục (`332px`)**.
- [x] Phe Địch `2–3–2–3` (`X=4(2), X=3(3), X=2(2), X=1(3)`), Phe Ta `3–2–3–2`, quân giữ đúng tâm mặt ô, Intent/HP/Block/FX/Tower không chồng lấn.
- [x] Đã loại bỏ chữ kỹ thuật nội bộ (`12x12 = 144`, `Showing 6/12`) khỏi giao diện người chơi trên `05 Deck`, thay bằng `"Custom Pair Studio • Tap 2 Halves to Combine"`.
- [x] Nâng cỡ chữ tất cả nhãn nhỏ & annotation lên `10pt+`, kiểm tra trực quan toàn bộ 7 ảnh ở `1:1` (`360px`) bằng `read_file`.
- [x] Dùng `100%` liên kết markdown tương đối trong `manifest.md`.
