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
