# ART-05 v03 · UI-08 Battle HUD & UI-05 Card Cost Textures Manifest (REWORK v03)

Bổ sung v03 (giữ nguyên toàn bộ `ArtReview/ART-05/v01/` và `v02/`): giữ nguyên nút lục giác gần vuông 3 trạng thái và bố cục 4 lá bài đạt ở v02, **sửa hiển thị 6 thanh HP hai phe (`10% / 50% / 100%`)** bằng thứ tự ghép lớp đúng (fill xanh/đỏ nằm **TRÊN** lòng tối của khung HP, cắt gọn trong rãnh, chữ trắng đọc rõ trên mọi mức HP) và **thay toàn bộ thanh trên / dock dưới / `DECK` / `DISC` bằng texture `panel_top_bar`, `panel_bottom_dock`, `pill_status_dark`**. Không sửa Unity.

## 1. Thứ tự lớp thanh HP bắt buộc cho `HS-04` (`UI-08`)

> Lưu ý tích hợp Unity UI: `hud_hp_frame_ally.png` & `hud_hp_frame_enemy.png` có lòng rãnh navy/đỏ sẫm **đục** đóng vai trò nền rãnh chưa đầy, nên bắt buộc xếp thứ tự con (Sibling Index) từ dưới lên trên như sau:
1. **Lớp 1 (`FrameBackplate`, dưới cùng):** `Image` dùng `hud_hp_frame_ally` hoặc `hud_hp_frame_enemy` (`Sliced`, borders `72, 72, 26, 26`, `pixelsPerUnitMultiplier ≈ 2.2`).
2. **Lớp 2 (`HpFill`, nằm TRÊN `FrameBackplate`):** `Image` dùng `hud_hp_fill_ally` hoặc `hud_hp_fill_enemy` (`Filled Horizontal`), Neo lọt lòng rãnh (`offsetMin/Max` co vào `~10.5%` ngang mỗi đầu, `~24%` dọc trên/dưới) để dải fill xanh ngọc / đỏ rực hiển thị trọn vẹn mức `10% / 50% / 100%` trên nền tối mà không chạm viền kim cương hai đầu.
3. **Lớp 3 (`HpLabel`, nằm TRÊN `HpFill`):** `TMP` chữ trắng `#FFFFFF` có `outline` đậm (`#040A14`) đọc rõ cả trên phần đầy lẫn phần rãnh tối.
4. **Lớp 4 (`BlockBadge`, góc khung):** `badge_block_shield` (`PreserveAspect`) + chỉ số Block chữ trắng viền đậm.

## 2. Danh sách file & nguồn gốc (`ArtReview/ART-05/v03/`)

| File (`ArtReview/ART-05/v03/`) | Nguồn | Kích thước (px) | 9-slice `(L, R, B, T)` | Đích dự kiến (`HS-04`) |
|---|---|---:|---|---|
| `btn_end_turn_hex_normal.png` | Tái dùng từ `v02` | `384×300` | `(0,0,0,0)` (`Simple + PreserveAspect`) | `Assets/Art/UI/Battle/` |
| `btn_end_turn_hex_pressed.png` | Tái dùng từ `v02` | `384×300` | `(0,0,0,0)` (`Simple + PreserveAspect`) | `Assets/Art/UI/Battle/` |
| `btn_end_turn_hex_disabled.png` | Tái dùng từ `v02` | `384×300` | `(0,0,0,0)` (`Simple + PreserveAspect`) | `Assets/Art/UI/Battle/` |
| `orb_energy_bg.png` | Tái dùng từ `v01/v02` | `384×384` | `(0,0,0,0)` (`Simple + PreserveAspect`) | `Assets/Art/UI/Battle/` |
| `drop_card_cost.png` | Tái dùng từ `v01/v02` | `256×320` | `(0,0,0,0)` (`Simple + PreserveAspect`) | `Assets/Art/UI/Cards/` |
| `hud_hp_frame_ally.png` | Tái dùng từ `v01/v02` | `640×112` | `(72, 72, 26, 26)` (Lớp 1 Backplate) | `Assets/Art/UI/Battle/` |
| `hud_hp_frame_enemy.png` | Tái dùng từ `v01/v02` | `640×112` | `(72, 72, 26, 26)` (Lớp 1 Backplate) | `Assets/Art/UI/Battle/` |
| `hud_hp_fill_ally.png` | Tái dùng từ `v01/v02` | `384×64` | `(0,0,0,0)` (`Filled Horizontal`, Lớp 2 trên nền tối) | `Assets/Art/UI/Battle/` |
| `hud_hp_fill_enemy.png` | Tái dùng từ `v01/v02` | `384×64` | `(0,0,0,0)` (`Filled Horizontal`, Lớp 2 trên nền tối) | `Assets/Art/UI/Battle/` |
| `badge_block_shield.png` | Tái dùng từ `v01/v02` | `256×256` | `(0,0,0,0)` (Lớp 4 góc khung) | `Assets/Art/UI/Battle/` |
| `pill_intent_bg.png` | Tái dùng từ `v01/v02` | `384×112` | `(64, 64, 24, 24)` | `Assets/Art/UI/Battle/` |
| `preview_battle_hud_9x16_v03.png` | Bảng kiểm mẫu mới v03 (`540×960`) | `540×960` | — | Kiểm chứng `9:16` |
| `preview_battle_hud_9x20_v03.png` | Bảng kiểm mẫu mới v03 (`540×1200`) | `540×1200` | — | Kiểm chứng `9:20` |
| `preview_end_turn_states_v03.png` | Tái dùng từ `v02` | `820×420` | — | Đối chiếu 3 trạng thái & 3-star cost |

> Thanh trên cùng (`panel_top_bar`), nền dock dưới (`panel_bottom_dock`) và hai nút `DECK` / `DISC` (`pill_status_dark`) tái dùng trực tiếp từ `Assets/Art/UI/`, không dùng ô màu phẳng.
