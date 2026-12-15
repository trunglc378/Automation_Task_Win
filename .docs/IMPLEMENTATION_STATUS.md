# SATW 2.0 · Trạng thái triển khai (IMPLEMENTATION_STATUS)

Cập nhật: 2026-12-15 · Hoàn thành chu trình P0–P4 cốt lõi (60/60 phép kiểm tự động PASS)

| Mô-đun | FR | Trạng thái | Tệp thật | Kiểm thử | Giới hạn còn lại |
|---|---|---|---|---|---|
| M01 Ghi thao tác | FR-02, FR-03, FR-04, FR-05 | HOÀN THIỆN LÕI | `src/Application/WorkflowRecorder.cs`, `src/Infrastructure/WindowsTargetProbe.cs` | Đạt (lọc mật khẩu, cửa sổ đích) | Cần gắn hook UI toàn cục trong WPF khi chạy thực tế |
| M02 Quản lý quy trình | FR-01, FR-03, FR-08, FR-09, FR-17, FR-18 | HOÀN THIỆN LÕI | `src/Application/WorkflowManagement.cs`, `src/Application/WorkflowVariableBinder.cs` | Đạt (Catalog, Queue, Package SHA-256) | Cần mở rộng màn hình biên tập kéo thả SCR-02 |
| M03 Thực thi & phục hồi | FR-06, FR-13..16, FR-32 | HOÀN THIỆN LÕI | `src/Application/ExecutionCoordinator.cs`, `src/Application/DesktopLease.cs`, `src/Infrastructure/RunRepository.cs` | Đạt (20+ phép kiểm gián đoạn & độc quyền) | Cần phục hồi trực tiếp qua UI khi mở lại ứng dụng |
| M04 Kiểm soát đích | FR-04..07, FR-15, FR-34 | HOÀN THIỆN LÕI | `src/Application/TargetGuard.cs`, `src/Infrastructure/WindowsTargetProbe.cs` | Đạt (Win32 EnumWindows + TargetGuard) | Cần bổ sung kiểm tra DPI/nhiều màn hình nâng cao |
| M05 Dữ liệu & Kết nối | FR-08, FR-22..24, FR-34 | HOÀN THIỆN LÕI | `src/Infrastructure/TabularDataAdapter.cs`, `src/Infrastructure/TextBatchAdapter.cs`, `src/Infrastructure/LocalFilePath.cs` | Đạt (TXT, CSV tiếng Việt, đường dẫn cục bộ) | Chưa có Excel/Word binary ngoài OpenXML/CSV |
| M06 Tài liệu & OCR | FR-10..12, FR-22..24 | HOÀN THIỆN LÕI | `src/Application/DocumentService.cs`, `src/Application/DocumentAndReportServices.cs` | Đạt (Intake Regex, Template, ReportBuilder, OCR mock) | Chưa kèm binary `tesseract.exe` + `vie`/`eng` trên máy hiện tại |
| M07 Kho kiến thức | FR-25 | HOÀN THIỆN LÕI | `src/Application/KnowledgeStore.cs` | Đạt (phiên bản, xác minh, tìm kiếm, xuất/nhập) | Cần nối trực tiếp bảng `knowledge_entry` SQLite v2 |
| M08 AI Online & Chính sách | FR-19, FR-20, FR-26, FR-27 | HOÀN THIỆN LÕI | `src/Application/OnlinePolicy.cs`, `src/Application/AiProviderAndPlanServices.cs` | Đạt (offline mặc định, ngân sách 0, chặn không rõ giá) | Chưa gắn HTTP client nhà cung cấp thật (chủ động chặn chi phí) |
| M09 Lập kế hoạch AI | FR-20, FR-27, FR-28 | HOÀN THIỆN LÕI | `src/Application/AiProviderAndPlanServices.cs` (`PlanValidator`) | Đạt (bắt buộc duyệt, chặn ghi giữa chuỗi) | Cần giao diện SCR-06 hiển thị kế hoạch |
| M10 Học tập / Trắc nghiệm | FR-29, FR-30 | HOÀN THIỆN LÕI | `src/Application/StudyAssistantServices.cs` (`AnswerResolver`, `SubmissionGuard`) | Đạt (KnowledgeOnly không gọi AI, AiVerify, Allow-list) | Cần giao diện SCR-10 |
| M11 Lịch & Việc cá nhân | FR-31 | HOÀN THIỆN LÕI | `src/Application/TaskSchedulerService.cs` | Đạt (chống trùng occurrence, hoãn khi máy khóa) | Cần vòng lặp nền định kỳ trong ứng dụng WPF |
| M12 Cấu hình, Sao lưu, Đóng gói | FR-14, 16, 18, 19, 21, 32, 33 | HOÀN THIỆN LÕI | `src/Infrastructure/ProfileStore.cs`, `src/Infrastructure/BackupService.cs`, `src/Infrastructure/SqliteSchemaMigrator.cs`, `tools/package-offline.ps1` | Đạt (Profile, Backup SHA-256, SQLite v1→v2) | Chưa có bộ cài Inno Setup (máy thiếu `iscc`) |
