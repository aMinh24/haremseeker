# HaremSeeker Lite · Quy trình cho agent thực thi và quản lý

Đọc file này rồi đọc [TASKS.md](TASKS.md) trước khi làm việc. Bảng task trên máy này là nơi giao việc, bàn giao Editor và lưu quyết định. Các chỉ dẫn mới của chủ dự án được ưu tiên. Quy định commit dưới đây thay cho lời nhắc cũ cấm agent commit hoàn toàn.

## Bắt đầu mỗi lượt

1. Làm tại D:\RS\HaremSeeker. Đọc phạm vi, hàng việc và nhật ký mới nhất trong TASKS.md. Kiểm tra git status -sb và cả file chưa track. Giữ nguyên thay đổi của người khác.
2. Phía thực thi dùng **1 Coordinator** kiểm tra mỗi 5 phút bằng lịch riêng trong chat thực thi; Quản lý có lịch riêng 5 phút. Mỗi vai trò chỉ cần một lịch. Nếu đã có lượt đang chạy, bỏ qua lượt trùng.
3. Ưu tiên hoàn tất bàn giao APPROVED trước khi nhận READY hoặc REWORK. Nếu không có việc thuộc quyền mình thì chờ, không ghi nhật ký lặp. Coordinator không tự mở WAIT hay tự duyệt; chỉ được chia worker song song theo mục **Điều phối song song có kiểm soát** bên dưới.
4. Trước mỗi lần ghi, đọc lại trạng thái. Chỉ sửa hàng liên quan và nối nhật ký tiếng Việt theo giờ Bangkok. Nếu trạng thái đã đổi, đọc lại chỉ dẫn mới trước khi tiếp tục.

## Ai được làm gì

| Trạng thái | Người thực hiện | Bước tiếp |
|---|---|---|
| WAIT | Quản lý | Trước khi GIT-00 DONE, chỉ mở 1 READY. Sau khi GIT-00 DONE, có thể mở đồng thời tối đa 3 task READY đã đủ điều kiện phụ thuộc và thuộc các domain file không chồng lấn (Core / UI / Art-3D-Data). |
| READY / REWORK | Agent | Ghi DOING, tên, giờ và phạm vi. Với REWORK phải đọc lỗi và tái hiện trước khi sửa. |
| DOING | Agent | Làm đúng task, cập nhật khi đạt mốc hoặc sau 15 phút. Tự test, lưu bằng chứng, trả Editor về trạng thái ban đầu, ghi REVIEW và dừng sửa. |
| BLOCKED | Người gặp trở ngại | Ghi nguyên nhân, bước tái hiện, phần đã làm và việc cần hỗ trợ. Quản lý xác minh rồi hướng dẫn tiếp hoặc hỏi chủ dự án khi cần quyết định. |
| REVIEW → CHECKING | Quản lý | Đối chiếu Docs, xem file thực tế, tự chạy lại ca chính và xem ảnh UI. Editor bận thì giữ CHECKING. Nếu lỗi, ghi mức độ, cách tái hiện, kỳ vọng và thực tế rồi chuyển REWORK. Đạt thì ghi APPROVED kèm danh sách file được phép commit. |
| APPROVED | Agent | Chỉ commit phần đã duyệt theo quy tắc bên dưới. Ghi hash và chuyển COMMITTED. Nếu phát hiện cần sửa thêm, trả REVIEW kèm lý do. |
| COMMITTED | Quản lý | Kiểm tra hash, nội dung, file thiếu/thừa và thay đổi còn lại. Đạt mới ghi DONE và mở các task READY tiếp theo đủ điều kiện (tối đa 3 task đang mở/làm song song ở các domain không chồng lấn sau GIT-00). Nếu sai, giao REWORK bằng commit bổ sung. |
| DONE | Quản lý | Đã nghiệm thu. Lỗi phát hiện sau này có task riêng. Khi toàn bộ hoàn tất, tổng kết và dừng lịch. |

Quản lý chỉ giao việc, kiểm tra, ghi bảng và lưu bằng chứng. Không sửa game. Khi DOING có chiếm Unity Editor, quản lý chỉ đọc tiến độ, không chiếm Unity. Sau 15 phút thiếu cập nhật thì nhắc một lần. Mọi thay đổi phạm vi phải ghi vào bảng.

## Điều phối song song có kiểm soát (Chỉ dẫn chủ dự án 2026-12-20)

- **Cổng tuần tự bắt buộc:** `HS-01` → `GIT-00` (commit gốc trên `main`) phải hoàn tất tuần tự trước khi chạy song song bất kỳ task nào. Các chuỗi phụ thuộc cứng giữ tuần tự: `HS-02` → `HS-03` → `HS-04`; `HS-11` → `QA-01` → `QA-02` → `QA-03` → `VFX-01`.
- **Phân tách domain độc lập (tối đa 3 luồng song song sau `GIT-00`):** Coordinator chỉ chia song song các task (hoặc subtask trong cùng 1 task lớn) không phụ thuộc nhau và không đụng chung file:
  - **Domain A — Core & NUnit (`Assets/Scripts/Core/**`, `Assets/Tests/**`):** Code thuần C# và test (`HS-02`, `HS-03`, `HS-05`, lõi `RunController` của `HS-07`). Không sửa scene hay UI.
  - **Domain B — UI & Scene (`Assets/Scripts/UI/**`, `Assets/Scripts/Editor/HaremSeekerUIBuilder.cs`, `Assets/Scenes/HaremSeeker_Main.unity`):** Tại một thời điểm chỉ 1 luồng được sửa scene `HaremSeeker_Main.unity` hoặc `HaremSeekerUIBuilder.cs`.
  - **Domain C — Art / 3D / Dữ liệu (`Assets/Art/**`, `ArtReview/**`, `Assets/Scripts/View3D/**`, `Assets/Resources/**`):** Concept `ART-xx`, 9-slice/icon, model 3D/rig, JSON Power/Hero/Card và bảng ngôn ngữ EN/VI. Có thể chạy song song hoàn toàn với Domain A và phần không trùng file của Domain B.
- **Ba khóa độc quyền của Coordinator (chống xung đột tuyệt đối):**
  1. **Một cửa Unity Editor:** Chỉ Coordinator điều khiển Unity Editor (`unity status`, `unity cmd`, Play Mode, chụp Game View, lưu scene), tuần tự từng task một. Worker chỉ làm trên workspace tách biệt (`share`/nhánh riêng) hoặc thư mục được cấp quyền riêng không đụng Editor.
  2. **Một cửa `TASKS.md`:** Chỉ Coordinator cập nhật trạng thái (`DOING` / `REVIEW` / `COMMITTED` / `BLOCKED`) và ghi nhật ký vào `TASKS.md`. Worker không sửa `TASKS.md`.
  3. **Một cửa Git commit:** Chỉ Coordinator ghép code, chạy kiểm thử cuối và `git add --` / `git commit` đúng danh sách file đã `APPROVED` cho từng task, không trộn file giữa các task song song. Nếu nhiều task cùng xong, tích hợp và gửi `REVIEW` lần lượt từng task sạch sẽ.

## Khi cần tạo lại concept hoặc asset

- Quản lý phụ trách định hướng mỹ thuật. Đối chiếu màn thật với ../Docs/ConceptArt/UI/Portrait theo tên màn và yêu cầu UX trong Docs. Agent chủ động báo lệch style, thiếu asset, bố cục khó dùng hoặc chữ khó đọc bằng ảnh và lý do.
- Quản lý quyết định sửa layout hay tạo lại ảnh. Nếu cần ảnh mới, ghi task ART-xx với màn đích, vấn đề, ảnh tham chiếu, phần cần giữ, kích thước, độ trong suốt và tiêu chí duyệt. Tạm để task phụ thuộc ở WAIT, ghi rõ tiếp tục từ đâu. Nếu có thay đổi dở, tách danh sách file để tránh commit lẫn.
- Agent thực thi dùng ImageGen tạo concept mới, lưu ở ArtReview/ART-xx/ trong repo, giữ bản cũ và ghi đường dẫn phiên bản vào REVIEW. Nếu thiếu công cụ thì báo BLOCKED. Không tự ghi đè Docs hay thay asset đang dùng.
- Quản lý xem ảnh và duyệt phiên bản cụ thể. Với task chỉ tạo concept, nghiệm thu trên ảnh. Khi concept DONE, mở task sản xuất asset và tích hợp Unity. Agent tách nền, khung 9-slice, icon và các trạng thái nút theo nhu cầu. Chữ, số liệu và nút tương tác do UI dựng. Không dán nguyên concept làm màn chơi.
- Duyệt lại trong Game View với dữ liệu thật. Giữ phong cách anime fantasy đảo nổi, kính navy, viền vàng, cyan, motif hex. Model 3D tạm thô được phép nếu nhận ra dáng, hệ, vũ khí và hành động.

## Kiểm thử và bàn giao

- Dùng unity status để xác nhận đúng project, unity cmd console status để kiểm tra compile và lỗi. Làm theo mục chuẩn kiểm tra trong TASKS.md. Không mở Editor thứ hai trên project, xóa log hay làm mất scene chưa lưu.
- Với UI, thử 9:16 và 9:20 ở Game View nguồn, kiểm tra safe area, độ rõ, thao tác, điều hướng, trạng thái disabled/selected và hồi quy. Lưu ảnh trước/sau khi sửa. Ghi rõ phần chưa kiểm chứng.
- Lưu log và ảnh kiểm thử riêng tại Logs/QA/<ID>/<lần>/agent hoặc manager. Dẫn đường dẫn trong báo cáo. Tài sản nguồn được duyệt phải lưu ngoài Logs.
- Mẫu báo cáo trong TASKS.md
  - Giờ UTC+7 | ID | tên | trạng thái | mục tiêu và thay đổi
  - File liên quan | cách chạy | kỳ vọng và kết quả | số test pass/fail | Console
  - Ảnh/log | phần chưa test | rủi ro | bước tiếp | hash nếu đã commit

## Tiêu chí duyệt UI và cảm giác chơi

- Agent có thể dùng Blender MCP tại localhost:9876 khi task cần mesh tạm hoặc hình học cho VFX. Kiểm tra kết nối và scene trước khi dùng, giữ nguyên nội dung đang làm của người dùng. Không cần mở Blender cho task UI hay gameplay.

- Giai đoạn Lite giữ model tạm, chỉ cần phân biệt phe, nhân vật và mục tiêu. Hoãn nâng cấp model, particle, shader hiệu ứng và diễn họa kỹ năng. Vẫn cần phản hồi nút, chuyển cảnh UI, preview khi kéo, chỉ báo trúng đích, HP và âm thanh theo task.
- Với mỗi màn thay đổi, quản lý tự mở concept và ảnh Game View cùng trạng thái để so. Ghi tên hai ảnh, tỷ lệ, điểm lệch, vùng cần sửa và tiêu chí kiểm lại. Xem bố cục tổng thể, tỷ lệ khung, khoảng cách, font, màu, chất liệu, icon, độ nổi bật của hành động chính và khả năng đọc trên nền thật. Lệch đáng kể chưa giải thích được thì REWORK. Cho phép điều chỉnh có lý do để dễ đọc, tránh tai thỏ hoặc thao tác tốt hơn.
- Chơi trực tiếp ở tốc độ thường và x2, thử chạm nhanh, kéo rồi hủy, thả sai, thiếu năng lượng, thao tác lúc đổi lượt, pause và tiếp tục. Kiểm tra phản hồi ngay khi chạm, nhịp ra bài và cập nhật sát thương, không nhận lệnh đôi, không mất input hợp lệ, không còn khoảng chờ vô ích. Ghi lại khoảnh khắc gây khó hiểu và cách tái hiện.
- Đo trong cùng cảnh sau khi tải xong, ghi thiết bị, Editor hay build, mức 30/60 FPS, thời gian khung hình và đỉnh giật khi thao tác. Đối chiếu ngân sách 33,3/16,7 ms tương ứng. Điều tra giật lặp lại bằng Profiler. Ảnh tĩnh chỉ dùng để duyệt ngoại hình. Nếu chưa chạy được thì ghi chưa xác minh và giữ CHECKING.
- Sau HS-11, quản lý tự chuyển từng QA-01..03 từ WAIT sang CHECKING, không giao agent tự duyệt. Ghi riêng phiên bản, bước chơi, bằng chứng và kết luận từng lượt. Nếu lỗi, giữ lượt bị chặn, mở một FIX hoặc ART cho agent, kiểm tra lại sau commit và chạy lại lượt bị ảnh hưởng. Chỉ mở VFX-01 khi cả ba lượt đạt trên bản đã kiểm tra, không còn lỗi cản trở chơi, sai UI đáng kể hoặc khựng lặp lại. Không tự chuyển sang nâng cấp model.

## Git theo từng task

1. HS-01 là khảo sát chỉ đọc. Nếu main chưa có commit, sau khi duyệt khảo sát, quản lý mở riêng GIT-00 trước mọi thay đổi game hoặc art. Agent kiểm kê .gitignore, RULES.md, TASKS.md, Assets, Packages và ProjectSettings, loại file sinh tự động, bí mật và dữ liệu ngoài dự án. Bàn giao danh sách để duyệt trước khi tạo commit gốc. Nếu đã có commit gốc thì xác minh và bỏ qua GIT-00.
2. Mỗi task thay đổi code, asset, cấu hình hoặc tài liệu bàn giao cần ít nhất một commit riêng sau APPROVED. Task lớn có thể tách thành các phần được duyệt riêng. Task chỉ khảo sát, kiểm tra hoặc cập nhật trạng thái thì quản lý có thể chuyển CHECKING thẳng sang DONE, ghi lý do miễn commit. Không tạo commit rỗng.
3. Trước commit, xem git status --short, git diff và git diff --cached. Chỉ git add -- các đường dẫn đã duyệt, gồm .meta tương ứng của Unity. Không dùng git add . hoặc -A. Nếu index có phần của người khác, dừng và báo BLOCKED, không tự unstage.
4. Kiểm tra git diff --cached --stat, git diff --cached --check và nội dung staged. Không đưa Logs, cache, ảnh QA, khóa ký hoặc thay đổi ngoài task vào commit. Trừ GIT-00 hoặc task quản lý tài liệu cụ thể, để nhật ký TASKS.md ngoài commit game.
5. Ví dụ tiêu đề commit
   - chore(GIT-00): record initial Unity project
   - feat(HS-02): implement hex grid and card definitions
   - art(ART-01): revise battle HUD concept
6. Sau commit, ghi git rev-parse HEAD và file còn thay đổi vào bảng. Quản lý kiểm tra git show --stat <hash>, git show <hash> và git status --short. Không yêu cầu commit mới chỉ để ghi hash của chính commit vừa tạo.
7. Không tự push, reset, clean, amend, force, xóa lịch sử hoặc hoàn tác thay đổi của người khác. Nếu có lệnh trực tiếp của chủ dự án mâu thuẫn với quyền commit, ghi BLOCKED và chờ làm rõ.
