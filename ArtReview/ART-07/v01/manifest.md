# ART-07 Manifest — Power & Camp Icons (`v01`)

- **Phạm vi:** `UI-06` (thanh Power 4 slot), `UI-07a` (chọn 1/3 Power), `UI-07b` (Camp hồi máu / xóa bài). Không sửa Unity.
- **Định dạng:** Tất cả 8 icon xuất riêng lẻ dạng **RGBA PNG `384×384`**, nền trong suốt sạch (`alpha_min=0`), không chữ/số/nút bake sẵn.
- **Tài nguyên đối chiếu ghép mẫu:** `ArtReview/ART-01/bg_battle_sky_v01.png`, `Assets/Art/UI/Panels/{panel_top_bar, panel_navy_gold_frame, selection_glow_cyan}.png`, `Assets/Art/UI/Buttons/{btn_gold_cta_normal, btn_navy_gold_normal}.png`, `Assets/Art/UI/Icons/ico_lock.png`, `Assets/Art/UI/Portraits/hero_01..03.png`.

## Bảng ánh xạ `ID → File → Đích`

| ID (DEMO-01 §6 / UI-07) | Tên Power / Lựa chọn | File nguồn (`ArtReview/ART-07/v01/`) | Kích thước & Alpha | Đích UI / Task tích hợp |
|---|---|---|---|---|
| `PWR_TERRA_GUARD` | Terra Guard | `pwr_terra_guard.png` | `384×384` RGBA | `UI-06` Top Bar Slot (`32–42px`) & `UI-07a` Power Card (`HS-07`) |
| `PWR_VENOM_SPARK` | Venom Spark | `pwr_venom_spark.png` | `384×384` RGBA | `UI-06` Top Bar Slot & `UI-07a` Power Card (`HS-07`) |
| `PWR_QUICK_DRAW` | Quick Draw | `pwr_quick_draw.png` | `384×384` RGBA | `UI-06` Top Bar Slot & `UI-07a` Power Card (`HS-07`) |
| `PWR_DIAL_ECHO` | Dial Echo | `pwr_dial_echo.png` | `384×384` RGBA | `UI-06` Top Bar Slot & `UI-07a` Power Card (`HS-07`) |
| `PWR_FIRST_SHIELD` | First Shield | `pwr_first_shield.png` | `384×384` RGBA | `UI-06` Top Bar Slot & `UI-07a` Power Card (`HS-07`) |
| `PWR_TOWER_SYNC` | Tower Sync | `pwr_tower_sync.png` | `384×384` RGBA | `UI-06` Top Bar Slot & `UI-07a` Power Card (`HS-07`) |
| `CAMP_HEAL` | Rest (+30% Max HP) | `camp_heal.png` | `384×384` RGBA | `UI-07b` Camp Choice Card 1 (`HS-07`) |
| `CAMP_REMOVE` | Remove Card (-1 Deck) | `camp_remove.png` | `384×384` RGBA | `UI-07b` Camp Choice Card 2 (`HS-07`) |

## Ảnh ghép kiểm mẫu (dùng UI texture đã duyệt)

- `preview_art07_9x16_v01.png` (`540×960`): Thanh `UI-06` với 4 slot Power nhỏ (`32px`), modal chọn 1/3 Power (Normal / Selected viền cyan / Locked mờ kèm `ico_lock`), dải kiểm tra cả 6 icon ở cỡ `42px`, và khung `UI-07b` 2 thẻ Camp (`Rest` / `Remove Card`).
- `preview_art07_9x20_v01.png` (`540×1200`): Bố cục đầy đủ tỷ lệ màn dài `9:20` giữ vùng an toàn hai mép.
