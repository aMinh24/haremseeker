# ART-06 v01 · UI-08 14 Status Icons Manifest

Mục tiêu: Giao đủ **14 icon trạng thái PNG RGBA (`≥256×256`)** theo `DEMO-01 §7`, đối chiếu `05-ui-battle-hud-portrait.jpg` và `ART-05 v04` tại `ArtReview/ART-06/v01/` — không bake chữ/số, hình dáng (silhouette) phân biệt rõ khi khử màu ở `24px` và `36px`. `BombTrap` gắn trên ô hex; `13` trạng thái còn lại gắn đơn vị. Không sửa Unity/model.

## 1. Bảng ánh xạ ID → Nguồn → Đích (`ArtReview/ART-06/v01/`)

| ID trạng thái (`DEMO-01 §7`) | Gắn vào | Nguồn sản xuất | File nguồn (`ArtReview/ART-06/v01/`) | Kích thước (px) | Đích dự kiến (`HS-05`) | Hình dáng (Silhouette) phân biệt khi khử màu |
|---|---|---|---|---:|---|---|
| `Block` | Đơn vị | Tái dùng từ `ART-05/v03/badge_block_shield.png` | `status_block.png` | `256×256` | `Assets/Art/UI/Battle/Statuses/status_block.png` | Khiên bạc-băng hình bầu dục đối xứng |
| `Cover` | Đơn vị | ImageGen mới (`art06_status_sheet1`) | `status_cover.png` | `288×288` | `Assets/Art/UI/Battle/Statuses/status_cover.png` | Khiên pháo đài + đôi cánh giáp che đồng minh phía sau |
| `Taunt` | Đơn vị | ImageGen mới (`art06_status_sheet1`) | `status_taunt.png` | `288×288` | `Assets/Art/UI/Battle/Statuses/status_taunt.png` | Mũ giáp sư tử có sừng đang gầm + sóng xung kích |
| `Haste` | Đơn vị | ImageGen mới (`art06_status_sheet1`) | `status_haste.png` | `288×288` | `Assets/Art/UI/Battle/Statuses/status_haste.png` | Ủng có cánh + tia tốc độ chéo lên |
| `Warcry` | Đơn vị | ImageGen mới (`art06_status_sheet1`) | `status_warcry.png` | `288×288` | `Assets/Art/UI/Battle/Statuses/status_warcry.png` | Tù và chiến trận uốn cong + sóng âm lan tỏa |
| `Critical` | Đơn vị | ImageGen mới (`art06_status_sheet1`) | `status_critical.png` | `288×288` | `Assets/Art/UI/Battle/Statuses/status_critical.png` | Dao găm chĩa lên giữa chớp sao 4 cánh |
| `Regen` | Đơn vị | ImageGen mới (`art06_status_sheet1`) | `status_regen.png` | `288×288` | `Assets/Art/UI/Battle/Statuses/status_regen.png` | Tim pha lê giữa hai lá mầm + giọt sương bay lên |
| `Reflect` | Đơn vị | ImageGen mới (`art06_status_sheet2`) | `status_reflect.png` | `288×288` | `Assets/Art/UI/Battle/Statuses/status_reflect.png` | Gương bát giác với mũi tên dội ngược chữ V |
| `Invincible` | Đơn vị | ImageGen mới (`art06_status_sheet2`) | `status_invincible.png` | `288×288` | `Assets/Art/UI/Battle/Statuses/status_invincible.png` | Vòm hào quang + đôi cánh ôm lõi kim cương |
| `Slow` | Đơn vị | ImageGen mới (`art06_status_sheet2`) | `status_slow.png` | `288×288` | `Assets/Art/UI/Battle/Statuses/status_slow.png` | Quả tạ xích sắt đóng băng + nhũ băng rủ |
| `Weak` | Đơn vị | ImageGen mới (`art06_status_sheet2`) | `status_weak.png` | `288×288` | `Assets/Art/UI/Battle/Statuses/status_weak.png` | Lưỡi kiếm gãy gục chéo làm đôi |
| `Poison` | Đơn vị | ImageGen mới (`art06_status_sheet2`) | `status_poison.png` | `288×288` | `Assets/Art/UI/Battle/Statuses/status_poison.png` | Lọ thủy tinh đầu lâu + bọt & giọt độc tràn miệng |
| `Daze` | Đơn vị | ImageGen mới (`art06_status_sheet2`) | `status_daze.png` | `288×288` | `Assets/Art/UI/Battle/Statuses/status_daze.png` | Vòng quỹ đạo sao xoay tròn phía trên tia sét |
| `BombTrap` | Ô hex | Tái dùng từ `Assets/Art/UI/Icons/ico_hex_trap.png` (`≥256×256`) | `status_bomb_trap.png` | `288×288` | `Assets/Art/UI/Battle/Statuses/status_bomb_trap.png` | Ô lục giác sắt gai gắn mìn ma pháp phát lửa trung tâm |

## 2. Kiểm chứng bảng mẫu (`contact_sheet_art06_v01.png`)

- Toàn bộ `14` icon hiển thị ở `64px`, `36px` và `24px` trên cả **nền tối `#0A1222`** và **nền sáng `#B8D2EC`**, kèm cột **Grayscale (`GRAY`)** kiểm chứng 14 hình dáng khác biệt hoàn toàn khi khử màu.
- Dải mô phỏng HUD thật ghép cùng `hud_hp_frame/fill` & `pill_intent_bg` (`ART-05 v03/v04`) đặt **3 icon liền kề** kèm số stack/turn tách rời (`Poison 3 / Weak 2 / Slow 1` ở phe địch; `Cover 2 / Warcry 4 / Regen 3` + `Block 14` ở phe ta) và **`BombTrap` đặt trực tiếp trên cụm ô hex**.
