# ART-11 (`v06`) — Quy tắc né nhãn HUD 3D-to-2D & Kẹp mép phải cho `08 Battle`

> **Phạm vi:** `ArtReview/ART-11/v06/` (chỉ bổ sung bản sửa dứt điểm `08 Battle` và tài liệu đặc tả né nhãn; **giữ nguyên** `v01..v05`, không sửa/vẽ lại `03 Squad` và `05 Deck`, không chạm `Assets/`, `TASKS.md`, Unity hay Git).
> **Liên kết tương đối (không dùng đường dẫn tuyệt đối):**
> - Tài liệu gốc `03 Squad` & `05 Deck` giữ nguyên tại: [v05/manifest.md](../v05/manifest.md) · [03 Squad (9:16)](../v05/blueprint_03_squad_360_9x16.png) · [03 Squad (9:20)](../v05/blueprint_03_squad_360_9x20.png) · [05 Deck (9:16)](../v05/blueprint_05_deck_360_9x16.png) · [05 Deck (9:20)](../v05/blueprint_05_deck_360_9x20.png)
> - Phong cách & ảnh nguồn: [CONCEPT-02/README.md](../../CONCEPT-02/README.md) · [08-battle.png](../../CONCEPT-02/08-battle.png)
> - Dữ liệu Core: [EnemyModels.cs](../../../Assets/Scripts/Core/Battle/EnemyModels.cs) · [HeroCatalog.cs](../../../Assets/Scripts/Core/Heroes/HeroCatalog.cs) · [HexBoard.cs](../../../Assets/Scripts/Core/Board/HexBoard.cs)

---

## 1. Bộ ảnh kiểm chứng `v06` (`08 Battle`)

| File | Kích thước | Nội dung kiểm chứng |
| :--- | :--- | :--- |
| [overview_v06_08_battle.png](./overview_v06_08_battle.png) | `1660×1020` | So sánh `9:16` vs `9:20` (`1:1`) + sơ đồ giải phẫu khe `>= 4px` & luật lật cánh cột phải `cx=283` |
| [blueprint_08_battle_360_9x16.png](./blueprint_08_battle_360_9x16.png) | `360×640` | Tình huống kiểm thử hàng kề lệch `51.5px` có `[STATUS]` + Golem tại `cx=283` (`ATK 12 +6B`, `gap=4px`, `xMax=273<=346`) |
| [blueprint_08_battle_360_9x20.png](./blueprint_08_battle_360_9x20.png) | `360×800` | Tình huống kiểm thử tương tự trên `9:20` (`dy_row=47px`, `gap=8px`, `xMax=273<=346`) |

---

## 2. Nguyên nhân lỗi ở `v05` và giải pháp triệt để ở `v06`

### 2.1. Hai lỗi xung đột ở `v05`
1. **Xung đột hàng kề lệch `51.5px` khi có `[STATUS]`:**
   - Ở `v05` (`9:16`, `dy_row = 40px`), `[INTENT]` đặt cao phía trên vai unit (`cy_B - 23`), nên khi unit hàng trên ở `cy_A` có `[HP]` (`cy_A + 18`) và `[STATUS]` (`cy_A + 20..33`), hàng trên đè `1px` vào `[INTENT]` (chỉ tính riêng `[HP]`) và đè sâu `16px` nếu bật thêm `[STATUS]` ở cả `9:16` lẫn `9:20`.
2. **Tràn mép phải tại cột `cx = 283`:**
   - Khi unit đứng ở cột phải `cx = 283` mang Intent dài (`ATK 12 +6B`, rộng `w = 67px` ở `10pt` hoặc `58px` compact), đặt ở cánh phải (`cx + 10 = 293`) hoặc căn giữa sẽ đẩy `xMax` ra tới `351..358px`, vượt vùng chứa `x = 346px` và áp sát mép `360px`.

### 2.2. Giải pháp 3 luật cố định trong `v06` (áp dụng chung cho cả Địch & Ta)
1. **Luật dải độc quyền thân ô (`Exclusive Mid-Band Intent`):**
   - Tăng nhịp hàng `9:16` lên **`dy_row = 43px`** (vẫn giữ `38px TopHUD`, `32px Tower`, `18px Divider`, `108px Hand`, `60px Dock` vừa khít `640px`), và giữ `9:20` ở **`dy_row = 47px` (Địch) / `48px` (Ta)**.
   - Hạ `[INTENT]` (`h = 12px`) vào **dải giữa ngang thân unit (`y = cy - 13 .. cy - 1`)**, đặt `[HP]` (`50×11`) tại **`y = cy + 3 .. cy + 14`**, `[BLOCK]` (`18×14`) tại **`x = [hp.x0 - 19 .. hp.x0 - 1], y = cy + 3 .. cy + 17`** (cách trái HP `1px`, không đè), và `[STATUS]` (`h = 10px`) tại **`y = cy + 16 .. cy + 26`**.
   - **Hệ quả toán học bất biến:**
     - Khoảng hở dọc giữa **`[STATUS]` hàng trên (`cy_A + 26`)** và **`[INTENT]` hàng dưới (`cy_B - 13`)**:
       - Trên `9:16` (`dy_row = 43px`): `(43 - 13) - 26 = +4px` (`>= 4px` ngay cả khi 2 nhãn trùng vùng `x`!).
       - Trên `9:20` (`dy_row = 47px`): `(47 - 13) - 26 = +8px` (`>= 4px`!).
     - Khoảng hở dọc giữa **`[INTENT]` (`cy - 1`)** và **`[HP]` / `[BLOCK]` cùng unit (`cy + 3`)**: **`+4px`** (`>= 4px`, nên dù lật `[INTENT]` sang cánh trái ngay phía trên `[BLOCK]` vẫn không bao giờ chạm nhau!).
2. **Luật lật cánh & kẹp mép ngang (`Right-Edge Side-Flip & [14..346] Clamp`):**
   - Khung giới hạn ngang toàn bàn: **`[CONTAINER_MIN_X = 14 .. CONTAINER_MAX_X = 346]`** (`w = 332px`).
   - Mặc định `[INTENT]` bám **Cánh Phải** (`ix = cx + 10`, `w = textWidth + 10`).
   - **Điều kiện lật (`Side-Flip`):** Nếu `cx + 10 + w > 346` → **tự động lật sang Cánh Trái** (`ix = cx - 10 - w`), sau đó **kẹp cứng (`Clamp`)**: `ix = clamp(ix, 14, 346 - w)`.
   - Nếu trên cùng hàng ở ô bên phải (`cx + 103`) có quân chiếm khoảng trống, hoặc mép phải gần `346`, quy tắc ưu tiên giữ khoảng hở ngang `>= 3px` khỏi thân unit (`[cx - 7 .. cx + 7]`) và `>= 4px` theo trục dọc với mọi nhãn hàng kề.
3. **Luật đồng bộ cho phe Ta (`3–2–3–2`):**
   - Phe Ta dùng chung bảng tọa độ `[HP]`, `[BLOCK]`, `[STATUS]` (`y = cy + 3..14`, `cy + 3..17`, `cy + 16..26`), kẹp cứng `[14..346]`. Tại cột phải `cx = 283` (`Sylpha` ở `X=-3`), `[HP]` kết thúc tại `308 <= 346` (dư `38px`), `[BLOCK]` tại `239..257`, `[STATUS]` tại `262..305 <= 346`.

---

## 3. Bảng tọa độ chuẩn hóa từng slot HUD quanh tâm ô `(cx, cy)`

*(Áp dụng trên mặt sân `306px / 360px = 85.0%`, `x = 27..333`, vùng chứa `332px` `[14..346]`; tâm 3 cột lẻ `cx ∈ {77, 180, 283}`, 2 cột chẵn `cx ∈ {129, 232}`)*

| Thành phần HUD | Cánh / Neo mặc định | Tọa độ chuẩn `(x0..x1, y0..y1)` | Điều kiện đổi hướng / Kẹp mép | Khoảng hở tối thiểu đã kiểm chứng |
| :--- | :--- | :--- | :--- | :--- |
| **Thân 3D & Pivot** | Tâm mặt ô `(cx, cy)` | `x: [cx-7 .. cx+7]`, `y: [cy-21 .. cy]` | Cố định theo ô hex | — |
| **`[INTENT]` (Địch)** | Cánh Phải thân | `x: [cx+10 .. cx+10+w]`, `y: [cy-13 .. cy-1]` | Nếu `cx+10+w > 346` → **Lật Cánh Trái** `x: [cx-10-w .. cx-10]`, clamp `[14..346-w]` | `>= 4px` dưới `[STATUS]` hàng trên (`9:16: 4px`, `9:20: 8px`) & `>= 4px` trên `[HP]/[BLOCK]` cùng ô |
| **`[HP]` (Địch & Ta)** | Mép trước ô hex | `x: [cx-25 .. cx+25]`, `y: [cy+3 .. cy+14]` (`50×11`) | Clamp `[14..346-50]` (`cx=283` cho `[258..308]`) | `4px` dưới `[INTENT]` cùng ô |
| **`[BLOCK]` (Địch & Ta)** | Sát trái thanh HP | `x: [hp.x0-19 .. hp.x0-1]`, `y: [cy+3 .. cy+17]` (`18×14`) | Ẩn khi `Block = 0`; cách trái HP `1px` chống đè | `4px` dưới `[INTENT]` khi `[INTENT]` lật sang trái |
| **`[STATUS]` (Địch & Ta)** | Chính giữa dưới HP | `x: clamp(cx-w/2, 14, 346-w)`, `y: [cy+16 .. cy+26]` (`h=10`) | Tối đa `w=54` (`1..2` nhãn gọn) | `2px` dưới `[HP]`; **`4px` (`9:16`) / `8px` (`9:20`)** trên `[INTENT]` hàng dưới |

---

## 4. Kết quả kiểm thử tự động & đo pixel thực tế (`v06`)

Tình huống kiểm thử đặt trực tiếp trên [blueprint_08_battle_360_9x16.png](./blueprint_08_battle_360_9x16.png) và [blueprint_08_battle_360_9x20.png](./blueprint_08_battle_360_9x20.png):
- **Chuỗi địch sát hàng kề lệch `51.5px` (cùng có `[STATUS]`):**
  - `Wisp` (`X=3` giữa, `cx=180`): `HP [155..205]`, `STATUS WEAK 2 [160..201]`
  - `Knight` (`X=2` trái, `cx=129`): `INTENT ATK 11 [139..183]`, `STATUS BURN 2 [109..150]`
  - `Wisp2` (`X=2` phải, `cx=232`): `INTENT ATK 9 [242..280]`, `STATUS POISON 2 [207..257]`
  - `Golem` (`X=1` phải, **`cx=283`**): mang Intent dài **`ATK 12 +6B`** (`w=67px`) + **`BLOCK 6`**

| Cặp kiểm tra xung đột | `9:16` (`dy_row = 43px`) | `9:20` (`dy_row = 47px`) | Trạng thái |
| :--- | :--- | :--- | :--- |
| `Wisp.STATUS` (`y1=167` / `233`) ↔ `Knight.INTENT` (`y0=171` / `241`) | X trùng `23px`, khe dọc **`+4px`** | X trùng `23px`, khe dọc **`+8px`** | **PASS (`>= 4px`)** |
| `Wisp2.STATUS` (`y1=210` / `280`) ↔ `Golem.INTENT` (`y0=214` / `288`) | X trùng `50px`, khe dọc **`+4px`** | X trùng `50px`, khe dọc **`+8px`** | **PASS (`>= 4px`)** |
| `Golem.INTENT` (`y1=226` / `300`) ↔ `Golem.HP / BLOCK` (`y0=230` / `304`) | X trùng `15..18px`, khe dọc **`+4px`** | X trùng `15..18px`, khe dọc **`+4px`** | **PASS (`>= 4px`)** |
| `Golem` (`cx=283`) Intent dài `ATK 12 +6B` kẹp mép phải | Lật cánh trái `x=[206..273]`, `xMax=273 <= 346` | Lật cánh trái `x=[206..273]`, `xMax=273 <= 346` | **PASS (`+73px` tới `346`, `+87px` tới `360`)** |
| `Sylpha` (`cx=283`, Ally `X=-3` phải) HP/Status mép phải | `HP xMax=308 <= 346`, `STATUS xMax=305 <= 346` | `HP xMax=308 <= 346`, `STATUS xMax=305 <= 346` | **PASS (`+38px` tới `346`)** |
| Toàn bộ cặp bounding box HUD trên sân Địch & Ta | **0** giao cắt (Audit script `0` lỗi) | **0** giao cắt (Audit script `0` lỗi) | **PASS** |
