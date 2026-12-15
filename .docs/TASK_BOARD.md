# SATW 2.0 · Bảng công việc (TASK_BOARD)

Trạng thái: `TODO`, `IN_PROGRESS`, `BLOCKED`, `REVIEW`, `DONE`.
Cập nhật: 2026-12-15 · **130/130 phép kiểm tự động PASS** · Báo cáo 5: **66 Pass / 22 Blocked / 0 NotRun / 0 Failed**.

## P0 · Kiểm chứng nền tảng và tương thích
- [DONE] P0-01: Kiểm tra Git, nhánh `main`, build hiện tại và chạy kiểm thử tự động (`.\build.ps1 -Test`).
- [DONE] P0-02: Kiểm kê môi trường Windows x64, .NET Framework 4.8 (`csc.exe`), `winsqlite3.dll`, kiểm tra `.NET SDK`, `MSBuild`, `Tesseract`, `Inno Setup`.
- [DONE] P0-03: Kiểm chứng `upgrade-v2.sql` trên bản sao SQLite v1 bằng `winsqlite3.dll` thật và tích hợp `SqliteV2Store`.
- [DONE] P0-04: Lập và duy trì bộ tài liệu tiến độ (`IMPLEMENTATION_STATUS.md`, `TASK_BOARD.md`, `TECHNICAL_DECISIONS.md`, `TEST_RESULTS.md`, `HANDOVER.md`).

## P1 · Lõi ngoại tuyến M01–M04, M05 cơ bản, M12
- [DONE] P1-01: Triển khai `DesktopLease` (M03, FR-32), `WorkflowCatalog`, `WorkflowQueue` (cha-con kế thừa quyền), `WorkflowPackageService` (SHA-256 + kiểm phụ thuộc).
- [DONE] P1-02: Triển khai `WindowsTargetProbe` (DPI, đa màn hình, đa cửa sổ trùng tên), `TargetGuard` (chặn `AmbiguousTarget`) và `WindowsInputAdapter` (Win32).
- [DONE] P1-03: Triển khai `WorkflowRecorder` (M01, FR-02, FR-03) ghi thao tác cửa sổ đích, bỏ qua trường mật khẩu/nhạy cảm.
- [DONE] P1-04: Triển khai `TabularDataAdapter` (CSV/JSON/XLSX OpenXML giữ `"001"` & tiếng Việt) và `ProfileStore` (offline mặc định, ngân sách 0).
- [DONE] P1-05: Nâng cấp UI WPF (`WorkflowsView.xaml` 5 tab tiếng Việt, nối `SqliteV2Store`, phục hồi phiên khi mở lại, nút Khôi phục sao lưu).

## P2 · Tài liệu M05–M07, Lịch M11, Sao lưu M12
- [DONE] P2-01: Tích hợp schema SQLite v2 (`upgrade-v2.sql`) có nâng cấp an toàn, `SqliteV2Store` nối vào `App.xaml.cs` và `KnowledgeStore` (M07, FR-25).
- [DONE] P2-02: Triển khai `DocumentIntake` (Regex + `ValidateDateField`), `TemplateRenderer`, `ReportBuilder`, `TesseractOcrEngine` (CLI adapter thật) và `OpenXmlDocumentReader` (`.docx`/`.txt`).
- [DONE] P2-03: Triển khai `TaskSchedulerService` (chống trùng `occurrence`, hoãn khi máy khóa, dời hạn cá nhân độc lập lịch, `FileStabilityTracker` debounce).
- [DONE] P2-04: Triển khai `BackupService` (SHA-256 + `PRAGMA integrity_check` + chống path traversal `..\` khi verify/restore).

## P3 · AI Online & Trợ lý học tập M08–M10
- [DONE] P3-01: Triển khai `ProviderRouter`, `OnlinePolicy`, `SessionConnector` (allow-list, hết phiên `WaitingForUserLogin`, chặn `BR-12`), `SensitiveLogRedactor`, `RetentionCleaner`.
- [DONE] P3-02: Triển khai `AiPlanService` (lưu/mở lại kế hoạch, đánh dấu `BlockedOffline`) và `PlanValidator` (bắt buộc duyệt, qua M03).
- [DONE] P3-03: Triển khai `AnswerResolver` (`KnowledgeOnly`/`AiVerify`/`AiFirst`) và `SubmissionGuard` (`Suggest`/`Manual`/`Auto`).

## P4 · Hồi quy, Đóng gói & Nghiệm thu
- [DONE] P4-01: Rà soát độc lập Multi-Agent, sửa 5 phát hiện bảo mật/logic, chạy hồi quy **130/130 PASS**, phủ hết 31 ca `NotRun` Báo cáo 5 (**66 Pass / 22 Blocked / 0 NotRun**).
- [DONE] P4-02: Tạo kịch bản đóng gói offline x64 (`tools/package-offline.ps1`) và Báo cáo 6 hướng dẫn sử dụng (`.md` & `.docx`).
- [BLOCKED] P4-03: Đóng gói bộ cài Inno Setup (`.exe`) kèm binary `tesseract.exe` + `vie`/`eng` và nghiệm thu 22 ca `Blocked` trên máy Windows sạch ngắt mạng (máy hiện tại thiếu `iscc` và binary `tesseract.exe`).
