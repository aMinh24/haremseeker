# ART-10 Manifest — UI-09 Battle Result Assets & Previews (`v01` + `v02` Rework)

- **Phạm vi:** `UI-09` Battle Result (thắng / thua / hòa), đối chiếu `08-ui-battle-result-portrait.jpg` & UI spec bản Lite (**không thêm tiền tệ hay thưởng ngoài Lite**). Không sửa Unity.
- **Tài nguyên tái sử dụng đạt chuẩn:** `Assets/Art/UI/Panels/crest_victory.png` (huy hiệu Victory có cánh vàng-cyan, tái sử dụng trực tiếp trong `UI-09`).

## Bảng ánh xạ tài sản (`ArtReview/ART-10/v01/` — giữ nguyên bản đã duyệt)

| Thành phần | File (`ArtReview/ART-10/v01/`) | Kích thước & Định dạng | Thông số 9-slice / Ghi chú tích hợp (`HS-06`) |
|---|---|---|---|
| **Crest Victory (tái sử dụng)** | `Assets/Art/UI/Panels/crest_victory.png` | `≥512px` RGBA PNG | Giữ nguyên bản đã duyệt |
| **Crest Defeat** | `crest_defeat.png` | `≥512px` cạnh dài, RGBA PNG | Cánh đồng-thép sứt mẻ + lõi ruby nứt đỏ, không chữ/số (giữ nguyên) |
| **Crest Draw** | `crest_draw.png` | `≥512px` cạnh dài, RGBA PNG | Cánh bạc-đồng + cân tiểu ly lục giác cân bằng, không chữ/số (giữ nguyên) |
| **Khung dòng Hero Stat** | `panel_result_stat_row.png` | `640×128` RGBA PNG | **9-slice border đề xuất `(30, 30, 28, 28)`** (`FullRect`), lọt lòng navy phẳng tối hiển thị `HP / DMG / HEAL` (giữ nguyên) |
| **Icon Damage** | `ico_result_dmg.png` | `256×256` RGBA PNG | Song kiếm ruby + tia chém, hiển thị cạnh tổng sát thương (tới 4 chữ số, giữ nguyên) |
| **Icon Heal** | `ico_result_heal.png` | `256×256` RGBA PNG | Trái tim pha lê ngọc + lá hồi phục, hiển thị cạnh tổng hồi máu (giữ nguyên) |
| **Icon Replay** | `ico_replay.png` | `256×256` RGBA PNG | Mũi tên xoay ngược vàng + ngọc cyan cho nút xem lại trận cuối (`UI-09`, giữ nguyên) |

## Ảnh ghép kiểm mẫu `v02` (P0 Rework — Thắng / Thua / Hòa × `540×960` & `540×1200`)

Script dựng ảnh ghép: `ArtReview/ART-10/v01/make_art10.py`. Các điểm đã sửa theo phản hồi REWORK & P0:
1. **Một nền modal nhẹ, bỏ viền trang trí từng dòng:** Dùng 1 nền modal navy đậm bán trong suốt (`rgba(12, 23, 44, 0.85)`) bo góc với viền mảnh thanh thoát; 3 hàng anh hùng dùng thẻ bo góc tối nhẹ `rgba(15, 29, 54, 0.72)` kèm đường viền mảnh `1px` và thanh HP tối giản (không khung vàng rồng phượng từng dòng).
2. **Avatar cắt tròn gọn nhẹ, chừa lề thoáng:** Portrait tròn `64×64` không đặt khung vàng dày, căn giữa dọc trong hàng với lề thoáng quanh viền thẻ.
3. **Giảm kích thước huy hiệu (~63%) & tách hoàn toàn khỏi chữ (`28px` khoảng thoáng):** `crest_victory` (`170px`), `crest_defeat` & `crest_draw` (`192px`) ghim gọn phía trên mép modal, chừa khoảng thoáng `28px` phía trên chữ kết quả.
4. **Tăng cỡ chữ kết quả & số liệu cho dễ đọc:** Tiêu đề `VICTORY` / `DEFEAT` / `DRAW` cỡ `50pt`, mô tả trận `16pt`, tên anh hùng `20pt`, `DMG` / `HEAL` `19pt`, `HP` `17pt`; giữ lề trống thoáng quanh modal và giữa các hàng.
5. **Bỏ dòng ghi chú nội bộ & dùng số tự nhiên 4 chữ số:** Không còn dòng `"Victory/Defeat/Draw Context · ..."` ở đáy UI; thay toàn bộ số `0` đứng đầu bằng số tự nhiên (`HP 1420/2200`, `DMG 1040–3140`, `HEAL 640–1245`), giữ nguyên nút Lite (`CONTINUE/REPLAY/LOBBY` cho Victory; `REMATCH/REPLAY/LOBBY` cho Defeat & Draw).

- `preview_result_victory_9x16_v02.png` (`540×960`) & `preview_result_victory_9x20_v02.png` (`540×1200`): `crest_victory`, 3 dòng Hero (`HP 1420/2200`, `1140/1950`, `1290/1640`; `DMG 1248–2486`; `HEAL 890–1185`), nút `CONTINUE` + `REPLAY` + `LOBBY`.
- `preview_result_defeat_9x16_v02.png` (`540×960`) & `preview_result_defeat_9x20_v02.png` (`540×1200`): `crest_defeat`, 3 dòng Hero (`HP 0/2200`, `0/1950`, `0/1640`; `DMG 1040–1892`; `HEAL 640–1125`), nút `REMATCH` + `REPLAY` + `LOBBY`.
- `preview_result_draw_9x16_v02.png` (`540×960`) & `preview_result_draw_9x20_v02.png` (`540×1200`): `crest_draw`, 3 dòng Hero (`HP 1180/2200`, `840/1950`, `960/1640`; `DMG 1985–3140`; `HEAL 890–1245`), nút `REMATCH` + `REPLAY` + `LOBBY`.

## Ảnh ghép kiểm mẫu `v01` (Bản cũ — lưu đối chiếu)

- `preview_result_victory_9x16_v01.png` (`540×960`) & `preview_result_victory_9x20_v01.png` (`540×1200`)
- `preview_result_defeat_9x16_v01.png` (`540×960`) & `preview_result_defeat_9x20_v01.png` (`540×1200`)
- `preview_result_draw_9x16_v01.png` (`540×960`) & `preview_result_draw_9x20_v01.png` (`540×1200`)
