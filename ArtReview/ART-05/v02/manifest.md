# ART-05 v02 · UI-08 Battle HUD & UI-05 Card Cost Textures Manifest (REWORK v02)

Bổ sung v02 (giữ nguyên toàn bộ `ArtReview/ART-05/v01/`): khắc phục nút `End Turn` quá ngang ở v01 bằng **nút lục giác gọn gần vuông (`384×300`, 3 trạng thái)** hỗ trợ chữ động **2 dòng `END / TURN`**, dựng lại hai ảnh kiểm mẫu `540×960` (`9:16`) và `540×1200` (`9:20`) với **4 lá bài thật (`ART-04` + khung sao thật)**, **giọt chi phí không đè sao hay tên bài**, **nút `End Turn` không chạm bài**, kèm **`DECK` / `DISC` và `orb Energy` (`3/3`)**. Không sửa Unity.

## 1. Bảng thành phần bàn giao & nguồn gốc (`ArtReview/ART-05/v02/`)

| File (`ArtReview/ART-05/v02/`) | Nguồn | Kích thước (px) | 9-slice `(L, R, B, T)` | Đích dự kiến (`HS-04`) | Ghi chú nghiệm thu |
|---|---|---:|---|---|---|
| `btn_end_turn_hex_normal.png` | **Mới v02** (ImageGen cyan-gold hex + RGBA extraction) | `384×300` | `(0,0,0,0)` (`Simple + PreserveAspect`) | `Assets/Art/UI/Battle/btn_end_turn_hex_normal.png` | Lục giác gọn gần vuông (`1.28:1`), tâm xanh lam sâu đọc rõ chữ trắng 2 dòng `END\nTURN`, không bake chữ |
| `btn_end_turn_hex_pressed.png` | **Mới v02** (dẫn xuất nhấn tối/lõm từ `btn_end_turn_hex_normal`) | `384×300` | `(0,0,0,0)` (`Simple + PreserveAspect`) | `Assets/Art/UI/Battle/btn_end_turn_hex_pressed.png` | Co ~94%, dìm sáng & đổ bóng mép trên rõ rệt khi nhấn/giữ |
| `btn_end_turn_hex_disabled.png` | **Mới v02** (dẫn xuất khóa khử bão hòa từ `btn_end_turn_hex_normal`) | `384×300` | `(0,0,0,0)` (`Simple + PreserveAspect`) | `Assets/Art/UI/Battle/btn_end_turn_hex_disabled.png` | Khử bão hòa lam-xám + giảm alpha `72%` khi khóa / lượt địch |
| `orb_energy_bg.png` | **Tái dùng đạt** từ `ArtReview/ART-05/v01/orb_energy_bg.png` | `384×384` | `(0,0,0,0)` (`Simple + PreserveAspect`) | `Assets/Art/UI/Battle/orb_energy_bg.png` | Viền vàng chạm khắc, tâm sapphire tối nổi bật `3/3` |
| `drop_card_cost.png` | **Tái dùng đạt** từ `ArtReview/ART-05/v01/drop_card_cost.png` | `256×320` | `(0,0,0,0)` (`Simple + PreserveAspect`) | `Assets/Art/UI/Cards/drop_card_cost.png` | Giọt chi phí góc trên-trái (~20.5% bề rộng thẻ), không đè cụm sao giữa hay tiêu đề thẻ |
| `hud_hp_frame_ally.png` | **Tái dùng đạt** từ `ArtReview/ART-05/v01/hud_hp_frame_ally.png` | `640×112` | `(72, 72, 26, 26)` | `Assets/Art/UI/Battle/hud_hp_frame_ally.png` | Khung HP phe ta + 2 đầu kim cương cyan |
| `hud_hp_frame_enemy.png` | **Tái dùng đạt** từ `ArtReview/ART-05/v01/hud_hp_frame_enemy.png` | `640×112` | `(72, 72, 26, 26)` | `Assets/Art/UI/Battle/hud_hp_frame_enemy.png` | Khung HP phe địch + 2 đầu kim cương ruby |
| `hud_hp_fill_ally.png` | **Tái dùng đạt** từ `ArtReview/ART-05/v01/hud_hp_fill_ally.png` | `384×64` | `(0,0,0,0)` (`Filled Horizontal`) | `Assets/Art/UI/Battle/hud_hp_fill_ally.png` | Dải xanh ngọc tương phản cao ở `10% / 50% / 100%` |
| `hud_hp_fill_enemy.png` | **Tái dùng đạt** từ `ArtReview/ART-05/v01/hud_hp_fill_enemy.png` | `384×64` | `(0,0,0,0)` (`Filled Horizontal`) | `Assets/Art/UI/Battle/hud_hp_fill_enemy.png` | Dải đỏ thẫm rực rõ ở `10% / 50% / 100%` |
| `badge_block_shield.png` | **Tái dùng đạt** từ `ArtReview/ART-05/v01/badge_block_shield.png` | `256×256` | `(0,0,0,0)` (`Simple + PreserveAspect`) | `Assets/Art/UI/Battle/badge_block_shield.png` | Khiên bạc-băng đọc rõ số Block (`8`, `12`, `14`, `18`) |
| `pill_intent_bg.png` | **Tái dùng đạt** từ `ArtReview/ART-05/v01/pill_intent_bg.png` | `384×112` | `(64, 64, 24, 24)` | `Assets/Art/UI/Battle/pill_intent_bg.png` | Nền badge Intent (`ATK 14`, `BLK 10`, `ATK 18`) |

## 2. Kiểm tra bố cục mẫu 9:16 & 9:20

- `preview_battle_hud_9x16_v02.png` (`540×960`) và `preview_battle_hud_9x20_v02.png` (`540×1200`):
  - **4 lá bài thật (`Ember Strike`, `Solar Zenith`, `Bastion Step`, `Star Conduit`)** lấy nguyên tranh `UH/TH` từ `ArtReview/ART-04/v01/` + khung `card_frame_1/2/3star.png` xếp gọn vùng giữa (`x = 76..451`).
  - **Cột trái**: `orb_energy_bg` (`3/3`) + nút `DECK` (`8`).
  - **Cột phải**: nút lục giác `btn_end_turn_hex_normal` với chữ động 2 dòng `END / TURN` (`x = 458..534`, cách lá thứ 4 sạch sẽ `7px`, không chạm bài) + nút `DISC` (`2`).
  - **Drop chi phí thẻ**: neo gọn góc trên-trái (`~20.5%` rộng thẻ), **không đè cụm sao** ở đỉnh giữa và **không đè tên thẻ** nằm trong ruy-băng bên dưới.
- `preview_end_turn_states_v02.png`: đối chiếu trực tiếp 3 trạng thái `NORMAL` / `PRESSED` / `DISABLED` với chữ động 2 dòng `END / TURN` và phóng to lá 3 sao `Solar Zenith` kiểm tra góc giọt chi phí.
