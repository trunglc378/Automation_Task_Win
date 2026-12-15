# SATW 2.0 · Bàn giao phiên làm việc (HANDOVER)

- **Cập nhật**: 2026-12-15
- **Giai đoạn hiện tại**: Hoàn tất triển khai lõi P0–P4 và đóng gói kịch bản offline.
- **Đã hoàn thành**:
  - **P0**: Kiểm kê môi trường Windows x64 / .NET 4.8 / `winsqlite3.dll`, kiểm chứng `upgrade-v2.sql` trên bản sao SQLite v1 (`user_version = 2`), lập đầy đủ tài liệu tiến độ và quyết định kỹ thuật.
  - **P1**: `DesktopLease` (FR-32), `WorkflowCatalog`, `WorkflowQueue`, `WorkflowPackageService` (SHA-256), `WorkflowRecorder` (chặn mật khẩu), `WindowsTargetProbe` & `WindowsInputAdapter` (Win32), `TabularDataAdapter` (CSV UTF-8), `ProfileStore` (offline mặc định, ngân sách 0).
  - **P2**: `KnowledgeStore` (FR-25), `DocumentIntake`, `TemplateRenderer`, `ReportBuilder`, `TaskSchedulerService` (chống trùng, hoãn khi máy khóa), `BackupService` (SHA-256).
  - **P3**: `ProviderRouter` (chặn trả phí/không rõ giá khi ngân sách 0), `PlanValidator` (bắt buộc duyệt), `AnswerResolver` (`KnowledgeOnly` không gọi AI, `AiVerify` so nội dung), `SubmissionGuard`.
  - **P4**: Kịch bản đóng gói offline `tools/package-offline.ps1` kèm `SHA256SUMS.txt`. Toàn bộ **60/60** phép kiểm tự động đạt.
- **Giới hạn & việc tiếp theo**:
  - Máy phát triển hiện chưa cài `.NET SDK`, `tesseract.exe` và `Inno Setup (iscc)`; cần bổ sung khi đóng gói bộ cài `.exe` hoàn chỉnh và nghiệm thu trên máy sạch không mạng.
  - Tiếp tục mở rộng giao diện WPF cho các màn hình SCR-02..SCR-12 nối trực tiếp vào các dịch vụ lõi đã hoàn thiện.
- **Lệnh tái hiện**:
  ```powershell
  .\build.ps1 -Test
  .\tools\package-offline.ps1
  ```
