# ART-11 Manifest — Bộ UI Tối Giản (Minimalist Kit) & Đối Chiếu Trước/Sau (`v01`)

- **Phạm vi:** Thiết kế mới bộ sprite UI tối giản tách riêng theo chức năng + dựng lại bố cục 3 màn trọng tâm ở kích thước thật `540×960` (`9:16`), `540×1200` (`9:20`) và kiểm tra chữ ở chiều rộng `360px` (`360×640`):
  - **Deck (`UI-05`)** đối chiếu Concept `03-ui-deck-library-portrait.jpg` & ảnh trước `Logs/QA/UI-TEX-01/2/manager/deck{960,1200}.png`
  - **Squad (`UI-03`)** đối chiếu Concept `02-ui-squad-hero-portrait.jpg` & ảnh trước `Logs/QA/UI-TEX-01/2/manager/squad{960,1200}.png`
  - **Battle (`UI-08`)** đối chiếu Concept `05-ui-battle-hud-portrait.jpg` & ảnh trước `Logs/QA/UI-TEX-02/1/manager/battle{960,1200}.png`
- **Nguyên tắc thiết kế áp dụng:**
  1. Bỏ toàn bộ khung lồng khung (`panel_navy_gold_frame`), góc kim cương vàng lớn, viền dày cộp và hộp bao quanh từng dòng/từng ô.
  2. Nền navy tối giản (`#0C172C`–`#12213D`) có chất liệu matte nhẹ, viền hairline mảnh (`1–1.8px`), không hoa văn nặng sau chữ.
  3. Nhấn vàng champagne (`#E8C46A`) chỉ dành cho hành động chính (`CONFIRM SQUAD`, `END TURN`), cyan (`#4CE0FF`) dành cho trạng thái chọn (`chip_filter_selected`, `ring_select_cyan`, tab đang hoạt động).
  4. Tái sử dụng trực tiếp toàn bộ tài nguyên đẹp sẵn có trong `Assets/Art/UI/` (ART-01 `bg_battle_sky_v01`, `bg_sky_portrait`, ART-04 `uh_01..12` & `th_01..12`, `card_frame_1/2/3star`, ART-05 `orb_energy_bg`, `badge_block_shield`, `ico_intent_atk/blk`, `hero_01..06` cắt bỏ khung vàng dày, và bộ `ico_*` / `ico_hex_*`).

---

## 1. Bảng Sprite UI Tối Giản (`ArtReview/ART-11/v01/sprites/`) — Lề An Toàn & Vùng 9-Slice

> **Quy ước Unity UI:** Trong bảng dưới đây, vùng 9-slice ghi theo chuẩn yêu cầu **`(L, R, B, T)`** (Left, Right, Bottom, Top) và kèm thêm **`Unity Vector4(L, B, R, T)`** dùng cho `Sprite.border` trong `.meta`. Khi thu nhỏ widget trên màn `540px` (hoặc ref `1080px`), giữ nguyên `Sprite.border` và chỉnh `Image.pixelsPerUnitMultiplier` (`ppu`) sao cho góc đích không vượt quá `65%` cạnh nhỏ nhất của RectTransform.

| File (`sprites/`) | Kích thước & Định dạng | 9-slice `(L, R, B, T)` | Unity `border (L, B, R, T)` | `ppu` gợi ý (`540px` / `1080px`) | Lề an toàn nội dung (Native px) | Vai trò sử dụng |
|---|---|---:|---:|---:|---|---|
| `bar_top_minimal.png` | `640×112` RGBA | `(32, 32, 18, 18)` | `(32, 18, 32, 18)` | `2.0` / `1.0` | `L=24, R=24, T=10, B=16` | Thanh ngang trên cho Deck, Squad, Battle (gồm bóng đổ đáy 8px) |
| `chip_filter_normal.png` | `256×84` RGBA | `(42, 42, 20, 20)` | `(42, 20, 42, 20)` | `2.6`–`3.8` / `1.3`–`1.9` | `L=22, R=22, T=10, B=10` | Tab/chip lọc trạng thái thường, pill đếm số (`12/12`, `3/3`), nhãn `TERRAIN HALF` |
| `chip_filter_selected.png` | `256×84` RGBA | `(42, 42, 20, 20)` | `(42, 20, 42, 20)` | `2.6`–`3.8` / `1.3`–`1.9` | `L=22, R=22, T=10, B=10` | Tab/chip lọc trạng thái chọn cyan `#4CE0FF` (`ALL`, `TEAM A`, thẻ `UNIT HALF`) |
| `btn_cta_gold_clean.png` | `512×128` RGBA | `(48, 48, 24, 24)` | `(48, 24, 48, 24)` | `2.0`–`2.2` / `1.0`–`1.1` | `L=32, R=32, T=16, B=18` | Nút CTA chính nhấn vàng `#E8C46A` (`CONFIRM SQUAD`, `END TURN`) |
| `btn_sub_navy_clean.png` | `384×112` RGBA | `(40, 40, 22, 22)` | `(40, 22, 40, 22)` | `3.6`–`4.2` / `1.8`–`2.1` | `L=26, R=26, T=14, B=16` | Nút phụ nhẹ navy (`x1`, `FX`, hành động phụ modal) |
| `panel_modal_clean.png` | `512×512` RGBA | `(48, 48, 48, 48)` | `(48, 48, 48, 48)` | `2.0` / `1.0` | `L=28, R=28, T=26, B=28` | Nền modal / Inspector Deck / Header Hero Squad / thảm nền bàn cờ Squad |
| `badge_round_clean.png` | `128×128` RGBA | `(32, 32, 32, 32)` (hoặc `Simple`) | `(32, 32, 32, 32)` | `Simple` + `PreserveAspect` | `L=16, R=16, T=16, B=16` | Badge tròn cho Cost lá bài, nút Back, icon lọc hệ, nút Perf/Settings, badge checkmark |
| `grad_bottom_scrim.png` | `64×512` RGBA | `(0, 0, 0, 0)` (`Simple` stretch) | `(0, 0, 0, 0)` | `Simple` (stretch full width) | `L=0, R=0, T=120, B=16` | Dải chuyển sắc mượt vùng tay bài Battle & chân trang Squad (thay hộp dock nặng) |
| `bar_bottom_nav_clean.png` | `640×128` RGBA | `(24, 24, 16, 20)` | `(24, 16, 24, 20)` | `2.0` / `1.0` | `L=18, R=18, T=14, B=10` | Thanh điều hướng đáy gọn (`HOME / SQUAD / DECK / HEROES`) |
| `ring_select_cyan.png` | `192×192` RGBA | `(36, 36, 36, 36)` | `(36, 36, 36, 36)` | `2.0`–`3.0` / `1.0`–`1.5` | `L=16, R=16, T=16, B=16` | Viền phát sáng cyan `#4CE0FF` bao quanh lá bài hoặc chân dung đang chọn |

---

## 2. Tài nguyên gốc tái sử dụng từ `Assets/Art/UI/`

- **Nền:** `Backgrounds/bg_sky_portrait.png` (Deck & Squad), `Backgrounds/bg_battle_sky_v01.png` (Battle).
- **Lá bài ART-04 & Khung sao:** `Cards/card_frame_{1,2,3}star.png`, `Cards/UH/uh_01..12.png`, `Cards/TH/th_01..12.png`.
- **Chân dung Hero:** `Portraits/hero_01..06.png` (crop phần chân dung lọt lòng `42:214, 44:214`, tách nền xám để đặt trong khung tròn/bo góc tối giản thay cho `frame_portrait_gold`).
- **HUD & Icon:** `Icons/orb_energy_bg.png`, `Icons/badge_block_shield.png`, `Icons/ico_intent_atk.png`, `Icons/ico_intent_blk.png`, `Icons/ico_elem_{earth,fire,water,wind}.png`, `Icons/ico_hex_{earth,fire,water,wind,neutral}.png`, `Icons/ico_{back,home,squad,deck,heroes,check,tower,perf,settings}.png`.

---

## 3. Tóm tắt thay đổi bố cục & kiểm chứng đọc chữ (`540px` và `360px`)

### A. Deck (`UI-05`)
- **Ảnh Sau:** `after_deck_9x16.png` (`540×960`), `after_deck_9x20.png` (`540×1200`)
- **Đối chiếu:** `compare_deck_9x16.png`, `compare_deck_9x20.png`
- **Kiểm chữ 360px:** `check_360px_deck.png` (`360×640`)
- **Cải thiện đạt được:**
  - Dùng 1 `panel_modal_clean` duy nhất cho Inspector, tách 2 nửa `UNIT HALF` / `TERRAIN HALF` bằng đường hairline mảnh (bỏ 3 lớp khung vàng lồng nhau).
  - Bỏ hoàn toàn mô tả chữ nhỏ trên lưới 3 cột — mỗi thẻ lưới (`138×201px` trên `9:16`, `146×213px` trên `9:20`) chỉ giữ **tranh ART-04 UH/TH + badge Cost + icon Hệ + khung sao + tên thẻ** nằm gọn dưới dải tiêu đề tách khỏi badge góc.
  - Bộ lọc thu gọn thành hàng chip (`ALL`, `1★`, `2★`, `3★`) bên trái + 4 icon tròn hệ bên phải.
  - Kiểm chữ ở `360px`: tên thẻ trên lưới (~`11–12px` hiệu dụng ở `360px`), nội dung Inspector (`~9–13px` hiệu dụng) và chip lọc đều sắc nét, không đè chữ lên badge.

### B. Squad (`UI-03`)
- **Ảnh Sau:** `after_squad_9x16.png` (`540×960`), `after_squad_9x20.png` (`540×1200`)
- **Đối chiếu:** `compare_squad_9x16.png`, `compare_squad_9x20.png`
- **Kiểm chữ 360px:** `check_360px_squad.png` (`360×640`)
- **Cải thiện đạt được:**
  - Phóng lớn chân dung Aurelia (`108×108` / `122×122`) với viền `ring_select_cyan`, bỏ khung vàng rườm rà quanh chân dung và bảng chỉ số.
  - Phóng lớn bàn cờ 10 hex (`92px` / `108px` mỗi ô), bỏ toàn bộ nhãn ô rỗng thô (`H2`, `H5`, `H6`, `H7`, `H8`, `H9`, `H10`) và khung vuông vàng trên quân; thay bằng token chân dung tròn gọn kèm dây liên kết cyan nhẹ giữa 3 tướng ra trận.
  - Hàng chân dung 6 tướng phía dưới phóng to (`68px` / `74px`), đánh dấu chọn bằng viền cyan + badge check tròn nhỏ; nút `CONFIRM SQUAD` dùng `btn_cta_gold_clean` nổi bật trên nền `grad_bottom_scrim`.
  - Kiểm chữ ở `360px`: tên 6 tướng dưới đáy, chỉ số `HP/ATK/SPD/BLK`, nhãn chip `TEAM A / TEAM B` và CTA `CONFIRM SQUAD` đều rõ ràng trên nền scrim.

### C. Battle (`UI-08`)
- **Ảnh Sau:** `after_battle_9x16.png` (`540×960`), `after_battle_9x20.png` (`540×1200`)
- **Đối chiếu:** `compare_battle_9x16.png`, `compare_battle_9x20.png`
- **Kiểm chữ 360px:** `check_360px_battle.png` (`360×640`)
- **Cải thiện đạt được:**
  - Mở rộng sân đấu 20 hex (`1.16×` trên `9:16`, `1.24×` trên `9:20`), bỏ thanh log thường trực và bỏ 6 hộp HP/Intent vàng nặng ở mép trên/dưới.
  - Đưa HP + Intent (phe địch) và HP + Block (phe ta) thành pill gọn `98×24px` đặt ngay gần từng đơn vị trên sân.
  - Vùng tay bài đáy đặt trực tiếp trên `grad_bottom_scrim` (không hộp bao quanh tay bài, không hộp vàng quanh `DECK 8` / `DISC 0`), giữ `orb_energy_bg` (`3/3`) bên trái và `btn_cta_gold_clean` (`END TURN`) bên phải; 4 lá bài nhỏ trên tay bỏ chữ mô tả dài, chỉ giữ Cost, Hệ, tên bài và tranh ART-04 (lá `Gale Lunge` nhô nhẹ với viền cyan minh họa trạng thái chọn).
  - Kiểm chữ ở `360px`: số HP/Intent trên sân (`68/68 · 8`, `86/86 · 11`, `52/52 · 9`, `140 HP · 8`), `3/3`, `DECK 8`, `DISC 0`, `END TURN` và tên 4 lá bài trên tay đều đọc rõ nét.
