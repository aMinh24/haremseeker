# ART-05 v01 · UI-08 Battle HUD & UI-05 Card Cost Textures Manifest

Mục tiêu: Sản xuất bộ texture HUD chiến đấu (`UI-08`) và giọt chi phí thẻ (`UI-05`) đối chiếu `05-ui-battle-hud-portrait.jpg` và `03-ui-deck-library-portrait.jpg`. Toàn bộ file PNG RGBA 32-bit lưu tại `ArtReview/ART-05/v01/` với cạnh dài `≥256px`, không bake chữ, số hoặc mức máu; không sửa Unity.

## 1. Danh sách file bàn giao (`ArtReview/ART-05/v01/`)

| File nguồn (`ArtReview/ART-05/v01/`) | Thành phần | Kích thước (px) | 9-slice `(L, R, B, T)` | Đích tích hợp dự kiến (`HS-04` / `UI-TEX-01`) | Ghi chú tương phản & sử dụng |
|---|---|---:|---|---|---|
| `orb_energy_bg.png` | Orb Energy xanh | `384×384` | `(0,0,0,0)` (`Simple + PreserveAspect`) | `Assets/Art/UI/Battle/orb_energy_bg.png` | Viền vàng kim chạm khắc, tâm sapphire tối `#0B1A33` đọc rõ số trắng `3/3` |
| `drop_card_cost.png` | Giọt chi phí thẻ | `256×320` | `(0,0,0,0)` (`Simple + PreserveAspect`) | `Assets/Art/UI/Cards/drop_card_cost.png` | Viền vàng góc vát, tâm lam tối nổi bật số chi phí (`0`, `1`, `2`) ở góc trên-trái thẻ |
| `btn_end_turn_normal.png` | Nút End Turn (Normal) | `512×160` | `(104, 104, 34, 34)` (`pixelsPerUnitMultiplier ≈ 2.2–2.8`) | `Assets/Art/UI/Battle/btn_end_turn_normal.png` | Tinh thể lục giác cyan sáng viền vàng + kim cương 2 đầu |
| `btn_end_turn_pressed.png` | Nút End Turn (Pressed) | `512×160` | `(104, 104, 34, 34)` | `Assets/Art/UI/Battle/btn_end_turn_pressed.png` | Tối/lõm + bóng đổ mép trên rõ rệt khi giữ/nhấn |
| `btn_end_turn_disabled.png` | Nút End Turn (Disabled) | `512×160` | `(104, 104, 34, 34)` | `Assets/Art/UI/Battle/btn_end_turn_disabled.png` | Khử bão hòa + giảm alpha `62%` khi hết lượt |
| `hud_hp_frame_ally.png` | Khung thanh HP phe ta | `640×112` | `(72, 72, 26, 26)` | `Assets/Art/UI/Battle/hud_hp_frame_ally.png` | Rãnh navy tối `#0A1426`, viền vàng-đồng + kim cương cyan 2 đầu |
| `hud_hp_frame_enemy.png` | Khung thanh HP phe địch | `640×112` | `(72, 72, 26, 26)` | `Assets/Art/UI/Battle/hud_hp_frame_enemy.png` | Rãnh đỏ thẫm `#160B16`, viền đồng-thép tối + kim cương ruby 2 đầu |
| `hud_hp_fill_ally.png` | Lõi thanh HP phe ta | `384×64` | `(0,0,0,0)` (`Filled Horizontal`) | `Assets/Art/UI/Battle/hud_hp_fill_ally.png` | Dải xanh ngọc-cyan nổi bật trên nền rãnh tối ở 10%/50%/100% |
| `hud_hp_fill_enemy.png` | Lõi thanh HP phe địch | `384×64` | `(0,0,0,0)` (`Filled Horizontal`) | `Assets/Art/UI/Battle/hud_hp_fill_enemy.png` | Dải đỏ thẫm rực rõ tương phản cao với chữ trắng |
| `badge_block_shield.png` | Huy hiệu Block/Giáp | `256×256` | `(0,0,0,0)` (`Simple + PreserveAspect`) | `Assets/Art/UI/Battle/badge_block_shield.png` | Khiên bạc-băng viền vàng, lòng khiên navy tối dễ đọc chỉ số Block |
| `pill_intent_bg.png` | Nền badge Intent địch | `384×112` | `(64, 64, 24, 24)` | `Assets/Art/UI/Battle/pill_intent_bg.png` | Pill tối viền vàng nhấn ánh đỏ-cam cho icon & chỉ số Intent |

## 2. Tái dùng từ bộ có sẵn (`Assets/Art/UI/`)

- Tái dùng `card_frame_1star.png`, `card_frame_2star.png`, `card_frame_3star.png` (`Assets/Art/UI/Cards/`) cùng `ico_intent_atk.png`, `ico_intent_blk.png`, `ico_elem_*`, `btn_navy_gold_*`, `pill_status_dark` (từ `ART-02`).

## 3. Bảng kiểm mẫu (`preview_battle_hud_9x16_9x20_v01.png`)

- Ghép trên nền trời `ArtReview/ART-01/bg_battle_sky_v01.png` cùng bộ tranh `ART-04/v01` ở cả **`540×960` (`9:16`)** và **`540×1200` (`9:20`)**:
  - Kiểm tra **HP 10% / 50% / 100%** ở cả phe ta và phe địch + chỉ số `ATK/BLK` trong `pill_intent_bg` + chỉ số Block trong `badge_block_shield`.
  - Kiểm tra **`orb_energy_bg` với số `3/3`**, **`drop_card_cost` với `1`, `2`, `0`** trên góc trên-trái 3 lá bài thật (`Ember Strike`, `Solar Zenith`, `Star Conduit`) không che tranh hay lấn tiêu đề.
  - Kiểm tra **3 trạng thái nút End Turn (`Normal` / `Pressed` / `Disabled`)** cắt 9-slice đúng `pixelsPerUnitMultiplier` giữ rõ thân tinh thể cyan và 2 đầu kim cương.
