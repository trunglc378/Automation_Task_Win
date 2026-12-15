# SATW 2.0 · Bàn giao phiên làm việc (HANDOVER)

- **Cập nhật**: 2026-12-15
- **Giai đoạn hiện tại**: Hoàn tất triển khai P0–P4 mức lõi + giao diện WPF nối SQLite v2 + phủ toàn bộ 31/31 ca `NotRun` của Báo cáo 5 (**130/130 phép kiểm tự động PASS**).
- **Đã hoàn thành mới nhất**:
  - **Domain & Application**: `DocumentIntake.ValidateDateField` (kiểm ngày `31/02/2026` chờ soát), `TaskSchedulerService.PostponePersonalDueDate` + `FileStabilityTracker` (debounce tệp đang ghi), `TargetGuard.EvaluateCandidates`/`EvaluateAsync` (chặn cửa sổ trùng tên `AmbiguousTarget`), `WorkflowQueue.EnqueueChild` (quy trình con kế thừa quyền cha), `AiPlanService` (lưu/mở kế hoạch, đánh dấu `BlockedOffline`), `SessionConnector.ExecuteWithSessionCheckAsync` (hết phiên `WaitingForUserLogin`), `SensitiveLogRedactor` (hỗ trợ cả bí mật trong ngoặc kép JSON & chặn rò rỉ) và `RetentionCleaner`.
  - **Infrastructure**: `TesseractOcrEngine` (`IOcrEngine` CLI thật, báo lỗi rõ khi thiếu binary/tessdata), `OpenXmlDocumentReader` (`IDocumentReader` đọc `.docx` OpenXML & `.txt` UTF-8), `WindowsTargetProbe` (DPI/đa màn hình/`FindMatchingWindows`), `LocalFilePath.EnsureWithinAllowedDirectory`, và chống path traversal `..\` trong `BackupService.VerifyBackup`/`RestoreBackup`.
  - **WPF & SQLite v2 (`App.xaml.cs`, `WorkflowsView.xaml`)**: Nối trực tiếp `SqliteV2Store` cho bảng `knowledge_entry`, kiểm tra phục hồi run dở dang khi mở lại ứng dụng và thêm nút **Khôi phục sao lưu** có xác nhận tiếng Việt.
  - **Kiểm thử & Báo cáo 5**: Thêm `tests/Integration/V2CoverageChecks.cs` (37 ca mới) → **130/130 PASS**; Báo cáo 5 đạt **66 Pass / 22 Blocked / 0 NotRun / 0 Failed**.
- **Giới hạn & việc tiếp theo (22 ca Blocked)**:
  - Máy phát triển hiện chưa cài binary `tesseract.exe` + gói `vie`/`eng`, `.NET SDK`, `OpenRPA`, và `Inno Setup (iscc)` nên chưa thể tạo bộ cài `.exe` và chạy 22 ca `Blocked` (OCR thật trên lô PDF scan, cài sạch ngắt mạng, nghiệm thu E2E thủ công UC-01..UC-08 trên desktop thật).
- **Lệnh tái hiện**:
  ```powershell
  .\build.ps1 -Test
  .\tools\package-offline.ps1
  ```
