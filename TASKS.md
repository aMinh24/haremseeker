# HaremSeeker Lite · Bảng giao việc và nghiệm thu

Dùng chung file D:\RS\HaremSeeker\TASKS.md trên máy này. Quản lý giao và duyệt việc. Phía thực thi chỉ Coordinator ghi bảng, nhận READY hoặc REWORK và phân công worker. Đọc lại file trước khi ghi, sửa đúng hàng và nối thêm nhật ký.

## Phạm vi và nguồn chuẩn

- Làm trong D:\RS\HaremSeeker. Chỉ đọc ../Docs, ../Document, ../mb-runeseeker-unity-game-mobile và ../nakama-unity. Không nhập cả dự án cũ.
- Ưu tiên yêu cầu người dùng, rồi ../Docs/01-Core-Battle/00-Demo-Vertical-Slice-Spec.md cho luật Lite và ../Docs/00-UI-Screen-Spec.md cho màn hình. Xem 00-Concept-Art-And-UX.md, 00-Vision-Scope-And-Theme.md và ConceptArt/UI/Portrait trong Docs. Dùng CORE-01..06 để giải thích chi tiết tương thích. Khi mâu thuẫn, ghi quyết định vào nhật ký.
- Offline. Không mở rộng sang server, tài khoản, PvP, NFT, shop, gear, quest hay IAP. Nếu giữ ASYNC PVP trên sảnh, hiển thị rõ trạng thái chưa mở. Model 3D tạm thô nhưng phân biệt được hệ, dáng, vũ khí và hành động. 11 concept dọc là tham chiếu đang chờ duyệt, chưa phải texture cuối.
- Giữ scene Assets/Scenes/HaremSeeker_Main.unity, tận dụng Scripts/UI, View3D, prefab và art hiện có. Kiểm tra HaremSeekerUIBuilder trước khi đổi UI sinh tự động. Tránh ghi đè scene chưa lưu. Chỉ commit theo RULES.md sau APPROVED. Không tự reset hay push.

## Quy trình

**Đọc [RULES.md](RULES.md) trước khi nhận việc.** Quản lý và Coordinator kiểm tra mỗi 5 phút theo lịch riêng. Trước GIT-00 DONE chỉ làm GIT-00. Sau đó tối đa ba việc độc lập. Coordinator ghi tên worker, file được sửa và tiến độ từng việc sau mỗi mốc hoặc 15 phút. Worker không dùng Unity, không sửa bảng, không stage hay commit. Coordinator tích hợp, kiểm thử và bàn giao REVIEW lần lượt. Khi bàn giao Editor cho quản lý, chờ trả Editor trước khi dùng lại hoặc làm Unity biên dịch lại.

READY / REWORK → DOING → REVIEW → CHECKING → APPROVED → COMMITTED → DONE

Chỉ quản lý duyệt và mở task tiếp. Agent chỉ commit phần đã APPROVED. Khảo sát thuần túy có thể miễn commit. Sau HS-01 kiểm tra commit gốc, nếu chưa có thì mở GIT-00 trước HS-02. Khi cần đổi concept, quản lý giao ART-xx riêng theo RULES.md.

## Hàng việc

| ID | Trạng thái | Phạm vi và điều kiện nghiệm thu |
|---|---|---|
| HS-01 | DONE | Khảo sát Play Mode hiện tại, chưa sửa game. Chạy Title → Lobby → Quick 3v3 → đánh bài → End Turn → Result nếu tới được. Mở PLAY và từng tab. Đối chiếu 11 concept, ghi từng màn chạy thật / dữ liệu mẫu / thiếu / bị chặn cùng đường dẫn code. Chụp ít nhất Title, Lobby, Battle và lỗi nếu tới được. Ghi rõ bước chặn, Console và ba lỗi ưu tiên. Đạt khi quản lý tái hiện được kết quả khảo sát, chưa đòi game hoàn chỉnh. |
| GIT-00 | APPROVED | Kiểm kê và trình duyệt danh sách file cho commit gốc, chỉ commit sau APPROVED. Quản lý kiểm tra hash trước khi mở task sửa game. Nếu đã có baseline thì ghi nhận hash và bỏ qua. |
| FIX-01 | WAIT | C · P0 UI-08, chỉ Assets/Scripts/View3D/GrayboxBackdropRig.cs. Sau GIT-00, sửa góc camera và khung hình theo khoảng trống HUD hiện có. Giữ 20 ô, tháp và 6 nhân vật nhìn rõ, không để log, HP và bài che sân. Kiểm tra đích xoay khi vừa di chuyển vừa LookAt trong ApplyCamera. Thử 3 lần từ Lobby và Rematch cả 9:16 và 9:20 sau tween, đối chiếu concept 05. Giữ model hiện tại. Nếu cần sửa HUD, báo quản lý để giao riêng sau khi B rảnh. |
| UI-01A | WAIT | B · Sau GIT-00, chỉnh riêng Title theo 00-ui-title-portrait.jpg. Kiểm tra phần tháp bị khung tiêu đề che, phân cấp chữ, độ rõ nút và thanh tải. Chỉ sửa BuildUI01_Title trong HaremSeekerUIBuilder.cs, TitleScreenController.cs và phần Title trong HaremSeeker_Main.unity. Coordinator kiểm tra diff, không ghi đè màn khác. Ảnh trước/sau 9:16 và 9:20, chạm nhanh chỉ vào Lobby một lần. Boot dữ liệu thật thuộc HS-10. |
| HS-02 | WAIT | Game.Core thuần C# và NUnit. Bàn 20 hex, tọa độ hai phe, deploy 3 vị trí hợp lệ, 6 Hero, 12 UH × 12 TH, 12 cặp mặc định. Test ô trùng, sai phe, 144 cặp và seed lặp lại. |
| HS-03 | WAIT | IBattleSession cho Quick Match. Intent → 3 Energy, rút tối đa 4, đánh tức thì, discard/reshuffle → địch → tháp và tick cuối lượt. Test sai mục tiêu không mất bài, thiếu Energy, hết bộ, thắng/thua/hòa và log xác định. |
| HS-04 | WAIT | UI-08 nối session thật, bỏ trạng thái trùng trong HUD. Địch trên 2–3–2–3, ta dưới 3–2–3–2. Deploy, Ready, kéo thẻ lên unit hoặc hex có preview và hủy, xem bộ/nọc bỏ, End Turn. HP, Block, Energy, Intent, trạng thái và countdown khớp core. Chơi được đến kết quả. |
| HS-05 | WAIT | Hoàn tất kỹ năng 6 Hero, 3 loại địch, AI, 14 status, 4 hệ Lv1–2, ô khóa, đứng trên ô, cộng hưởng, bẫy, tháp và thực thể phụ. Test thứ tự tick, stack, hết hạn, tử trận và hiệu ứng hai nửa theo DEMO-01. |
| HS-06 | WAIT | UI-09 và UI-10 phần trận. Thống kê thật, Rematch, Lobby, replay trận cuối cùng khớp kết quả, Pause/Resume/Forfeit. Phản hồi bài và sát thương rõ, Skip, x1/x2 không đổi kết quả. Perf HUD đo thật và pool số nổi. Hoãn diễn họa đến VFX. |
| HS-07 | WAIT | UI-06, 07a/b. RunController giữ HP, deck và Power qua Combat → chọn Power → Camp → Elite → Boss + tháp. 6 Power JSON, chọn 1/3, thưởng hoặc bỏ qua, hồi 30% hoặc xóa bài, khóa node, bỏ run, thua, tổng kết và chơi lại. Không nhận thưởng hai lần. |
| HS-08 | WAIT | UI-02/03/04. Sảnh đảo nổi 3 chính + 3 dự bị, dock, Team A/B, EQL, kéo xếp 3/6, lưu local, chi tiết chỉ số và preview kỹ năng. Quick Match và Run dùng đúng đội đã lưu. |
| HS-09 | WAIT | UI-05. Inspector hai nửa, lọc sao/hệ/loại, lưới 3 cột, tab 12+12, deck test dùng được khi vào trận. DualCardView chung với HUD và thưởng, 3 khung 9-slice và 24 icon rõ nghĩa. |
| HS-10 | WAIT | UI-01 và phần còn lại UI-10. Boot, tutorial hai lượt, EN/VI đủ dấu, BGM/SFX, quality, FPS, cutscene và lưu tùy chọn. Kiểm tra nút Back, overlay chặn click xuyên và khôi phục sau pause. |
| HS-11 | WAIT | Nghiệm thu bản Lite. So 11 màn với concept, chạy Quick Match và cả run 5 node, thua/thắng, replay, khởi động lại. NUnit xanh, ghi số đo profiler, kiểm tra build offline trên target sẵn có, nêu rõ thiết bị chưa test và lỗi còn lại. |
| QA-01 | WAIT | Chỉ quản lý. Lượt 1 từ khởi động mới qua sảnh, Squad, Heroes, Deck, Settings và Quick Match đến Result. So ảnh với concept, thử EN/VI, kéo hủy, sai đích, pause, thua và rematch. |
| QA-02 | WAIT | Chỉ quản lý. Lượt 2 chơi trọn 5 node đến thắng Boss, kiểm HP, bài, Power, thưởng, Camp, tổng kết và replay. Hoàn tất đối chiếu 11 concept ở 9:16 và 9:20. |
| QA-03 | WAIT | Chỉ quản lý. Lượt 3 khởi động lại, đổi đội và deck, thử nhánh Camp khác, bỏ run rồi chơi lại. Kiểm tra nhịp thao tác, x1/x2, frame time, Console, hồi quy và các lỗi từng phát hiện. |
| VFX-01 | WAIT | Chỉ sau ba lượt QA đạt. Agent làm mẫu một đòn và một lá bài có phản hồi trúng đích, đo trước/sau và kiểm độ rõ HUD. Quản lý duyệt mẫu rồi giao từng task mở rộng theo DEMO-01, gồm ba cấp diễn họa, ultimate 1.6–2.2s, Skip, kiểm tra x1/x2 và hồi quy. Chưa nâng cấp model. |

## Công cụ cho Coordinator và worker C

- Đã cài [Sculta](https://github.com/wrong-nebula/sculta) 0.4.7 ngoài repo. Từ thư mục làm việc riêng của task, chạy PowerShell với đường dẫn tuyệt đối sau, thay tên file theo mẫu cần dựng.
  ~~~powershell
  $sculta = 'D:\RS\Tools\sculta\node_modules\.bin\sculta.cmd'
  & $sculta eval --strict --scene --out prop.obj --render preview.png --view iso prop.pipe
  ~~~
- Dùng khi cần hình khối đơn giản cho ô hex, tháp, vũ khí hoặc phụ kiện. Kiểm tra ảnh, tỉ lệ, trục, pivot và số tam giác trước khi Coordinator nhập Unity. Giữ nguồn .pipe và asset được duyệt riêng theo task. Không đưa node_modules, tool hay ảnh QA vào Assets. Blender MCP localhost:9876 có thể dùng để chỉnh thêm khi cần. Không tự mở việc nâng cấp model trong giai đoạn Lite.

## Chuẩn kiểm tra trực tiếp

- Từ thư mục project chạy unity status, xác nhận đúng project, rồi unity cmd console status. Không mở batch Editor thứ hai. Không xóa log. Chỉ vào Play khi không có nguy cơ mất chỉnh sửa. Dùng unity list để tra lệnh trên phiên đang mở.
- Ví dụ chụp sau khi tạo thư mục đích và đặt Game View dọc tương ứng, thay tên file mỗi lần
  unity cmd capture game_view --width 540 --height 960 --output-path D:/RS/HaremSeeker/Logs/QA/HS-01/title.png
- So ảnh thật với concept cùng tên màn, không dựa số thứ tự ảnh. Kiểm tra 9:16 và màn dài 9:20 cho thay đổi UI, Canvas 1080×1920 Match 0.5, safe area. Xác minh tỷ lệ Game View nguồn, chỉ đổi kích thước PNG không chứng minh layout thích ứng.
- Anime fantasy đảo nổi, navy kính tối, viền vàng, cyan nhấn tương tác, chữ sáng rõ, motif hex. Kiểm tra phân cấp, khoảng trống, tương phản, icon, pressed/selected/disabled, vùng ngón cái và kéo thả. Không dùng ảnh chụp nguyên màn thay UI. Không chồng chữ, cắt nút hay để nút giả trong phạm vi Lite.
- Mọi task thay đổi game cần compile sạch, không phát sinh exception hoặc cảnh báo mới, kiểm tra hồi quy luồng liên quan. Ghi rõ ca chưa chạy. Quản lý chỉ sửa bảng và lưu bằng chứng kiểm tra.

## Nhật ký

Mẫu — Giờ UTC+7 | ID | người | trạng thái | thay đổi/file | cách chạy + kỳ vọng/thực tế | test, Console, ảnh | tồn đọng và bước tiếp.

- 2026-12-19 23:35 | Quản lý | Khởi tạo | Unity 6000.3.22f1 ready, CLI beta.8, Console 0 lỗi / 0 cảnh báo. Ảnh Logs/manager-portrait.png xác nhận Title 540×960. Capture mặc định trả 1280×720 bị kéo ngang. Chưa xác minh Play Mode. BattleHudController giữ HP và bài tại UI, ResultModalController chưa có Replay. Chờ HS-01.

- 2026-12-19 23:53 | Quản lý | Nhắc nhận HS-01 | Agent thực thi đọc RULES.md, ghi DOING và giờ nhận trước khi khảo sát. Nếu không thể bắt đầu, ghi BLOCKED kèm nguyên nhân.

- 2026-12-20 08:52 | HS-01 | Agent thực thi | DOING | Nhận task HS-01: khảo sát Play Mode hiện tại (Title → Lobby → Quick 3v3 → đánh bài → End Turn → Result, PLAY & các tab), đối chiếu 11 concept, chụp ảnh bằng chứng và tổng hợp 3 lỗi ưu tiên (chưa sửa game).

- 2026-12-20 09:00 | HS-01 | Agent thực thi | REVIEW | Khảo sát Play Mode (không sửa game): chạy thông Title → Lobby → Quick 3v3 → đánh bài → End Turn → VICTORY (Turn 11, 31 thẻ), mở PLAY (SkyMap + Reward Node 1 + Camp Node 2), AsyncPvP (mở RunIntro giả), Squad/Deck/HeroDetail và Settings/PerfHUD/Tutorial.
  - File liên quan: Assets/Scripts/UI/*, Assets/Scripts/View3D/GrayboxBackdropRig.cs, Assets/Scenes/HaremSeeker_Main.unity (chưa sửa) | Cách chạy: Play Mode Game View 540×960 (9:16), CanvasScaler 1080×1920 Match 0.5 | Kết quả: 11/11 màn mở được bằng dữ liệu mẫu DemoUIDataCatalog; chưa có Game.Core/IBattleSession/RunController/NUnit nên đánh bài chỉ bấm 1 chạm (chưa kéo lên Hero/Hex), Squad chưa lưu/truyền sang Battle, Node 2 ghi Power Reward nhưng mở modal Thẻ, cả 5 node mở sẵn, Result thiếu Replay, Settings BGM/SFX/Quality/Cutscene chưa nối hệ thống | Test: chưa có NUnit | Console: 0 error / 0 warning (since cursor 8).
  - Ảnh/log: 13 PNG + báo cáo đối chiếu đủ 11 concept tại Logs/QA/HS-01/1/agent/ (01_title_540x960.png .. 10b_tutorial_540x960.png, survey_report.md) | Chưa test: Game View 9:20 thật, EN/VI | 3 lỗi ưu tiên: (1) Thiếu Game.Core/IBattleSession/RunController & test; (2) Battle HUD (LogPill & AllyBadge) che thân Ignis + 2 hàng hex dưới và text thẻ đáy bị nén chồng; (3) Lệch luồng SkyMap/Node2 Power & độ tương phản PerfHudPill tối khó đọc, hộp đen UI-01 che tháp, ASYNC PVP chưa khóa rõ | Bước tiếp: Quản lý đối chiếu ảnh/báo cáo và duyệt HS-01 (khảo sát thuần túy, miễn commit), rồi mở GIT-00 trước HS-02.

- 2026-12-20 09:05 | Chủ dự án | Cập nhật quy trình | Cập nhật RULES.md sang mô hình 1 Coordinator + tối đa 3 worker song song trên các domain không chồng lấn (Core / UI / Art-3D-Data) sau khi hoàn tất HS-01 và GIT-00. Giữ 1 cửa duy nhất cho Unity Editor, TASKS.md và Git commit từng task.

- 2026-12-20 09:07 | HS-01 | Quản lý | DONE | Duyệt khảo sát, miễn commit. Game vẫn chưa đạt. Bằng chứng Logs/QA/HS-01/1/manager/ gồm title, lobby, battle, turn2, battle-long, result, power và console.txt. Chạm Title → Quick 3v3 → Ember Strike → End Turn, Golem 68→54, tháp 3→2. Chạy tiếp bằng sự kiện nút tới Victory lượt 11 với 29 lá, không có Replay. MapNode_1 (đảo thứ hai) mở chọn thẻ thay vì Power, xác nhận SkyMapScreenController dòng 119. HS-07 cần khóa node và sửa thưởng.
  - So với 05-ui-battle-hud-portrait.jpg, lỗi nghiêm trọng hơn ảnh agent. Trên Game View thật 540×960 và 540×1200, camera dừng ở góc X 38,82°, tháp sát đáy vùng chơi, gần toàn bộ sân bị che. Giao FIX-01 sau baseline. Console 0 lỗi, 2 cảnh báo DOTween tăng capacity khi kích hoạt liên tiếp 28 lá trong vòng lặp QA, chưa kết luận xảy ra ở nhịp chơi thường. Chưa duyệt độ mượt. Đã trả Game View 540×960, dừng Play, tắt autoTick, scene sạch.
  - GIT-00 READY. Chỉ kiểm kê và gửi REVIEW trước khi commit. Thứ tự tiếp theo FIX-01 rồi HS-02.

- 2026-12-20 09:09 | GIT-00 | HaremSeeker Coordinator | DOING | Nhận task GIT-00 (tuần tự trước song song): kiểm kê .gitignore, RULES.md, TASKS.md, Assets, Packages và ProjectSettings, rà soát file sinh tự động, bí mật và dữ liệu ngoài dự án để trình duyệt danh sách commit gốc.

- 2026-12-20 09:11 | GIT-00 | HaremSeeker Coordinator | REVIEW | Hoàn tất kiểm kê baseline commit gốc (chưa git add / chưa commit, chờ Quản lý APPROVED):
  - File liên quan: .gitignore (1), RULES.md (1), TASKS.md (1), Packages/ (2), ProjectSettings/ (25), Assets/ (702: Art 202, Plugins 42, Prefabs 4, Resources 3, Scenes 5, Scripts 48, Settings 15, TextMesh Pro 367, TutorialInfo 12, root assets/metas 4) — tổng 732 file | Cách kiểm tra: git status --short -uall, git status --short --ignored -s, rà soát ProjectSettings & Plugins | Kết quả: .gitignore đã loại sạch Library/, Temp/, Logs/, UserSettings/, .vscode/, *.csproj, *.slnx; không có bí mật/keystore hay dữ liệu ngoài dự án; ghi chú ProfilerCaptures/ (đang rỗng) chưa có trong .gitignore | Test: không áp dụng | Console: 0 error / 2 warn cũ (compilationFailed=false).
  - Ảnh/log: Logs/QA/GIT-00/1/agent/baseline_inventory.md | Chưa test: chưa tạo commit (chờ APPROVED) | Rủi ro: thấp (TMP Examples & Extras + TutorialInfo là mẫu khởi tạo project, giữ nguyên trong baseline trừ khi muốn tách sau) | Bước tiếp: Quản lý duyệt danh sách file và chuyển GIT-00 sang APPROVED để Coordinator tạo commit gốc chore(GIT-00): record initial Unity project.

- 2026-12-20 09:10 | Quản lý | Điều phối | Thay thứ tự FIX-01 rồi HS-02 cũ. Chỉ sau GIT-00 DONE mở cùng đợt A HS-02 (Assets/Scripts/Core và Assets/Tests cùng .meta), B UI-01A và C FIX-01. Ưu tiên kiểm tra FIX-01 khi bàn giao. Một commit riêng mỗi task.

- 2026-12-20 09:13 | GIT-00 | Quản lý | APPROVED | Đã kiểm kê độc lập 732 file trên main, index rỗng, không thấy file khóa hay cache trong danh sách. Duyệt đúng .gitignore, RULES.md, TASKS.md hiện tại, Assets/ (702), Packages/ (2), ProjectSettings/ (25) theo Logs/QA/GIT-00/1/manager/baseline.txt. Coordinator kiểm tra staged khớp, commit gốc và báo hash. Chưa mở song song đến khi quản lý xác minh commit. Đã thử Sculta xuất OBJ và PNG ngoài Assets, xem mục công cụ.
