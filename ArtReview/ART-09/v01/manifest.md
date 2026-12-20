# ART-09 Manifest — 18 Hero Skill Icons (`v01`)

- **Phạm vi:** `UI-04` Hero Archive (6 Hero × Passive / Star / Sun), đối chiếu `D:\RS\Docs\ConceptArt\UI\Portrait\06-ui-hero-detail-portrait.jpg` và `Assets/Scripts/Core/Heroes/HeroCatalog.cs` (sau `8d53203` — `DEMO-01 §4`, không dùng mô tả kỹ năng cũ trên ảnh concept).
- **Định dạng:** Tất cả `18` icon xuất riêng lẻ dạng **RGBA PNG `320×320`** (đạt `≥256×256`), nền trong suốt sạch, nét fantasy kim loại + màu hệ rõ ràng, **không chữ/số**, không lặp mẫu chung. Không sửa Unity, model hay VFX.

## Bảng ánh xạ `ID → Kỹ năng (HeroCatalog post-8d53203) → File`

| Skill ID | Hero & Hệ | Loại | Tên kỹ năng & cơ chế chuẩn `DEMO-01 §4` | File nguồn (`ArtReview/ART-09/v01/`) | Kích thước |
|---|---|---|---|---|---|
| `SK_HERO_01_PASSIVE` | `HERO_01` Aurelia (`Earth`) | Passive | **Bastion Counter** — Đầu trận nhận `Cover`; trúng đòn cộng `+6 Block` & phản `60% ATK` | `sk_hero_01_passive.png` | `320×320` RGBA |
| `SK_HERO_01_STAR` | `HERO_01` Aurelia (`Earth`) | Star | **Bastion Taunt** — `24` Earth DMG đơn mục tiêu + nhận `Taunt` | `sk_hero_01_star.png` | `320×320` RGBA |
| `SK_HERO_01_SUN` | `HERO_01` Aurelia (`Earth`) | Sun | **Citadel Sanctuary** — Hồi `25% MaxHP` + `+30 Block` | `sk_hero_01_sun.png` | `320×320` RGBA |
| `SK_HERO_02_PASSIVE` | `HERO_02` Kaira (`Earth`) | Passive | **Fault Step** — Đầu lượt nâng 1 ô kề `Lv1→Lv2` hoặc `Neutral→Earth Lv1` | `sk_hero_02_passive.png` | `320×320` RGBA |
| `SK_HERO_02_STAR` | `HERO_02` Kaira (`Earth`) | Star | **Terra Bloom** — Chuyển tối đa 2 ô trống kề sang `Earth Lv1` + `Regen` | `sk_hero_02_star.png` | `320×320` RGBA |
| `SK_HERO_02_SUN` | `HERO_02` Kaira (`Earth`) | Sun | **Tectonic Crush** — `28` Earth DMG đơn + `+10` mỗi ô Earth kề | `sk_hero_02_sun.png` | `320×320` RGBA |
| `SK_HERO_03_PASSIVE` | `HERO_03` Ignis (`Fire`) | Passive | **Ember Exploit** — `+15% DMG` mỗi debuff đang có trên mục tiêu | `sk_hero_03_passive.png` | `320×320` RGBA |
| `SK_HERO_03_STAR` | `HERO_03` Ignis (`Fire`) | Star | **Solar Lance** — `24` Fire DMG đơn mục tiêu + `Poison` | `sk_hero_03_star.png` | `320×320` RGBA |
| `SK_HERO_03_SUN` | `HERO_03` Ignis (`Fire`) | Sun | **Cinder Ruin** — `32` Fire DMG (`+16` nếu `Poison`, `+10`/debuff), ưu tiên địch có `Poison`/debuff | `sk_hero_03_sun.png` | `320×320` RGBA |
| `SK_HERO_04_PASSIVE` | `HERO_04` Nereia (`Water`) | Passive | **Mist Veil** — Mỗi lượt hồi `+6 HP` bản thân & đồng minh kề | `sk_hero_04_passive.png` | `320×320` RGBA |
| `SK_HERO_04_STAR` | `HERO_04` Nereia (`Water`) | Star | **Spring Tide** — Hồi `+28 HP` + `Regen` cho đồng minh `%HP` thấp nhất | `sk_hero_04_star.png` | `320×320` RGBA |
| `SK_HERO_04_SUN` | `HERO_04` Nereia (`Water`) | Sun | **Tide Summon** — Triệu hồi `Water SubUnit` (`SUB_HERO_04`) lên ô trống đồng minh kề | `sk_hero_04_sun.png` | `320×320` RGBA |
| `SK_HERO_05_PASSIVE` | `HERO_05` Sylpha (`Wind`) | Passive | **Gale Tempo** — Đầu trận `Haste`; khi `Critical` tự cộng `Warcry (+6 ATK)` | `sk_hero_05_passive.png` | `320×320` RGBA |
| `SK_HERO_05_STAR` | `HERO_05` Sylpha (`Wind`) | Star | **Zephyr Cleave** — AoE mục tiêu chính + kề, scale `8 + 50% SPD` | `sk_hero_05_star.png` | `320×320` RGBA |
| `SK_HERO_05_SUN` | `HERO_05` Sylpha (`Wind`) | Sun | **Skyline Waltz** — Tự nhận `Critical` + đánh AoE `2` đợt (`18` DMG/đợt) | `sk_hero_05_sun.png` | `320×320` RGBA |
| `SK_HERO_06_PASSIVE` | `HERO_06` Vespera (`Fire`) | Passive | **Hex Strike** — Đánh thường `50%` xác suất gây `Slow` hoặc `Weak` | `sk_hero_06_passive.png` | `320×320` RGBA |
| `SK_HERO_06_STAR` | `HERO_06` Vespera (`Fire`) | Star | **Stupefy Hex** — Áp `Daze` (bỏ lượt) lên 1 mục tiêu địch | `sk_hero_06_star.png` | `320×320` RGBA |
| `SK_HERO_06_SUN` | `HERO_06` Vespera (`Fire`) | Sun | **Eclipse Fang** — `42` Fire DMG (`1.5×` lên địch bị khống chế), ưu tiên `Dazed/Slowed/Weakened` | `sk_hero_06_sun.png` | `320×320` RGBA |

## Ảnh bảng kiểm & mẫu tab UI-04

- `contact_sheet_art09_6x3_v01.png` (`1140×1020`): Bảng `6` hàng (`HERO_01..06`) × `3` cột (`PASSIVE` / `STAR` / `SUN`), đặt từng cặp `80px` và `40px` cạnh nhau trên huy hiệu navy-vàng kiểm tra độ rõ silhouette và không trùng icon.
- `preview_art09_tab_mockup_9x16_v01.png` (`540×960`) & `preview_art09_tab_mockup_9x20_v01.png` (`540×1200`): Mẫu tab chọn (`PASSIVE` / `STAR SKILL` / `SUN ULT`) trên khung `panel_navy_gold_frame` hiển thị icon `80px` + `40px` kèm mô tả động đúng theo `HeroCatalog.cs` sau `8d53203`.
