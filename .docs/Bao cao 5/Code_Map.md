# SATW 2.0 · Sơ đồ mã theo yêu cầu

Bản phân bổ thiết kế. Tên lớp chỉ đầu mối, không khẳng định tệp đã triển khai. Đối chiếu [SDS](../Bao%20cao%204/Report4_SDS_VIE.md) và [tệp dự kiến](File_Map.md).

```mermaid
flowchart TD
    UI["WPF và ViewModel"] --> C["ExecutionCoordinator"]
    Q["Lịch và hàng đợi"] --> C
    C --> W["WorkflowAdapter"]
    C --> T["TargetGuard"]
    C --> D["DocumentService"]
    C --> R["RunRepository"]
    C --> O["OnlinePolicy"]
    C --> G["ConnectorGateway"]
    G --> O
    R --> S["SQLite"]
    D --> P["PDF và OCR cục bộ"]
```

M03 giữ quyền điều phối. Gateway kiểm lại chính sách tại điểm gửi. RunRepository là nơi duy nhất ghi trạng thái yêu cầu. Mọi đường vào, kể cả kế hoạch AI, phải qua cùng điều kiện chạy. DEC-09 áp dụng khi phát hành hàng đợi và gói.

## Truy vết yêu cầu chức năng

| FR | Mô-đun | UC | Màn hình | Đầu mối | Ca hệ thống |
|---|---|---|---|---|---|
| FR-01 | M02 | UC-01 | SCR-01 | WorkflowCatalog | TC-01 |
| FR-02 | M01 | UC-01 | SCR-02 | WorkflowRecorder | TC-02 |
| FR-03 | M01, M02 | UC-01 | SCR-02 | WorkflowEditor | TC-03 |
| FR-04 | M01, M04 | UC-01 | SCR-04 | WindowsInputAdapter | TC-04 |
| FR-05 | M01, M04 | UC-01 | SCR-04 | WindowsInputAdapter | TC-05 |
| FR-06 | M03, M04 | UC-01, UC-03 | SCR-04 | TargetGuard | TC-06 |
| FR-07 | M04 | UC-01 | SCR-02/03 | WindowsTargetProbe | TC-07 |
| FR-08 | M02, M05 | UC-01 | SCR-02 | TabularDataAdapter | TC-08 |
| FR-09 | M02 | UC-01 | SCR-02/04 | WorkflowAdapter | TC-09 |
| FR-10 | M06 | UC-02 | SCR-03 | PdfDocumentReader | TC-10 |
| FR-11 | M06 | UC-02 | SCR-03 | DocumentService | TC-11 |
| FR-12 | M06 | UC-02 | SCR-03 | DocumentService | TC-12 |
| FR-13 | M03 | UC-01, UC-03 | SCR-04 | ExecutionCoordinator | TC-13 |
| FR-14 | M03, M12 | UC-01–UC-03 | SCR-05 | RunViewModel | TC-14 |
| FR-15 | M03, M04 | UC-03 | SCR-03/04 | TargetGuard | TC-15 |
| FR-16 | M03, M12 | UC-03 | SCR-05 | RunRepository | TC-16 |
| FR-17 | M02, M03 | UC-01 | SCR-01 | WorkflowQueue | TC-17 |
| FR-18 | M02, M12 | UC-01 | SCR-01 | WorkflowPackageService | TC-18 |
| FR-19 | M08, M12 | UC-04 | SCR-06 | OnlinePolicy | TC-19 |
| FR-20 | M08, M09 | UC-04 | SCR-06 | AiPlanService | TC-20 |
| FR-21 | M12 | UC-01–UC-08 | SCR-01 | ProfileStore | TC-30 |
| FR-22 | M05, M06 | UC-05 | SCR-07 | DocumentIntake | TC-31 |
| FR-23 | M05, M06 | UC-05, UC-06 | SCR-07 | TemplateRenderer | TC-32 |
| FR-24 | M05, M06 | UC-06 | SCR-08 | ReportBuilder | TC-33 |
| FR-25 | M07 | UC-07 | SCR-09 | KnowledgeStore | TC-34 |
| FR-26 | M08 | UC-04, UC-07 | SCR-06 | ProviderRouter | TC-35 |
| FR-27 | M08, M09 | UC-04, UC-07 | SCR-06 | ConsentPolicy | TC-36 |
| FR-28 | M09, M02 | UC-04 | SCR-06 | PlanValidator | TC-37 |
| FR-29 | M10 | UC-07 | SCR-10 | AnswerResolver | TC-38 |
| FR-30 | M10, M03 | UC-07 | SCR-10 | SubmissionGuard | TC-39 |
| FR-31 | M11 | UC-08 | SCR-11 | TaskSchedulerService | TC-40 |
| FR-32 | M03, M12 | UC-01, UC-08 | SCR-04 | DesktopLease | TC-41 |
| FR-33 | M12 | UC-05, UC-08 | SCR-12 | BackupService | TC-42 |
| FR-34 | M04, M05 | UC-05 | SCR-07 | SessionConnector | TC-43 |
