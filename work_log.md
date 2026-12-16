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
