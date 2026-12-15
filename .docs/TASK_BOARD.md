# SATW 2.0 · Bảng công việc (TASK_BOARD)

Trạng thái: `TODO`, `IN_PROGRESS`, `BLOCKED`, `REVIEW`, `DONE`.

## P0 · Kiểm chứng nền tảng và tương thích
- [DONE] P0-01: Kiểm tra Git, nhánh `main`, build hiện tại và chạy 24 phép kiểm tự động (`.\build.ps1 -Test`).
- [DONE] P0-02: Kiểm kê môi trường Windows x64, .NET Framework 4.8 (`csc.exe`), `winsqlite3.dll`, kiểm tra sự hiện diện của `.NET SDK`, `MSBuild`, `Tesseract`, `Inno Setup`.
- [IN_PROGRESS] P0-03: Kiểm chứng `upgrade-v2.sql` trên bản sao SQLite v1 bằng `winsqlite3.dll` thật.
- [DONE] P0-04: Lập bộ tài liệu tiến độ (`IMPLEMENTATION_STATUS.md`, `TASK_BOARD.md`, `TECHNICAL_DECISIONS.md`, `TEST_RESULTS.md`, `HANDOVER.md`).

## P1 · Lõi ngoại tuyến M01–M04, M05 cơ bản, M12
- [TODO] P1-01: Triển khai `DesktopLease` (M03, FR-32), `WorkflowCatalog`, `WorkflowQueue`, `WorkflowPackageService` (M02, FR-01, FR-17, FR-18).
- [TODO] P1-02: Triển khai `WindowsTargetProbe` và `WindowsInputAdapter` (M01/M04, FR-04–FR-07) dùng Win32 API (`user32.dll`), hỗ trợ kiểm tra focus, cửa sổ đích, dừng khẩn nhả phím/chuột.
- [TODO] P1-03: Triển khai `WorkflowRecorder` (M01, FR-02, FR-03) ghi thao tác cửa sổ đích, bỏ qua trường mật khẩu/nhạy cảm.
- [TODO] P1-04: Triển khai `TabularDataAdapter` (M05, FR-08) hỗ trợ CSV/JSON/TXT UTF-8 và `ProfileStore` (M12, FR-21).
- [TODO] P1-05: Bổ sung kiểm thử tích hợp P1 và nâng cấp UI WPF (`WorkflowsView.xaml` / ViewModel) cho điều khiển ghi, chạy, phục hồi.

## P2 · Tài liệu M05–M07, Lịch M11, Sao lưu M12
- [TODO] P2-01: Tích hợp schema SQLite v2 (`upgrade-v2.sql`) có kiểm tra an toàn migration và `KnowledgeStore` (M07, FR-25).
- [TODO] P2-02: Triển khai `DocumentIntake`, `TemplateRenderer`, `ReportBuilder` (M05/M06, FR-10–FR-12, FR-22–FR-24) và OCR/PDF adapter ngoại tuyến.
- [TODO] P2-03: Triển khai `TaskSchedulerService` (M11, FR-31) chống trùng `occurrence`, hoãn tác vụ cần UI khi máy khóa.
- [TODO] P2-04: Triển khai `BackupService` (M12, FR-33) sao lưu + kiểm tra toàn vẹn SHA-256 + phục hồi ngoại tuyến.

## P3 · AI Online & Trợ lý học tập M08–M10
- [TODO] P3-01: Triển khai `ProviderRouter`, `ConsentPolicy` (M08, FR-19, FR-26, FR-27) với ngân sách mặc định 0, chặn khi không rõ giá hoặc tắt Online.
- [TODO] P3-02: Triển khai `AiPlanService`, `PlanValidator` (M09, FR-20, FR-28) — mọi thực thi phải đi qua M03.
- [TODO] P3-03: Triển khai `AnswerResolver`, `SubmissionGuard` (M10, FR-29, FR-30) hỗ trợ AI First, AI Verify, Knowledge Only và Suggest/Manual/Auto.

## P4 · Hồi quy, Đóng gói & Nghiệm thu
- [TODO] P4-01: Rà soát độc lập, chạy toàn bộ bộ kiểm thử hồi quy, đối chiếu 88 ca v2.0.
- [TODO] P4-02: Tạo kịch bản đóng gói offline x64 (`package.ps1` / cấu hình Inno Setup) và hướng dẫn vận hành.
- [TODO] P4-03: Cập nhật `work_log.md`, `HANDOVER.md`, commit và push lên GitHub.
