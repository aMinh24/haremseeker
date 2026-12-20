# ART-03 v01 · UI-06 Sky Run Floating Islands Manifest

Mục tiêu: Sản xuất 5 sprite đảo nổi PNG RGBA tách nền sạch (`≥512×512`) cho màn `UI-06 Sky Run` theo concept `D:\RS\Docs\ConceptArt\UI\Portrait\04-ui-roguelike-map-portrait.jpg` và thứ tự từ dưới lên trên trong `DEMO-01`. Không chứa chữ, số, HUD hay đường nối bên trong file đảo. Không chỉnh sửa Unity/model.

## Danh sách file bàn giao (`ArtReview/ART-03/v01/`)

| File nguồn (`ArtReview/ART-03/v01/`) | Node DEMO-01 | Kích thước (px) | Đích tích hợp dự kiến (`HS-07`) | Ghi chú kỹ thuật |
|---|---|---:|---|---|
| `node_island_01_outpost.png` | Node 1 · Bridge Outpost (Combat) | `640×640` | `Assets/Art/UI/Map/node_island_01_outpost.png` | PNG 32-bit RGBA alpha khử viền trắng, lề an toàn `22px`, bậc đá + cổng vòm rêu |
| `node_island_02_shrine.png` | Node 2 · Crystal Shrine (Power/Reward) | `640×640` | `Assets/Art/UI/Map/node_island_02_shrine.png` | PNG 32-bit RGBA, bệ đá khắc rune + cụm pha lê cyan phát sáng dịu (không đóng vòng chọn cứng) |
| `node_island_03_camp.png` | Node 3 · Sky Campfire (Camp) | `640×640` | `Assets/Art/UI/Map/node_island_03_camp.png` | PNG 32-bit RGBA, lửa trại vòng đá, khúc gỗ, lều vải & rương tiếp tế |
| `node_island_04_elite.png` | Node 4 · Spire Vanguard (Elite) | `640×640` | `Assets/Art/UI/Map/node_island_04_elite.png` | PNG 32-bit RGBA, nền đá lục giác núi lửa tối + pha lê đỏ (không icon đầu lâu HUD) |
| `node_island_05_boss.png` | Node 5 · ENV_TOWER (Boss) | `640×640` | `Assets/Art/UI/Map/node_island_05_boss.png` | PNG 32-bit RGBA, tháp Resonance ngà-vàng kim + cờ đỏ + pha lê đỉnh cyan |
| `preview_map_9x16_9x20_v01.png` | Bảng kiểm mẫu | `1140×1240` | Chỉ lưu `ArtReview/ART-03/v01/` | Đặt cả 5 đảo ở cỡ nhỏ (`~210px`) theo thứ tự từ dưới lên trên nền trời `ART-01` ở tỷ lệ `9:16` (`540×960`) và `9:20` (`540×1200`) |

## Kiểm tra đạt chuẩn
- Phối cảnh đẳng cự `~35–40°`, ánh sáng thống nhất từ trên-trái, mặt đá lục giác & vách đá đáy đồng bộ.
- Không viền trắng, không cắt bóng/hào quang quanh biên ở cả 2 tỷ lệ dọc.
- Đọc rõ từng đảo (cổng vòm, pha lê cyan, lửa trại/lều, gai đỏ Elite, tháp vàng Boss) ngay ở kích thước node bản đồ nhỏ (`~39%` chiều ngang khung `540px`).
