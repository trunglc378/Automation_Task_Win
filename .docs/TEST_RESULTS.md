# SATW 2.0 · Kết quả kiểm thử (TEST_RESULTS)

## Lần chạy 1 · 2026-12-15 (P0 Baseline)
- **Commit**: `a987901` · **Kết quả**: **24/24 PASS**.

## Lần chạy 2 · 2026-12-15 (Hoàn tất lõi P0–P4)
- **Môi trường**: Windows 11 x64 (`10.0.26300.0`), .NET Framework 4.8 (`csc.exe`, C# 5), `winsqlite3.dll` (System32).
- **Lệnh**: `.\build.ps1 -Test`
- **Kết quả**: **60/60 PASS** (0 lỗi biên dịch, 0 cảnh báo, exit code 0).
- **Phân bổ**:
  - Nền tảng ban đầu (WPF, Batch, SQLite v1, Path Security, OnlinePolicy, DocumentService, Interruption): **24/24 PASS**
  - P0 (`SqliteSchemaMigrator` nâng cấp bản sao v1 → v2 bằng `winsqlite3.dll`): **2/2 PASS**
  - P1 (`DesktopLease`, `WorkflowCatalog`, `WorkflowQueue`, `WorkflowPackageService`, `WorkflowRecorder`, `TabularDataAdapter`, `ProfileStore`, `WindowsTargetProbe`): **13/13 PASS**
  - P2 (`KnowledgeStore`, `DocumentIntake`, `TemplateRenderer`, `ReportBuilder`, `TaskSchedulerService`, `BackupService`): **10/10 PASS**
  - P3 (`ProviderRouter`, `PlanValidator`, `AnswerResolver`, `SubmissionGuard`): **11/11 PASS**
- **Lưu ý**: Không quy đổi 60 phép kiểm tự động thành toàn bộ 88 ca nghiệm thu thủ công/máy sạch trong Báo cáo 5.
