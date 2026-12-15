# SATW 2.0 · Bản đồ tệp

Đường dẫn tính từ gốc kho. Đây là cấu trúc đề xuất để phân việc. Kiểm lại cây mã trên máy Windows trước khi tạo lớp mới. Hợp đồng thuần đặt tại src/Domain/Contracts.cs và src/Application/Ports/Contracts.cs. Điểm khởi động dự kiến src/Bootstrap/App.xaml.cs. Mỗi màn hình gắn ViewModel và chỉ gọi lớp ứng dụng qua hợp đồng.

| Đường dẫn dự kiến | FR liên quan |
|---|---|
| src/Application/AiPlanService.cs | FR-20 |
| src/Application/AnswerResolver.cs | FR-29 |
| src/Application/ConsentPolicy.cs | FR-27 |
| src/Application/DocumentService.cs | FR-11, FR-12 |
| src/Application/ExecutionCoordinator.cs | FR-13 |
| src/Application/OnlinePolicy.cs | FR-19 |
| src/Application/PlanValidator.cs | FR-28 |
| src/Application/ReportBuilder.cs | FR-24 |
| src/Application/SubmissionGuard.cs | FR-30 |
| src/Application/TargetGuard.cs | FR-06, FR-15 |
| src/Application/TaskSchedulerService.cs | FR-31 |
| src/Application/WorkflowCatalog.cs | FR-01 |
| src/Application/WorkflowQueue.cs | FR-17 |
| src/Infrastructure/BackupService.cs | FR-33 |
| src/Infrastructure/DesktopLease.cs | FR-32 |
| src/Infrastructure/DocumentIntake.cs | FR-22 |
| src/Infrastructure/KnowledgeStore.cs | FR-25 |
| src/Infrastructure/PdfDocumentReader.cs | FR-10 |
| src/Infrastructure/ProfileStore.cs | FR-21 |
| src/Infrastructure/ProviderRouter.cs | FR-26 |
| src/Infrastructure/RunRepository.cs | FR-16 |
| src/Infrastructure/SessionConnector.cs | FR-34 |
| src/Infrastructure/TabularDataAdapter.cs | FR-08 |
| src/Infrastructure/TemplateRenderer.cs | FR-23 |
| src/Infrastructure/WindowsInputAdapter.cs | FR-04, FR-05 |
| src/Infrastructure/WindowsTargetProbe.cs | FR-07 |
| src/Infrastructure/WorkflowAdapter.cs | FR-09 |
| src/Infrastructure/WorkflowPackageService.cs | FR-18 |
| src/Presentation/RunViewModel.cs | FR-14 |
| src/Presentation/WorkflowEditor.cs | FR-03 |
| src/Presentation/WorkflowRecorder.cs | FR-02 |

Các cổng bổ trợ gồm src/Infrastructure/TesseractOcrEngine.cs cho FR-10 và src/Infrastructure/ConnectorGateway.cs cho FR-19, FR-20, FR-26 và FR-27. Tên tệp mới phải đối chiếu lại với bản dựng.

| UI | Tệp đề xuất |
|---|---|
| SCR-01 | src/Presentation/Views/WorkflowsView.xaml |
| SCR-02 | src/Presentation/Views/DesignerView.xaml |
| SCR-03 | src/Presentation/Views/ObservationView.xaml |
| SCR-04 | src/Presentation/Views/RunControlView.xaml |
| SCR-05 | src/Presentation/Views/ResultsView.xaml |
| SCR-06 | src/Presentation/Views/OnlineAssistantView.xaml |
| SCR-07 | src/Presentation/Views/IntakeView.xaml |
| SCR-08 | src/Presentation/Views/ReportsView.xaml |
| SCR-09 | src/Presentation/Views/KnowledgeView.xaml |
| SCR-10 | src/Presentation/Views/PracticeView.xaml |
| SCR-11 | src/Presentation/Views/ScheduleView.xaml |
| SCR-12 | src/Presentation/Views/BackupView.xaml |

Xem [phân bổ lớp](Code_Map.md), [4 bộ kiểm thử](Report5.0_Test_Documentation.md) và [lược đồ nền](../Bao%20cao%204/database/schema.sql). Đề xuất nâng dữ liệu nằm tại mục 6.3 của SDS.
