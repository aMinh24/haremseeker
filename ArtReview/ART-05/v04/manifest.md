# ART-05 v04 · Preview & 9-Slice Compositing Calibration Manifest

Bổ sung v04 (chỉ gồm `2` ảnh preview `9:16` & `9:20` và file `manifest.md` này; **không tạo lại hay sao chép bộ PNG sprite**, dùng trực tiếp toàn bộ 11 sprite đã đạt tại `../v03/`). Khắc phục toàn bộ lỗi ghép 9-slice ở v03.

## 1. Tham chiếu Sprite nguồn (`../v03/`)

- `../v03/btn_end_turn_hex_normal.png`, `../v03/btn_end_turn_hex_pressed.png`, `../v03/btn_end_turn_hex_disabled.png` (`384×300`, `Simple + PreserveAspect`)
- `../v03/orb_energy_bg.png` (`384×384`, `Simple + PreserveAspect`)
- `../v03/drop_card_cost.png` (`256×320`, `Simple + PreserveAspect`)
- `../v03/hud_hp_frame_ally.png`, `../v03/hud_hp_frame_enemy.png` (`640×112`, 9-slice borders `(72, 72, 26, 26)`)
- `../v03/hud_hp_fill_ally.png`, `../v03/hud_hp_fill_enemy.png` (`384×64`, `Filled Horizontal`)
- `../v03/badge_block_shield.png` (`256×256`, `Simple + PreserveAspect`)
- `../v03/pill_intent_bg.png` (`384×112`, 9-slice borders `(64, 64, 24, 24)`)
- Thành phần dùng chung từ `Assets/Art/UI/`: `panel_top_bar.png` (`(48, 48, 18, 18)`), `panel_bottom_dock.png` (`(40, 40, 22, 22)`), `panel_navy_gold_frame.png` (`(168, 168, 168, 168)`).

## 2. Thông số 9-slice & Thứ tự lớp bắt buộc cho `HS-04` (`UI-08`)

> Quy tắc Unity UI khi thu 9-slice cho hộp nhỏ/vừa: luôn giữ nguyên `Sprite.border` gốc `(L, R, B, T)` trong `.meta`, chỉ tăng `Image.pixelsPerUnitMultiplier` (`ppu`) sao cho góc đích `(L/ppu + R/ppu) <= 65% bề rộng đích` và `(B/ppu + T/ppu) <= 65% chiều cao đích`.

| Thành phần (`UI-08`) | Sprite | Kích thước mẫu trên `540px` | `pixelsPerUnitMultiplier` | Padding lọt lòng / căn chữ |
|---|---|---:|---:|---|
| Thanh trên (`TopBar`) | `panel_top_bar` | `532×56` (Unity ref `1064×112`) | `2.0` (`1.0` ở ref 1080) | Căn chữ cách mép trái/phải `≥ 24px` (`≥ 48px` ở ref 1080), không chạm kim cương góc |
| Khung dock đáy (`BottomDock`) | `panel_bottom_dock` | `540×228` (`9:16`) / `540×258` (`9:20`) | `2.2` (`1.1` ở ref 1080) | Kim cương trang trí nằm sát biên `≤ 10px`, tách hẳn khối `DECK`/`DISC` |
| Hộp `DECK` / `DISC` | `panel_navy_gold_frame` | `60×52` (ref `120×104`) | `8.0` (`4.0` ở ref 1080) | Góc vát vàng `21px`, khung bao trọn chữ `DECK`/`DISC` + số |
| Khung HP hai phe | `hud_hp_frame_ally` / `enemy` | `158–160×30` (ref `316–320×60`) | `3.0` (`1.5` ở ref 1080) | Lớp 1 (Backplate đục) — đầu viền mỗi bên chiếm `dl = 24px`, trên/dưới `dt/db = 9px` |
| Lõi thanh HP (`HpFill`) | `hud_hp_fill_ally` / `enemy` | Cắt đúng lọt lòng `108×12` | `Filled Horizontal` | **Lớp 2 (nằm TRÊN Backplate)**: `offsetMin = (dl+2, db)`, `offsetMax = (-(dr+2), -dt)` -> giữ nguyên đầu trái/phải trong lòng rãnh tối ở cả **10% / 50% / 100%** |
| Chữ thanh HP + Block | `TMP` + `badge_block_shield` | Chữ `10pt` có outline + Shield `26×26` | `PreserveAspect` | **Lớp 3 & 4** trên cùng -> tương phản cao trên cả phần fill lẫn lòng tối |
| Nền Intent (`ATK` / `BLK`) | `pill_intent_bg` | `116×30` (ref `232×60`) | `2.6` (`1.3` ở ref 1080) | Căn icon + chữ gọn trong lòng pill |

## 3. Kiểm chứng ảnh `v04`

- `preview_battle_hud_9x16_v04.png` (`540×960`) và `preview_battle_hud_9x20_v04.png` (`540×1200`): cả **6 thanh HP** hiển thị rõ mức **`10% / 50% / 100%`** nằm hoàn toàn giữa hai đầu viền vàng/đồng, **`DECK` / `DISC`** nằm trọn trong khung `panel_navy_gold_frame` tách khỏi trang trí dock, **4 lá bài thật `ART-04`** + **nút lục giác `END / TURN` v02** không đè nhau ở cả hai tỷ lệ.
