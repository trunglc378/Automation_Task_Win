# SATW 2.0 · Bảng công việc (TASK_BOARD)

Trạng thái: `TODO`, `IN_PROGRESS`, `BLOCKED`, `REVIEW`, `DONE`.
Cập nhật: 2026-12-16 · **136/136 phép kiểm tự động PASS** · Báo cáo 5: **66 Pass / 22 Blocked / 0 NotRun / 0 Failed**.

## P0 · Kiểm chứng nền tảng và tương thích
- [DONE] P0-01: Kiểm tra Git, nhánh `main`, build hiện tại và chạy kiểm thử tự động (`.\build.ps1 -Test`).
- [DONE] P0-02: Kiểm kê môi trường Windows x64, .NET Framework 4.8 (`csc.exe`), `winsqlite3.dll`, kiểm tra `.NET SDK`, `MSBuild`, `Tesseract`, `Inno Setup`.
- [DONE] P0-03: Kiểm chứng `upgrade-v2.sql` trên bản sao SQLite v1 bằng `winsqlite3.dll` thật và tích hợp `SqliteV2Store`.
- [DONE] P0-04: Lập và duy trì bộ tài liệu tiến độ (`IMPLEMENTATION_STATUS.md`, `TASK_BOARD.md`, `TECHNICAL_DECISIONS.md`, `TEST_RESULTS.md`, `HANDOVER.md`).

## P1 · Lõi ngoại tuyến M01–M04, M05 cơ bản, M12
- [DONE] P1-01: Triển khai `DesktopLease` (M03, FR-32), `WorkflowCatalog`, `WorkflowQueue` (cha-con kế thừa quyền), `WorkflowPackageService` (SHA-256 + kiểm phụ thuộc) và `OpenRpaCliAdapter` (TD-01).
- [DONE] P1-02: Triển khai `WindowsTargetProbe` (DPI, đa màn hình, đa cửa sổ trùng tên), `TargetGuard` (`AmbiguousTarget`), `WindowsInputAdapter` và manifest `PerMonitorV2` (`src/Bootstrap/app.manifest`).
- [DONE] P1-03: Triển khai `WorkflowRecorder` + `WindowsGlobalInputHook` (`WH_MOUSE_LL`/`WH_KEYBOARD_LL`, phím dừng khẩn `Ctrl+Shift+F12`, lọc mật khẩu) nối trực tiếp vào tab `SCR-02`.
- [DONE] P1-04: Triển khai `TabularDataAdapter` (CSV/JSON/XLSX OpenXML giữ `"001"` & tiếng Việt) và `ProfileStore` (offline mặc định, ngân sách 0).
- [DONE] P1-05: Nâng cấp UI WPF (`WorkflowsView.xaml` 6 tab tiếng Việt, nối `SqliteV2Store`, phục hồi phiên khi mở lại, xóa quy trình, khôi phục sao lưu).

## P2 · Tài liệu M05–M07, Lịch M11, Sao lưu M12
- [DONE] P2-01: Tích hợp schema SQLite v2 (`upgrade-v2.sql`), `SqliteV2Store` nối vào `App.xaml.cs` cho `knowledge_entry` và `personal_task`.
- [DONE] P2-02: Triển khai `DocumentIntake` (Regex + `ValidateDateField`), `TemplateRenderer`, `ReportBuilder`, `TesseractOcrEngine`, `OpenXmlDocumentReader` (`.docx`/`.txt`) và tab giao diện `SCR-07/08 · Tài liệu & Báo cáo`.
- [DONE] P2-03: Triển khai `TaskSchedulerService` (chống trùng `occurrence`, hoãn khi máy khóa, dời hạn +1 ngày độc lập lịch, `FileStabilityTracker`) + `DispatcherTimer` nền 30 giây trong WPF.
- [DONE] P2-04: Triển khai `BackupService` (SHA-256 + `PRAGMA integrity_check` + chống path traversal `..\` khi verify/restore).

## P3 · AI Online & Trợ lý học tập M08–M10
- [DONE] P3-01: Triển khai `ProviderRouter`, `OnlinePolicy`, `OnlineAiHttpClient` (HTTPS trừ loopback, timeout async, redact bí mật), `SessionConnector`, `SensitiveLogRedactor`, `RetentionCleaner`.
- [DONE] P3-02: Triển khai `AiPlanService`, `PlanValidator` và khung tạo/đánh giá/duyệt kế hoạch AI trên tab `SCR-06`.
- [DONE] P3-03: Triển khai `AnswerResolver` (`KnowledgeOnly`/`AiVerify`/`AiFirst`) và `SubmissionGuard` (`Suggest`/`Manual`/`Auto`).

## P4 · Hồi quy, Đóng gói & Nghiệm thu
- [DONE] P4-01: Rà soát độc lập Multi-Agent, sửa toàn bộ phát hiện bảo mật/vòng đời, chạy hồi quy **136/136 PASS**, phủ hết 31 ca `NotRun` Báo cáo 5 (**66 Pass / 22 Blocked / 0 NotRun**).
- [DONE] P4-02: Tạo kịch bản đóng gói offline x64 (`tools/package-offline.ps1`), kịch bản Inno Setup x64 (`tools/SATW-Setup.iss`, UTF-8 BOM) và Báo cáo 6 hướng dẫn sử dụng (`.md` & `.docx`).
- [BLOCKED] P4-03: Biên dịch bộ cài Inno Setup (`.exe`) khi có `iscc`, đóng gói kèm binary `tesseract.exe` + `vie`/`eng` và nghiệm thu 22 ca `Blocked` trên máy Windows sạch ngắt mạng.

## P5 · Tái định hướng AI-Centric MVP (Quan sát → AI Đa phương thức → Extension tự điền & nộp)
- [DONE] P5-01: Cập nhật tài liệu điều hành cốt lõi (`PROJECT_CONTEXT.md`, `TECHNICAL_DECISIONS.md`, `TASK_BOARD.md`, `IMPLEMENTATION_STATUS.md`) theo TD-05.
- [DONE] P5-02: Xây dựng lõi thu thập đầu vào (`ScreenCaptureService`: Clipboard text/ảnh, chụp vùng màn hình GDI/PNG) và `OnlineAiHttpClient.SendMultimodalAsync` (Gemini API + OpenAI-compatible JSON).
- [DONE] P5-03: Xây dựng `LocalBridgeServer` (`127.0.0.1:17890`, xác thực `X-SATW-Token`) và Chrome Extension Manifest V3 (`extensions/satw-chrome-bridge/`) đọc DOM, tự điền đáp án và nộp bài theo `SubmissionGuard`.
- [DONE] P5-04: Tích hợp tab **M10 · Trợ lý AI & Tự điền** vào `WorkflowsView.xaml` + `StudyAssistantTab.cs` (chọn Suggest/Manual/Auto, AI First/AI Verify/Knowledge Only, xem trước đáp án & gửi lệnh điền).
- [DONE] P5-05: Bổ sung kiểm thử tích hợp `StudyAssistantMvpChecks.cs`; `build.ps1 -OutputDir bin/Desktop223 -Test` đạt **260/260 PASS** (0 lỗi, 0 cảnh báo).
