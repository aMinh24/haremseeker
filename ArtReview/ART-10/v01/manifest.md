# ART-10 Manifest — UI-09 Battle Result Assets & Previews (`v01`)

- **Phạm vi:** `UI-09` Battle Result (thắng / thua / hòa), đối chiếu `08-ui-battle-result-portrait.jpg` & UI spec bản Lite (**không thêm tiền tệ hay thưởng ngoài Lite**). Không sửa Unity.
- **Tài nguyên tái sử dụng đạt chuẩn:** `Assets/Art/UI/Panels/crest_victory.png` (huy hiệu Victory có cánh vàng-cyan, tái sử dụng trực tiếp trong `UI-09`).

## Bảng ánh xạ tài sản (`ArtReview/ART-10/v01/`)

| Thành phần | File (`ArtReview/ART-10/v01/`) | Kích thước & Định dạng | Thông số 9-slice / Ghi chú tích hợp (`HS-06`) |
|---|---|---|---|
| **Crest Victory (tái sử dụng)** | `Assets/Art/UI/Panels/crest_victory.png` | `≥512px` RGBA PNG | Giữ nguyên bản đã duyệt |
| **Crest Defeat** | `crest_defeat.png` | `≥512px` cạnh dài, RGBA PNG | Cánh đồng-thép sứt mẻ + lõi ruby nứt đỏ, không chữ/số |
| **Crest Draw** | `crest_draw.png` | `≥512px` cạnh dài, RGBA PNG | Cánh bạc-đồng + cân tiểu ly lục giác cân bằng, không chữ/số |
| **Khung dòng Hero Stat** | `panel_result_stat_row.png` | `640×128` RGBA PNG | **9-slice border đề xuất `(30, 30, 28, 28)`** (`FullRect`), lọt lòng navy phẳng tối hiển thị `HP / DMG / HEAL` |
| **Icon Damage** | `ico_result_dmg.png` | `256×256` RGBA PNG | Song kiếm ruby + tia chém, hiển thị cạnh tổng sát thương (tới 4 chữ số) |
| **Icon Heal** | `ico_result_heal.png` | `256×256` RGBA PNG | Trái tim pha lê ngọc + lá hồi phục, hiển thị cạnh tổng hồi máu |
| **Icon Replay** | `ico_replay.png` | `256×256` RGBA PNG | Mũi tên xoay ngược vàng + ngọc cyan cho nút xem lại trận cuối (`UI-09`) |

## Ảnh ghép kiểm mẫu (Thắng / Thua / Hòa × `540×960` & `540×1200`, số 4 chữ số)

- `preview_result_victory_9x16_v01.png` (`540×960`) & `preview_result_victory_9x20_v01.png` (`540×1200`): Huy hiệu `crest_victory`, 3 dòng Hero (`HP / thanh HP / DMG 1248–2486 / HEAL 0180–0420`), nút `CONTINUE` + `REPLAY` + `LOBBY`.
- `preview_result_defeat_9x16_v01.png` (`540×960`) & `preview_result_defeat_9x20_v01.png` (`540×1200`): Huy hiệu `crest_defeat`, 3 dòng Hero (`0 HP`, số 4 chữ số), nút `REMATCH` + `REPLAY` + `LOBBY`.
- `preview_result_draw_9x16_v01.png` (`540×960`) & `preview_result_draw_9x20_v01.png` (`540×1200`): Huy hiệu `crest_draw`, 3 dòng Hero (`DMG 1985–3140 / HEAL 0540–1120`), nút `REMATCH` + `REPLAY` + `LOBBY`.
