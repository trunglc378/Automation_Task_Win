# SATW · Nhật ký triển khai

## 15/12/2026 · Bản thử kiểm tra văn bản trên Windows x64

**Mốc đối chiếu** — tài liệu v2.0 tại b147aeab. Mục tiêu đợt này là xử lý TXT cục bộ và bảo toàn trạng thái khi gián đoạn. Không phát hành bộ cài.

| Yêu cầu liên quan | Thay đổi | Cách xác minh |
|---|---|---|
| FR-08, FR-14, NFR-13 | WPF chọn nhiều TXT UTF-8, điều kiện tìm kiếm .satw, tệp kết quả riêng và tiến độ | Nhập chuỗi có dấu, thử dữ liệu sai UTF-8 và va chạm tên |
| BR-04, BR-06, FR-13–16 | SQLite v1 lưu dấu trước ghi, kết quả và sự kiện. Chặn tiếp tục khi chờ đối chiếu hoặc đã dừng | Mở lại kho, kiểm trạng thái và số lần adapter được gọi khi mất phản hồi |
| BR-11 | Rà soát phát hiện nguy cơ đưa bước ghi trung gian về PENDING. Chặn định nghĩa có tác động ngoài trước bước cuối và kiểm lại ở API riêng | Bốn phép thử chặn tác động giữa chuỗi, kiểm điểm lưu còn nguyên |
| FR-10–12 | Kiểm hợp đồng xử lý trang và soát trường qua cổng mô phỏng | Chỉ trang thiếu chữ đi qua bộ OCR giả. Trường chưa soát không được dùng |
| FR-19, FR-27 | Chính sách offline mặc định, quyền riêng và vô hiệu quyền cũ | Dùng delegate đếm lần gọi, không truy cập dịch vụ thật |
| NFR-02 | Kiểm đường dẫn cục bộ, tạo tệp tạm riêng rồi chuyển tên, giới hạn tệp cấu hình | Từ chối đường dẫn tương đối, UNC và ADS. Kiểm tra trước thao tác không loại bỏ hoàn toàn việc đổi đường dẫn đồng thời |

### Tái kiểm

Từ gốc dự án, dùng PowerShell 7 để chạy `.\build.ps1 -Test` trên Windows x64 có .NET Framework 4.8 và winsqlite3.dll. Mở `bin\Automation.exe` để thử thủ công theo mục 3.12 của SRS. Không dùng dữ liệu thật.

Windows PowerShell báo AuthorizationManager check failed khi gọi script. Không thay đổi chính sách máy. Trên PowerShell 7.6.9, build thành công, 24 phép kiểm tự động đạt. WPF chỉ kiểm nạp tài nguyên và tìm điều khiển. Hai phép ngắt dùng đích giả sau khi nhận tác động, trước khi xác nhận. Kết quả không thay đổi 88 ca NotRun trong Báo cáo 5. Không suy ra đã nghiệm thu OCR thật, OpenRPA, thao tác desktop, lịch, AI, phục hồi sau thoát hoặc sao lưu.

### Lược đồ và bàn giao

Lược đồ mới trong [Báo cáo 4](.docs/Bao%20cao%204/Report4_SDS_VIE.md) là đề xuất cho bản sao thử. Không áp dụng upgrade-v2.sql lên kho đang vận hành. Bản TXT chỉ đọc user_version = 1. Trước khi cho phép nhiều lần ghi mỗi bản ghi, cần lưu bằng chứng theo từng bước, kiểm tra đối chiếu sau khởi động lại và thử ngắt ở mọi biên giao dịch.

## 15/12/2026 · Triển khai lõi SATW 2.0 (P0–P4)
- **Người thực hiện**: Agent chính (Antigravity)
- **Phạm vi**: P0 (kiểm chứng SQLite v2 trên bản sao, lập tài liệu tiến độ), P1 (M01–M04, M05 cơ bản, M12), P2 (M05–M07, M11, sao lưu), P3 (M08–M10), P4 (kịch bản đóng gói offline `tools/package-offline.ps1`).
- **Lệnh kiểm tra**: `.\build.ps1 -Test` → **60/60 PASS** (0 lỗi biên dịch).
- **Giới hạn**: Chưa có binary `tesseract.exe`, `.NET SDK`, `iscc` trên máy hiện tại để tạo bộ cài Inno Setup và chạy nghiệm thu máy sạch.

## 15/12/2026 · Kiểm toán Multi-Agent, khắc phục chênh lệch và cập nhật Báo cáo 5
- **Điều phối**: Agent chính + 6 lượt agent phụ (2 Kiểm toán: Business/Test & Architecture/Review; 4 Triển khai/Kiểm thử chia 2 đợt song song: Agent A Domain/Application, Agent B Infrastructure/SQLite v2, Agent C WPF 5-tab UI, Agent D Report 5 CSV).
- **Khắc phục chính**:
  - Mở khóa SQLite v2 trong `RunRepository`, thống nhất `Cdecl` cho `winsqlite3.dll`, tạo `SqliteV2Store` lưu bền vững bảng v2 + `PRAGMA integrity_check` trong `BackupService`.
  - Bổ sung đọc/ghi JSON và Excel `.xlsx` (OpenXML bảo toàn `"001"` & tiếng Việt) trong `TabularDataAdapter`; bổ sung Win32 `SetForegroundWindow`/`SendUnicodeText`.
  - Gắn `DesktopLease`, `ReleaseAllHeldInputs()` (BR-10), `Step.Enabled`/`RetryLimit` vào `ExecutionCoordinator`; bổ sung kiểm phụ thuộc gói `.satwpkg`, `ReportBuilder` (lọc trùng, tồn cuối kỳ, tỷ lệ mẫu 0), `TemplateRenderer.RenderForReview`, `DocumentIntake.CreateWorkingCopy`, `KnowledgeStore.HasVerifiedConflict`, `AnswerResolver` fallback và `SessionConnector` (FR-34, BR-12).
  - Nâng cấp WPF `WorkflowsView.xaml` thành 5 tab tiếng Việt nối thật tới các dịch vụ lõi trong `App.xaml.cs`.
  - Cập nhật trung thực 4 tệp CSV Báo cáo 5 (`35 Pass / 22 Blocked / 31 NotRun / 0 Failed` trên tổng 88 ca).
- **Lệnh kiểm tra**: `.\build.ps1 -Test` → **93/93 PASS** (0 lỗi, 0 cảnh báo).

## 15/12/2026 · Ban hành Báo cáo 6 — Hướng dẫn sử dụng phần mềm SATW 2.0
- **Tệp mới**: `.docs/Bao cao 6/Report6_Huong_Dan_Su_Dung_SATW_2.0_VIE.md` và `.docs/Bao cao 6/Report6_Huong_Dan_Su_Dung_SATW_2.0_VIE.docx`.
- **Chuẩn trình bày**: Áp dụng kỹ năng `soan-thao-word-docx` và `dinh-dang-tai-lieu-theo-chu-de` (phông `Segoe UI`, bảng màu đồng bộ `#006D67`/`#17304A`/`#F2F5FA`, bảng lặp dòng tiêu đề `tblHeader` + `cantSplit`, đầu trang & số trang tự động).
- **Kiểm chứng đầu ra**: Đã kiểm tra cấu trúc XML của `.docx` (7 phần XML hợp lệ, 276 đoạn văn, 7 bảng biểu).

## 15/12/2026 · Hoàn thiện phủ 31/31 ca NotRun, Adapter Infrastructure, nối SQLite v2 WPF & Rà soát độc lập
- **Điều phối Multi-Agent**: Agent chính + 7 lượt agent phụ (2 Kiểm toán: Test/Report5 & Architecture; 4 Triển khai chia 2 đợt song song: Agent A Domain/App, Agent B Infrastructure, Agent C `V2CoverageChecks`, Agent D WPF/SQLite v2; 1 Rà soát độc lập Read-only).
- **Thay đổi chính**:
  - Domain & Application: `DocumentIntake.ValidateDateField`, `TaskSchedulerService.PostponePersonalDueDate` + `FileStabilityTracker`, `TargetGuard.EvaluateCandidates`/`EvaluateAsync`, `WorkflowQueue.EnqueueChild`, `AiPlanService`, `SessionConnector.ExecuteWithSessionCheckAsync`, `SensitiveLogRedactor` & `RetentionCleaner`.
  - Infrastructure: `TesseractOcrEngine` (CLI thật báo lỗi rõ khi thiếu binary), `OpenXmlDocumentReader` (`.docx`/`.txt`), `WindowsTargetProbe` (DPI/đa màn hình/đa cửa sổ), `LocalFilePath.EnsureWithinAllowedDirectory`, và vá lỗ hổng path traversal `..\` trong `BackupService.VerifyBackup`/`RestoreBackup`.
  - WPF (`App.xaml.cs`, `WorkflowsView.xaml`): nối trực tiếp `SqliteV2Store` cho Kho kiến thức, kiểm tra phục hồi run dở dang khi mở lại ứng dụng và thêm nút Khôi phục sao lưu có xác nhận tiếng Việt.
  - Sửa đủ các phát hiện từ Rà soát độc lập (path traversal `BackupService`, regex bí mật ngoặc kép JSON trong `SensitiveLogRedactor`, cảnh báo trung thực khi `sqliteV2Store == null`, `TrimEnd('\\','/')` cho `--tessdata-dir`).
- **Lệnh kiểm tra**: `.\build.ps1 -Test` → **130/130 PASS** (0 lỗi, 0 cảnh báo).
- **Báo cáo 5**: **66 Pass / 22 Blocked / 0 NotRun / 0 Failed** trên tổng 88 ca.

## 16/12/2026 · Hoàn thiện Global Hook, 6 tab WPF, AI HTTP Client, Lịch nền, DPI PerMonitorV2 & Inno Setup
- **Điều phối Multi-Agent**: Agent chính + 4 agent phụ (Đợt 1 song song: Agent 1 Infra/Manifest/Inno & Agent 2 WPF UI/Wiring; Đợt 2 song song: Agent 3 `V2FullFeatureChecks` & Agent 4 Rà soát độc lập Read-only).
- **Thay đổi chính**:
  - `src/Infrastructure/WindowsGlobalInputHook.cs`, `OnlineAiHttpClient.cs`, `OpenRpaCliAdapter.cs`.
  - `src/Bootstrap/app.manifest` (`PerMonitorV2`) nhúng trong `build.ps1`; `tools/SATW-Setup.iss` (UTF-8 BOM) & cập nhật `tools/package-offline.ps1`.
  - Nâng cấp `src/Presentation/Views/WorkflowsView.xaml` (6 tab) và `src/Bootstrap/App.xaml.cs`: nối Global Hook vào `SCR-02`, thêm tab `SCR-07/08 · Tài liệu & Báo cáo`, khung duyệt kế hoạch AI trên `SCR-06`, Lịch cá nhân + `DispatcherTimer` 30s trên `SCR-11/12`.
  - Sửa triệt để phát hiện từ Rà soát độc lập: bắt buộc HTTPS trừ loopback & timeout async thực trên `OnlineAiHttpClient`, giữ delegate `readonly` + finalizer trên `WindowsGlobalInputHook`, lưu `SATW-Setup.iss` dạng UTF-8 BOM.
- **Lệnh kiểm tra**: `.\tools\package-offline.ps1` (gồm `.\build.ps1 -Test`) → **136/136 PASS** (0 lỗi, 0 cảnh báo), đóng gói offline thành công tại `dist\SATW-2.0-win-x64`.

## 16/12/2026 · SCR-02 · FR-02, FR-04–07, FR-09, FR-13

Ghi đích riêng cho từng bước Word/Chrome, kiểm handle/PID và dấu tiêu đề, tọa độ tương đối kèm kích thước và DPI. Thêm số lượt 1–999, dừng phát Ctrl+Shift+F11, xem trước bước, cuộn dọc, kéo chọn, tổ hợp phím và chặn dán clipboard cũ. Không tự chuyển đổi bản ghi cũ thiếu thông tin. Xem [hướng dẫn và giới hạn](.docs/REPLAY_GUIDE.md).

PowerShell 7 chạy `.\build.ps1 -OutputDir bin/Replay -Test` đạt 151 phép kiểm. DLL ở bin gốc bị khóa. Chưa nghiệm thu thao tác thật trên Word/Chrome, chưa xác minh URL/DOM hoặc nguyên nhân riêng của VTVgo.

## 16/12/2026 · SCR-02 · Quản lý bước

- Bổ sung xem chi tiết, ghép chuỗi gõ khi người dùng bật hiển thị, thêm, sửa, xóa và di chuyển bước. Phân biệt văn bản nguyên văn với lệnh phím. Giữ mã đích hoặc gắn lại theo lựa chọn.
- Ghi và phát Ctrl + nhấp, nhấp giữa. Sửa giải mã dấu gạch ngược trong tệp .satw, thay tệp khi lưu và kiểm tra phiên bản trước khi sửa.
- 175 kiểm tra đạt bằng build.ps1 -OutputDir bin/Replay -Test. Bản bin mặc định bị khóa Automation.Core.dll. Chưa xác minh luồng Chrome thực tế hoặc nguyên nhân mở VTVgo.

## 16/12/2026 · Khởi chạy lại quy trình

- Thêm kiểm tra tiêu đề ban đầu, gợi ý bước khớp và nút chạy từ bước chọn. Không tự bỏ qua bước. Kiểm tra phụ thuộc Ctrl+C trước khi phát. Bản ghi mới coi độ lệch tối đa 2 pixel theo mỗi trục là nhấp.
- Đã kiểm tra logic chọn điểm bắt đầu trên dữ liệu cục bộ ở chế độ chỉ đọc. Không gửi thao tác tới Chrome. Môi trường kiểm tra không truy cập được tiến trình trình duyệt bên ngoài để thử phát hoàn chỉnh.

## 16/12/2026 · Phục hồi tiêu điểm và tab Chrome

- Bổ sung chờ phục hồi có giới hạn, nhận diện cửa sổ Chrome cùng tiến trình và chọn tab qua UI Automation. Tạm dừng khi chưa xác minh được đích. Cho phép tiếp tục, thử lại, bỏ qua có xác nhận hoặc dừng. Không tự phát lại thao tác có thể đã gửi.
- Thêm bước mở liên kết theo tên qua cây trợ năng. Không can thiệp bản ghi ngoài dự án. Chưa có truy cập DOM trực tiếp hay xác minh URL.
- bin/Recovery và bin/Replay đạt 192 kiểm tra mỗi bản. bin/Automation.Core.dll đang bị khóa (CS0016). Chưa kiểm thử thực tế chuỗi 66 bước trên Chrome.

## 16/12/2026 · SCR-02 · Ghi linh hoạt

Bản mới bin/Flexible/Automation.exe. Đã thêm chọn phạm vi, duyệt từng cửa sổ trong phiên, định danh theo tên tiến trình và số thứ tự, lớp con trỏ đen viền trắng X/Y. Người dùng chốt chỉ ghi thao tác, không video. 200 kiểm tra đạt gồm tạo cửa sổ lớp hiển thị không kích hoạt và kiểm tra quyền phiên. Chưa thử trọn luồng tương tác thật, nhiều màn hình và DPI. Tiếp tục từ .docs/CONTINUE_SATW.md.

## 16/12/2026 · Chrome · Bản Tabs

Đã kiểm tra chỉ đọc bản ghi 241 bước. Kế hoạch phát nhận diện các cặp 1–2, 17–18, 26–27 thành Ctrl+T và Ctrl+L. Bổ sung chọn tab theo đích, Ctrl+W tường minh, xác nhận thay đổi tiêu đề theo đoạn trong lượt, tìm cửa sổ khi cần. 206 kiểm tra đạt. Chưa phát trực tiếp trên Chrome. Bản mới bin/Tabs/Automation.exe.

## 16/12/2026 · Desktop · Bước 34–35

Xác minh chỉ đọc bản ghi 241 bước. Đích là Program Manager. Kích thước thực tế và bản ghi 3840×1507 DPI 96. Gốc (-1920,0). Điểm 34 (639,448) và 35 (647,433) đều nằm trong vùng SATW. Bổ sung thu nhỏ SATW, kiểm tra lại trước khi gửi chuột, phân biệt vật cản với đổi kích thước/DPI, ẩn con trỏ phụ khi tạm dừng. bin/Desktop/Automation.exe đạt 212 kiểm tra. Chưa chạy thật quy trình 241 bước.

## 16/12/2026 · Desktop 2 · Bước 34

Đã quan sát SATW và cửa sổ Chromium lần lượt che điểm (639,448) tại hai lần kiểm tra. Thu nhỏ SATW trước khi chờ lấy tiêu điểm cho Progman. Bổ sung nút Hiện Desktop chỉ khi bước chuột chưa gửi và xác minh đúng đích. Bản bin/Desktop2/Automation.exe đạt 214 kiểm tra. Đã xác minh shell và tọa độ ở chế độ chỉ đọc, chưa phát thật.

## 16/12/2026 · Desktop 2.1

Đã xác minh cửa sổ đang mở mang tiêu đề cũ. Tạo Chay-SATW.cmd trỏ bin/Desktop2/Automation.exe. Đã biên dịch lại cả bin/Automation.exe. Bổ sung kiểm tra điểm không phát thao tác, giữ nguyên lý do khi dừng từ hộp thoại. 217 kiểm tra đạt ở bin/Desktop2. Chưa phát thật 241 bước.

## 16/12/2026 · TD-05 · Tái định hướng AI-Centric & Xây dựng MVP M10 End-to-End

- **Yêu cầu liên quan**: FR-19, FR-26, FR-27, FR-29, FR-30, TD-05.
- **Tài liệu điều hành đã cập nhật**: `.docs/PROJECT_CONTEXT.md`, `.docs/TECHNICAL_DECISIONS.md` (TD-05), `.docs/TASK_BOARD.md` (P5), `.docs/IMPLEMENTATION_STATUS.md`.
- **Mã nguồn mới & nâng cấp**:
  - `src/Domain/StudyTaskContracts.cs`, `src/Application/StudyAssistantOrchestrator.cs`: vòng lặp Quan sát → AI / Kho kiến thức → Lệnh điền & nộp theo `AnswerResolver` + `SubmissionGuard`.
  - `src/Infrastructure/OnlineAiHttpClient.cs`: bổ sung `SendMultimodalAsync` hỗ trợ **Gemini API** và **OpenAI-compatible** (văn bản + ảnh PNG base64, bắt buộc quyền `DataClass.Screenshot`).
  - `src/Infrastructure/ScreenCaptureService.cs`: đọc chữ/ảnh từ Clipboard và chụp vùng màn hình bằng Win32 GDI + lớp phủ WPF.
  - `src/Infrastructure/LocalBridgeServer.cs` + `extensions/satw-chrome-bridge/` (`manifest.json`, `content.js`, `popup.html`, `popup.js`, `README.md`): cầu nối `127.0.0.1:17890` có `X-SATW-Token` và Chrome Extension Manifest V3 đọc DOM câu hỏi, tự điền theo nội dung đáp án, chỉ bấm nộp khi `allowSubmit=true` (có dừng an toàn nếu gặp CAPTCHA).
  - `src/Presentation/Views/WorkflowsView.xaml`, `src/Bootstrap/StudyAssistantTab.cs`, `src/Bootstrap/App.xaml.cs`: thêm tab **M10 · Trợ lý AI & Tự điền**.
- **Kiểm chứng**: `.\build.ps1 -OutputDir bin/Desktop223 -Test` → **260/260 PASS** (0 lỗi, 0 cảnh báo), bao gồm 27 phép kiểm mới trong `tests/Integration/StudyAssistantMvpChecks.cs`.
- **Phần chưa kiểm chứng**: Chưa chạy thử thủ công trên trình duyệt Chrome thật với khóa API Gemini/OpenAI thật.

## 17/12/2026 · Sửa luồng đọc DOM/điền đáp án Chrome Bridge (lỗi điền 0/13)

- **Hiện tượng**: M10 báo `Chrome báo cáo: đã điền 0/13 câu.`; popup Extension báo không tìm thấy câu hỏi trắc nghiệm trên trang bài tập `binhdinhocvusocand.mobifone.vn/e-learning/...`.
- **Nguyên nhân chính trong mã**:
  - `content.js` cũ chỉ dò vài selector cố định, yêu cầu control radio/checkbox phải hiện (`isVisible`) nên bỏ qua input bị ẩn bằng CSS, component `role="radio"/"checkbox"` hoặc option dựng bằng `div/li` class; không quét open shadow DOM; fallback `form/body` không map được câu hỏi.
  - Popup cũ chỉ gửi message tới top frame và `SATW_FILL` không tách/ánh xạ câu hỏi theo từng iframe; nếu bài tập nằm trong iframe hoặc SPA render lại, `questionId` lệch/không còn khối câu hỏi.
  - Kiểm tra CAPTCHA cũ dò cả chữ `recaptcha/hcaptcha` trong văn bản trang nên có thể chặn nhầm trang chỉ có dòng chân trang; đồng thời tìm nút nộp quá rộng (chữ `gửi`/`input[type=submit]` bất kỳ) có nguy cơ bấm nhầm nút ngoài bài thi.
- **Thay đổi**:
  - `extensions/satw-chrome-bridge/content.js`: viết lại bộ trích xuất theo control thực tế (label/input ẩn, `role="radio"/"checkbox"`, option class, text/textarea/contenteditable, shadow DOM), sắp thứ tự theo cây DOM/shadow, lọc input tìm kiếm/đăng nhập/thanh điều hướng; điền theo điểm khớp nội dung đáp án (không theo A/B/C/D), bỏ chọn checkbox sai, ưu tiên khớp câu hỏi theo nội dung rồi mới fallback `qid`; kiểm tra CAPTCHA theo iframe/widget thực; nút nộp chỉ khớp nhãn nộp bài chặt chẽ, bỏ qua nút trong header/nav và form đăng nhập.
  - `extensions/satw-chrome-bridge/popup.js`: đọc DOM bằng `scripting.executeScript` trên mọi frame, gộp câu hỏi theo thứ tự frame, ánh xạ lại câu hỏi khi fill theo nội dung + `qid`, chặn CAPTCHA nếu bất kỳ frame nào phát hiện, chỉ cho Auto nộp khi mọi câu của trang được ánh xạ đầy đủ trong đúng một frame.
  - `extensions/satw-chrome-bridge/manifest.json`: bật `all_frames`, `match_about_blank` và host permission http/https để đọc/điền được iframe khác origin.
  - `extensions/satw-chrome-bridge/README.md`: bổ sung bước Reload Extension và tải lại trang sau cập nhật.
- **Giữ nguyên an toàn**: `LocalBridgeServer` chỉ `127.0.0.1` + `X-SATW-Token`; Offline mặc định/`OnlinePolicy`, `DesktopLease`, `TargetGuard`, `SubmissionGuard` không đổi; Auto chỉ nộp khi mode `Auto` + `allowSubmit=true` + điền đủ tất cả câu + đúng một frame; Manual dừng chờ kiểm tra; chặn CAPTCHA; không lưu mật khẩu.
- **Kiểm chứng**:
  - `node --check` cho `content.js`/`popup.js`: PASS; `manifest.json` parse JSON: PASS.
  - Bộ thử DOM tổng hợp chạy bằng Chrome headless (`tests` tạm ngoài repo): trích xuất đúng 6/6 câu gồm radio ẩn, `role="radio"`, option class, checkbox nhiều đáp án, text input, shadow DOM; bỏ qua input tìm kiếm/đăng nhập; điền Manual đúng 6/6 (bỏ checkbox sai, nhập text, chọn radio/role/custom/shadow); Auto chỉ bấm nút `Nộp bài` của bài thi (không bấm nút `Gửi` header hay `Đăng nhập`); dòng chân trang nhắc reCAPTCHA không chặn nhầm, iframe CAPTCHA bị chặn điền (`filledCount=0`, có `blockedReason`).
  - `.\build.ps1 -Test` → **260/260 PASS**, exit code 0.
- **Phần chưa kiểm chứng**: Không truy cập được tên miền `binhdinhocvusocand.mobifone.vn` từ môi trường hiện tại (DNS không phân giải) nên chưa thử trên DOM thật của trang này. Cảnh báo chuyển tab trên trang là cơ chế giám sát focus/visibility của chính trang; Extension không can thiệp/vượt cơ chế đó — cần đóng cảnh báo/tải lại trang, giữ tab bài tập làm việc và tránh chuyển tab/cửa sổ khi đang đọc/điền. Nếu trang dùng canvas hoặc lớp phủ chặn DOM thì cần kiểm tra thêm DOM thực tế.

## 17/12/2026 · Sửa nhận diện CAPTCHA sai (chặn nhầm reCAPTCHA ẩn/badge v3)

- **Hiện tượng**: Extension báo `Phát hiện cổng xác minh chống bot (CAPTCHA) trên trang — dừng tự động theo quy tắc an toàn.` và không đọc/điền câu hỏi, trong khi trang chỉ gắn reCAPTCHA v3/ẩn (badge góc màn hình) hoặc nhúng iframe reCAPTCHA ẩn, không có cổng xác minh người dùng phải bấm.
- **Nguyên nhân**: `hasAccessRestriction()` trong `content.js` chặn mọi `iframe` có `src`/`title`/`name`/`id` chứa `recaptcha|hcaptcha|turnstile|cf-chl` mà không kiểm tra kích thước hiển thị, không phân biệt cấu hình `invisible`/badge, và chặn mọi phần tử khớp `.g-recaptcha, .h-captcha, .cf-turnstile, [data-sitekey]` chỉ với `isVisible` (badge reCAPTCHA v3 hiển thị 256×60 vẫn bị coi là CAPTCHA).
- **Thay đổi** (`extensions/satw-chrome-bridge/content.js`):
  - Chỉ chặn CAPTCHA khi iframe/widget thực sự hiển thị với kích thước có ý nghĩa (`>= 40×30` cho iframe, `>= 30×20` cho widget).
  - Bỏ qua iframe/widget cấu hình `data-size="invisible"`, `data-appearance="invisible"/"interaction-only"`, query `size=invisible`, hoặc nằm trong badge (`grecaptcha-badge`/`hcaptcha-badge`/`captcha-badge`).
  - Vẫn chặn reCAPTCHA v2 checkbox hiển thị, challenge `bframe`, hCaptcha hiển thị, Turnstile hiển thị và trang challenge Cloudflare; gọi `invalidateRoots()` đầu hàm để không dùng cache DOM cũ.
  - Giữ nguyên mọi quy tắc an toàn khác (Auto chỉ nộp khi đủ điều kiện, Manual dừng chờ kiểm tra, không vượt CAPTCHA thật).
  - `extensions/satw-chrome-bridge/README.md`: ghi rõ badge/invisible reCAPTCHA không bị coi là CAPTCHA cần dừng.
- **Kiểm chứng**:
  - `node --check` cho `content.js`/`popup.js`: PASS.
  - Fixture Chrome headless cho nhận diện CAPTCHA: `recaptcha_v3_badge`, `recaptcha_invisible_anchor_no_badge_class`, `recaptcha_invisible_widget_data_attr`, `recaptcha_hidden_iframe`, `hcaptcha_invisible_widget`, `turnstile_invisible_widget`, `footer_text_only` → **OK**; `recaptcha_v2_checkbox_visible`, `recaptcha_challenge_bframe_visible`, `recaptcha_v2_widget_visible`, `hcaptcha_visible`, `turnstile_visible`, `cloudflare_full_challenge_visible` → **BLOCKED**.
  - Chạy lại fixture bài tập cũ: trích xuất 6/6 câu, fill Manual 6/6 như trước.
  - `.\build.ps1 -Test` → **260/260 PASS**, exit code 0.
- **Phần chưa kiểm chứng**: Vẫn chưa truy cập được trang `binhdinhocvusocand.mobifone.vn` thật từ môi trường hiện tại để xác nhận chính xác loại CAPTCHA/iframe trang đang dùng; nếu sau khi Reload Extension vẫn bị báo CAPTCHA, cần kiểm tra trong DevTools (F12) xem iframe/widget nào đang hiển thị kích thước thực tế.
