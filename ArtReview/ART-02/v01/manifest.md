# ART-02 v01 · Shared UI Texture Pack Manifest

Mục tiêu: Chuẩn hóa bộ texture UI dùng chung theo 6 concept (`00-ui-title-portrait.jpg`, `01-ui-lobby-portrait.jpg`, `02-ui-squad-hero-portrait.jpg`, `04-ui-roguelike-map-portrait.jpg`, `05-ui-battle-hud-portrait.jpg`, `09-ui-settings-pause-portrait.jpg`), tách riêng PNG RGBA alpha sạch (không bake chữ, không viền trắng), đủ kích thước gốc và thông số 9-slice cho `UI-01A` (nhập riêng Title) và `UI-TEX-01` (nhập phần dùng chung còn lại).

---

## 1. Đối chiếu Concept (`00/01/02/04/05/09`) với `Assets/Art/UI/`

| Thành phần trong Concept | File hiện có ở `Assets/Art/UI/` | Đánh giá thực tế | Quyết định |
|---|---|---|---|
| Huy hiệu cánh vàng lõi lục giác (`00`) | `Panels/crest_victory.png` (`512×320`) | Cắt thô còn viền trắng/xanh quanh lông cánh | Tạo mới `crest_title_winged.png` (`768×448`) |
| Nút CTA Title kính navy viền vàng 4 góc (`00`) | `Buttons/btn_navy_bevel.png` (`384×128`) | Kích thước `<512×192`, mép cắt hơi xước trắng, thiếu bản `Pressed` | Tạo mới `btn_title_cta_normal.png` & `btn_title_cta_pressed.png` (`768×192`) |
| Nút navy vát cạnh viền vàng + kim cương cyan (`01`, `09`) | `Buttons/btn_navy_bevel.png` (`384×128`) | Thiếu bản `Pressed`, không có bản đồng bộ bộ khung mới | Tạo mới `btn_navy_gold_normal.png` & `btn_navy_gold_pressed.png` (`768×192`) |
| Nút CTA vàng kim (`PLAY`, `RESUME`, `CONFIRM` ở `01`, `02`, `09`) | `Buttons/btn_gold_bevel.png` (`384×128`) | Bản cũ thực chất là màu xanh dương nhạt, sai tông vàng ấm trong `01/09`, thiếu `Pressed` | Tạo mới `btn_gold_cta_normal.png` & `btn_gold_cta_pressed.png` (`768×192`) |
| Thanh tải mảnh + lõi chuyển cyan sang vàng (`00`, `09`) | `Bars/bar_bg.png` (`384×96`), `Bars/bar_fill_block.png` (`256×36`) | Rãnh cũ quá dày (`96px` trên `384px`), lõi cũ chia 2 dải gắt | Tạo mới `bar_track_slim.png` (`768×96`) & `bar_fill_title_gradient.png` (`640×64`); giữ `bar_fill_hp/enemy/energy.png` cho combat/stat nếu còn hợp |
| Nền nhãn trạng thái mảnh (`READY • v0.1`, badge map `ACTIVE`/`CLEARED`/`ELITE` ở `00`, `04`) | Chưa có (đang mượn tạm `btn_navy_bevel` ép nhỏ) | Bị bóp méo kim cương 2 đầu khi thu chiều cao xuống `~54px` | Tạo mới `pill_status_dark.png` (`768×128`) |
| Gradient tối chân màn hình (`00`) | Chưa có sprite nguồn (đang sinh runtime `1×128`) | Thiếu file nguồn dùng chung cho các overlay/fade chân màn | Tạo mới `ui_bottom_fade.png` (`512×256`, Bayer-dithered không dải màu) |
| Khung kính navy + góc hoa văn vàng + kim cương cyan (`02`, `09`) | `Panels/panel_glass_navy.png` (`256×256`), `Panels/panel_glass_card.png` (`256×256`) | `panel_glass_navy` tạm dùng được ở cỡ nhỏ (`256×256 < 512`); `panel_glass_card` dính pixel thừa ở đáy | Tạo mới `panel_navy_gold_frame.png` (`640×640`) chuẩn 9-slice; `panel_glass_navy` chỉ giữ làm fallback phụ |
| Viền chọn cyan sáng (`02`, `04`) | Chưa có (`SelectionGlow` dùng màu tạm/đơn) | Thiếu khung viền chọn 9-slice | Tạo mới `selection_glow_cyan.png` (`384×384`) |
| Đường nối node bản đồ (`04`) | Chưa có (`PathLine` dùng ô màu phẳng) | Thiếu nét đứt cyan & đường đã đi xanh ngọc | Tạo mới `map_path_dashed_cyan.png` & `map_path_solid_green.png` (`512×96`) |
| Nút tròn, nút hex, khung chân dung, thẻ 1-3 sao, bộ 49 icon, chân dung Hero/Enemy | `btn_circle_glass`, `btn_hex_primary`, `slider_knob`, `frame_portrait_gold`, `card_frame_*`, `ico_*`, `Portraits/*` | Hình thái đạt chuẩn concept, đọc rõ, không bake chữ | Tái dùng trực tiếp (chỉ kiểm tra lại biên/alpha ở `UI-TEX-01` nếu cần) |

---

## 2. Danh sách file bàn giao (`ArtReview/ART-02/v01/`) → Đích nhập Unity

> Không file PNG riêng lẻ nào chứa chữ bake sẵn. Tất cả ở chế độ `RGBA` 32-bit, alpha đã khử viền trắng.

### A. Nhóm nhập ở `UI-01A` (`Assets/Art/UI/Title/`)

| Nguồn (`ArtReview/ART-02/v01/`) | Đích dự kiến trong `Assets/` | Kích thước (px) | 9-slice `(L, R, B, T)` | Import & dùng mẫu |
|---|---|---:|---|---|
| `crest_title_winged.png` | `Assets/Art/UI/Title/crest_title_winged.png` | `768×448` | `(0, 0, 0, 0)` (Simple + PreserveAspect) | Huy hiệu đỉnh Title (`UI01_Title/TitleHeader/CrestEmblem`) |
| `btn_title_cta_normal.png` | `Assets/Art/UI/Title/btn_title_cta_normal.png` | `768×192` | `(110, 110, 44, 44)` | Nút `TAP TO START` trạng thái `Normal` (`SpriteSwap`) |
| `btn_title_cta_pressed.png` | `Assets/Art/UI/Title/btn_title_cta_pressed.png` | `768×192` | `(110, 110, 44, 44)` | Nút `TAP TO START` trạng thái `Pressed` (`SpriteSwap`) |
| `bar_track_slim.png` | `Assets/Art/UI/Title/bar_track_slim.png` | `768×96` | `(64, 64, 24, 24)` | Rãnh thanh tải `LoadBarBg` (cũng dùng lại làm rãnh Slider/Bar ở `UI-TEX-01`) |
| `bar_fill_title_gradient.png` | `Assets/Art/UI/Title/bar_fill_title_gradient.png` | `640×64` | `(0, 0, 0, 0)` (`Filled Horizontal`) | Lõi chuyển sắc cyan → vàng ấm cho `LoadBarFill` |
| `pill_status_dark.png` | `Assets/Art/UI/Title/pill_status_dark.png` | `768×128` | `(96, 96, 30, 30)` | Nền pill `StatusPill` (`CALIBRATING...` / `READY • v0.1 DEMO`), tái dùng cho badge/pill |
| `ui_bottom_fade.png` | `Assets/Art/UI/Title/ui_bottom_fade.png` | `512×256` | `(0, 0, 0, 0)` (`Simple`, Full-Width) | Vignette tối chân màn hình (`BottomFade`), dither 4×4 khử dải màu |

### B. Nhóm dùng chung nhập ở `UI-TEX-01` (`Assets/Art/UI/Panels/`, `Buttons/`)

| Nguồn (`ArtReview/ART-02/v01/`) | Đích dự kiến trong `Assets/` | Kích thước (px) | 9-slice `(L, R, B, T)` | Import & phạm vi sử dụng |
|---|---|---:|---|---|
| `panel_navy_gold_frame.png` | `Assets/Art/UI/Panels/panel_navy_gold_frame.png` | `640×640` | `(168, 168, 168, 168)` | Khung kính navy + góc hoa văn vàng dùng cho Squad/Deck/Settings/Modals |
| `btn_navy_gold_normal.png` | `Assets/Art/UI/Buttons/btn_navy_gold_normal.png` | `768×192` | `(110, 110, 44, 44)` | Nút phụ kính navy chuẩn (`ASYNC PVP`, `QUICK 3V3`, `QUICK GUIDE`, `MAIN LOBBY`) |
| `btn_navy_gold_pressed.png` | `Assets/Art/UI/Buttons/btn_navy_gold_pressed.png` | `768×192` | `(110, 110, 44, 44)` | Trạng thái `Pressed` cho `btn_navy_gold_normal` |
| `btn_gold_cta_normal.png` | `Assets/Art/UI/Buttons/btn_gold_cta_normal.png` | `768×192` | `(110, 110, 44, 44)` | Nút CTA vàng ấm (`PLAY`, `CONFIRM`, `RESUME`, `CLAIM`) |
| `btn_gold_cta_pressed.png` | `Assets/Art/UI/Buttons/btn_gold_cta_pressed.png` | `768×192` | `(110, 110, 44, 44)` | Trạng thái `Pressed` cho `btn_gold_cta_normal` |
| `selection_glow_cyan.png` | `Assets/Art/UI/Panels/selection_glow_cyan.png` | `384×384` | `(84, 84, 84, 84)` | Viền sáng cyan cho thẻ/slot/node đang chọn (`SelectionGlow`, `Highlight`) |
| `map_path_dashed_cyan.png` | `Assets/Art/UI/Panels/map_path_dashed_cyan.png` | `512×96` | `(0, 0, 0, 0)` (`Tiled Horizontal` hoặc `Simple` lặp UV) | Đường nối node chưa qua trên UI-06 Sky Run (`04`) |
| `map_path_solid_green.png` | `Assets/Art/UI/Panels/map_path_solid_green.png` | `512×96` | `(0, 0, 0, 0)` (`Tiled` / `Simple`) | Đường nối node đã vượt qua (`CLEARED`) trên UI-06 |

---

## 3. Khuyến nghị Import Unity (`UI-01A` & `UI-TEX-01`)

- `Texture Type`: `Sprite (2D and UI)`
- `Sprite Mode`: `Single`
- `Mesh Type`: `FullRect` (bắt buộc cho tất cả sprite `9-slice` và `Filled`)
- `Filter Mode`: `Bilinear` (`Clamp` cho toàn bộ nút/panel/bar/fade; `Repeat` cho `map_path_*` nếu tile UV)
- `sRGB (Color Texture)`: `ON`, `Alpha Is Transparency`: `ON`, `Generate Mip Maps`: `OFF` (giữ sắc nét nét kim loại trên mọi DPI dọc)
- `Compression`: `None` hoặc `High Quality` cho UI sắc nét (`768×192` ~ `<600 KB` RGBA uncompressed / ASTC `4×4` khi build mobile)
- Chỉnh `SpriteBorder (L, R, B, T)` chính xác theo bảng mục 2 trong `.meta` trước khi gán `pixelsPerUnitMultiplier` trên `Image` (`1.25f–2.0f` tùy kích cỡ nút/pill thực tế để tránh góc bị cắt khi chiều cao `< L+R` hoặc `< T+B`).

---

## 4. Ảnh kiểm mẫu (`ArtReview/ART-02/v01/contact_sheet_v01.png`)

Bảng mẫu `1600×1460` dựng hoàn toàn từ chính các PNG trên bằng phép cắt 9-slice thật trên hai nền đối lập (**nền tối `#0E182B`** và **nền trời sáng có mây từ `bg_battle_sky_v01.png`**):
- Đủ 4 trạng thái: **Normal / Pressed / Selected (`+selection_glow_cyan`) / Disabled**.
- Đủ 3 kích cỡ: **Small Pill (`190×44`) / Medium Button (`360×78`) / Large 9-Slice Frame (`460×260`)**.
- Thanh tải `bar_track_slim` + `bar_fill_title_gradient`, đường nối `map_path_dashed_cyan` / `map_path_solid_green`, `crest_title_winged` và dải `ui_bottom_fade` mượt không bậc thang.
