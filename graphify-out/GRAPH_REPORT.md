# Graph Report - Automation_Task_Win  (2026-12-17)

## Corpus Check
- 123 files · ~157,553 words
- Verdict: corpus is large enough that graph structure adds value.
- Unclassified: 10 file(s) not represented in the graph (top: .csv 4, .drawio 2, (none) 1)

## Summary
- 1974 nodes · 5623 edges · 111 communities (78 shown, 33 thin omitted)
- Extraction: 83% EXTRACTED · 17% INFERRED · 0% AMBIGUOUS · INFERRED: 958 edges (avg confidence: 0.84)
- Token cost: 0 input · 0 output

## Community Hubs (Navigation)
- Core Namespaces & Project Root
- Desktop Replay & UIA Recovery
- Document Date Field Validation
- UML Sequence Diagram
- Chrome Extension DOM Content Script
- Global Input Hook Events
- WPF Action Buttons & View
- Sensitive Log Redactor & Secrets
- Workflow Recorder & Window Consent
- Unit Tests & Core Gateways
- Execution Coordinator & Adapters
- Execution Coordinator Control Loop
- Run Repository & Record States
- AI Plan Service Serialization
- SQLite v2 Database Wrapper
- Batch Session State & Serialization
- File Stability & OCR Interfaces
- Domain Class Diagram
- SQLite v1 P/Invoke Database
- Workflow Catalog Persistence
- SATW 2.1 Steering & Handover Docs
- Online Policy Scope & Grants
- Document Intake & Report Builder
- Target Guard & Window Evaluation
- Win32 Input Adapter & Hotkeys
- Async Contracts & Validation
- Workflow Queue & Child Runs
- Tabular Data & XLSX Adapter
- Study Assistant Orchestrator
- Connector Session & Results
- Run Repository Snapshot & Recovery
- Localhost Bridge HTTP Server
- SQLite Schema Migrator & Hotkeys
- AI Structured Answer Contracts
- Windows Target Probe & EnumWindows
- Project Introduction & Risk Plan
- Desktop App Entry & Recording
- Study Question & Option Models
- WPF Text Input Controls
- AI Provider Router & HTTP Client
- Plan Validator & Online Policy
- UML Activity Diagram
- Knowledge Store Persistence
- Answer Resolution States
- WPF Status TextBlocks
- Step Editor Dialog & Controls
- Screen Capture GDI Service
- Recorded Action Model
- Backup Service & Path Guard
- UML Use Case Diagram
- SQLite Read Helper Utilities
- Desktop Lease Exclusive Lock
- SQLite v2 Store Queries
- Chrome Extension Manifest V3
- Chrome Extension Popup Controller
- Batch Row Record Model
- Run Specification & Inputs
- User Profile Configuration
- OpenRPA CLI Adapter
- Multi-Agent Coordination Docs
- Cursor Badge Overlay Window
- AI & System Module Specs
- Retention Cleaner Service
- Study Fill Command Model
- Run Lifecycle States
- Study Fill Report Model
- Study Solve Result Model
- SQLite v1 & v2 Schema Docs
- Tesseract OCR CLI Engine
- Study Capture Payload Model
- WPF ListBox Views
- Execution & Scheduler Module Specs
- Batch Workflow Variable Planner
- Package Manifest Model
- SDS Application Component Specs
- Batch Session Status Enum
- WPF CheckBox Controls
- SRS Core Use Cases UC-01..04
- SRS v2 Use Cases UC-05..08
- M06 Document & OCR Module Spec
- M07 Knowledge & M10 Study Spec
- Draw.io Docker Compose Config
- TXT Prototype Baseline & Build
- M01/M02 Recorder & Designer Specs
- Evidence Kind Enum
- SDS Transaction & State Patterns
- Architectural Boundary Invariants
- Target WPF Screens SCR-01..12
- WPF TabControl Navigation
- WPF ProgressBar Controls
- TD-01 Pure csc.exe Architecture
- TD-03 Offline OCR & OpenXML
- Quality Management & RACI Matrix
- Business Rules & System Messages
- Architecture Decisions & NFRs
- Batch Mapping Panel
- Step Tools WrapPanel
- Study API Key PasswordBox
- M02 Workflow Designer Summary
- M05 Data Connector Summary
- M12 System Settings Summary
- WorkflowVariableBinder Reference
- SQLite Setting Table Doc

## God Nodes (most connected - your core abstractions)
1. `Desktop` - 157 edges
2. `Window` - 115 edges
3. `MacroWindow` - 62 edges
4. `WindowsGlobalInputHook` - 57 edges
5. `Button` - 54 edges
6. `Automation.Domain` - 45 edges
7. `ExecutionCoordinator` - 42 edges
8. `Step` - 41 edges
9. `WorkflowMetadata` - 40 edges
10. `LocalBridgeServer` - 35 edges

## Surprising Connections (you probably didn't know these)
- `Windows draw.io MCP Setup Guide (Hosted, Plugin, Browser, Docker)` --conceptually_related_to--> `Multi-Agent Development Coordination Protocol`  [INFERRED]
  tools/drawio/README.md → .docs/MULTI_AGENT.md
- `NonFinalWriteAdapter` --implements--> `IWorkflowAdapter`  [EXTRACTED]
  tests/Integration/Checks.cs → src/Application/Ports/Contracts.cs
- `DocumentChecks` --implements--> `IOcrEngine`  [EXTRACTED]
  tests/Integration/DocumentChecks.cs → src/Application/Ports/Contracts.cs
- `StubWorkflowAdapter` --references--> `WorkflowDefinition`  [EXTRACTED]
  tests/Integration/P2Checks.cs → src/Domain/Contracts.cs
- `MockWorkflowAdapter` --references--> `WorkflowDefinition`  [EXTRACTED]
  tests/Integration/V2CoverageChecks.cs → src/Domain/Contracts.cs

## Import Cycles
- None detected.

## Hyperedges (group relationships)
- **SATW AI-Centric Study Assistant Pipeline (M07, M08, M10, Two-Tier Bridge)** — _docs_yeu_cau_phan_mem_m07_knowledge_store, _docs_yeu_cau_phan_mem_m08_ai_provider, _docs_yeu_cau_phan_mem_m10_study_assistant, _docs_project_context_two_tier_execution, _docs_technical_decisions_td05_ai_centric_pivot [EXTRACTED 1.00]
- **SATW Multi-Agent Software Engineering Roles** — _docs_multi_agent_multi_agent_workflow, _docs_agents_business_business_role, _docs_agents_architecture_architecture_role, _docs_agents_implementation_implementation_role, _docs_agents_test_test_role, _docs_agents_review_review_role [EXTRACTED 1.00]
- **SATW Progress, Status & Handover Tracking Suite** — _docs_implementation_status_status_report, _docs_task_board_phase_p0_p5_board, _docs_test_results_test_history, _docs_handover_session_handover, work_log_implementation_log [EXTRACTED 1.00]
- **Core Execution, Target Verification, Persistence & Online Gating Flow** — docs_bao_cao_4_classes_runviewmodel, docs_bao_cao_4_classes_executioncoordinator, docs_bao_cao_4_classes_workflowadapter, docs_bao_cao_4_classes_targetguard, docs_bao_cao_4_classes_runrepository, docs_bao_cao_4_classes_documentservice, docs_bao_cao_4_classes_onlinepolicy, docs_bao_cao_4_classes_connectorgateway [EXTRACTED 1.00]
- **SQLite Operational Schema v1 (8 Core Tables)** — docs_bao_cao_4_database_dictionary_table_workflow, docs_bao_cao_4_database_dictionary_table_run, docs_bao_cao_4_database_dictionary_table_record, docs_bao_cao_4_database_dictionary_table_event, docs_bao_cao_4_database_dictionary_table_document, docs_bao_cao_4_database_dictionary_table_field, docs_bao_cao_4_database_dictionary_table_request, docs_bao_cao_4_database_dictionary_table_setting [EXTRACTED 1.00]
- **SATW v2 Integrated Extension Contracts** — docs_bao_cao_4_classes_documentintake, docs_bao_cao_4_classes_templaterenderer, docs_bao_cao_4_classes_reportbuilder, docs_bao_cao_4_classes_knowledgestore, docs_bao_cao_4_classes_providerrouter, docs_bao_cao_4_classes_consentpolicy, docs_bao_cao_4_classes_planvalidator, docs_bao_cao_4_classes_answerresolver, docs_bao_cao_4_classes_submissionguard, docs_bao_cao_4_classes_taskschedulerservice, docs_bao_cao_4_classes_desktoplease, docs_bao_cao_4_classes_profilestore, docs_bao_cao_4_classes_backupservice [EXTRACTED 1.00]
- **Multi-Tier Verification of Write-Step Crash Recovery, Stop & Operator Takeover (TC-13, TC-15, TC-16)** — graphify_out_converted_report5_1_unit_5e1f67cf_group_thuc_thi, graphify_out_converted_report5_2_integration_9c9df61f_group_sqlite, graphify_out_converted_report5_3_system_3f0adbca_group_phuc_hoi, graphify_out_converted_report5_4_acceptance_d9520614_group_uc03_tiep_quan [INFERRED 0.95]
- **Multi-Tier Verification of Online Policy, Idempotent Gateway & AI Permission Separation (TC-19, TC-20)** — graphify_out_converted_report5_1_unit_5e1f67cf_group_chinh_sach_online, graphify_out_converted_report5_2_integration_9c9df61f_group_connector_va_ui, graphify_out_converted_report5_3_system_3f0adbca_group_online_va_bao_mat, graphify_out_converted_report5_4_acceptance_d9520614_group_uc04_online [INFERRED 0.95]
- **Multi-Tier Verification of Offline Hybrid PDF/OCR Extraction & Human Review (TC-10, TC-11, TC-12)** — graphify_out_converted_report5_1_unit_5e1f67cf_group_luu_tru_va_ocr, graphify_out_converted_report5_2_integration_9c9df61f_group_desktop_va_ocr, graphify_out_converted_report5_3_system_3f0adbca_group_ocr_va_thuc_thi, graphify_out_converted_report5_4_acceptance_d9520614_group_uc02_tai_lieu [INFERRED 0.95]
- **Luồng thực thi giao dịch SQLite TX1/TX2 & phục hồi bản ghi** — docs_bao_cao_4_diagrams_classes_executioncoordinator, docs_bao_cao_4_diagrams_runtime_runrepository, docs_bao_cao_4_diagrams_transactions_pending_to_in_flight, docs_bao_cao_4_diagrams_checkpoint_02_tx1_truoc_khi_ghi, docs_bao_cao_4_diagrams_checkpoint_04_tx2_ghi_nhan, docs_bao_cao_4_diagrams_erd_record [INFERRED 0.95]
- **Luồng trích xuất OCR local và soát vùng nguồn trường dữ liệu** — docs_bao_cao_3_diagrams_activity_doc_lop_chu_ocr_local, docs_bao_cao_3_diagrams_activity_soat_vung_nguon_sua, docs_bao_cao_3_diagrams_sequence_ocr_tai_lieu, docs_bao_cao_4_diagrams_classes_documentservice, docs_bao_cao_3_diagrams_class_truongdulieu_field, docs_bao_cao_4_diagrams_erd_field, docs_bao_cao_4_ui_scr_03_doi_chieu_truong_ocr [INFERRED 0.85]
- **Cơ chế kiểm soát công tắc Online, quyền gửi dữ liệu và thực thi AI** — docs_bao_cao_3_diagrams_class_chinhsachonline_policy, docs_bao_cao_4_diagrams_classes_onlinepolicy, docs_bao_cao_4_diagrams_classes_connectorgateway, docs_bao_cao_3_diagrams_activity_chan_gui_moi_tam_dung, docs_bao_cao_3_diagrams_sequence_ai_online, docs_bao_cao_3_diagrams_use_case_kiem_tra_cong_tac_quyen_gui, docs_bao_cao_4_ui_scr_06_kiem_soat_quyen_online [INFERRED 0.85]

## Communities (111 total, 33 thin omitted)

### Community 0 - "Core Namespaces & Project Root"
Cohesion: 0.07
Nodes (28): Automation.Infrastructure, Automation.Bootstrap, Automation.Domain, Automation.Application, Automation.Application.Ports, TargetEvaluationStatus, Allowed, AmbiguousTarget (+20 more)

### Community 1 - "Desktop Replay & UIA Recovery"
Cohesion: 0.06
Nodes (14): Decision, Desktop, PickWindow, Resume, Retry, Skip, Stop, UseTab (+6 more)

### Community 2 - "Document Date Field Validation"
Cohesion: 0.06
Nodes (42): DateFieldValidationResult, FieldName, NeedsReview, ParsedDate, RawValue, Reason, SourceRef, State (+34 more)

### Community 3 - "UML Sequence Diagram"
Cohesion: 0.06
Nodes (58): AI Online (Sequence Lifeline), Bộ thực thi Workflow (Sequence Lifeline), Sơ đồ Trình tự — Tương tác xử lý, đối chiếu & phục hồi, Người dùng (Sequence Lifeline), OCR / Tài liệu (Sequence Lifeline), SQLite Nhật ký (Sequence Lifeline), UI WPF (Sequence Lifeline), Ứng dụng đích (Sequence Lifeline) (+50 more)

### Community 4 - "Chrome Extension DOM Content Script"
Cohesion: 0.11
Nodes (56): addDistinctBlocks(), answerMatchScore(), applyFillCommand(), blocksOverlap(), clearMarkers(), closestDeep(), collapse(), collectModelsForBlock() (+48 more)

### Community 5 - "Global Input Hook Events"
Cohesion: 0.07
Nodes (18): CapturedInputEvent, ActionType, IsSensitiveField, Stamp, TargetHint, Value, WindowTitle, WindowsGlobalInputHook (+10 more)

### Community 6 - "WPF Action Buttons & View"
Cohesion: 0.07
Nodes (53): AddTaskButton, ApprovePlanButton, BackupButton, BatchChooseDataBtn, BatchDismissRecoveryBtn, BatchMarkConfirmedBtn, BatchMarkRetryBtn, BatchPauseBtn (+45 more)

### Community 7 - "Sensitive Log Redactor & Secrets"
Cohesion: 0.09
Nodes (18): SensitiveLogRedactor, AiApiFormat, Auto, Gemini, LegacyPrompt, OpenAiCompatible, AiProviderConfig, ApiFormat (+10 more)

### Community 8 - "Workflow Recorder & Window Consent"
Cohesion: 0.10
Nodes (16): WorkflowRecorder, IsRecording, TargetWindowTitle, MacroSteps, TabPlan, Step, Enabled, HasExternalEffect (+8 more)

### Community 9 - "Unit Tests & Core Gateways"
Cohesion: 0.07
Nodes (40): ConnectorGateway (SendAsync, ReconcileAsync), DocumentService (ExtractAsync, ReviewAsync), ExecutionCoordinator (ExecuteStepAsync, ResumeAsync, ReconcileAsync), Unit Group: Chính sách online (UT-020..UT-025, 6 TCs), Unit Group: Lưu trữ và OCR (UT-014..UT-019, 6 TCs), Unit Group: Thực thi (UT-001..UT-007, 7 TCs), Unit Group: Workflow và đích (UT-008..UT-013, 6 TCs), OnlinePolicy (Evaluate, SetModeAsync) (+32 more)

### Community 10 - "Execution Coordinator & Adapters"
Cohesion: 0.11
Nodes (25): IWorkflowAdapter, BoundStep, Step, Value, Evidence, Kind, Reference, OutcomeKind (+17 more)

### Community 11 - "Execution Coordinator Control Loop"
Cohesion: 0.15
Nodes (7): ExecutionCoordinator, RunMode, Continuous, SingleStep, Checks, NonFinalWriteAdapter, DispatchCount

### Community 12 - "Run Repository & Record States"
Cohesion: 0.11
Nodes (16): RecordState, Confirmed, Failed, InFlight, Pending, Unknown, StepContext, FinalStep (+8 more)

### Community 13 - "AI Plan Service Serialization"
Cohesion: 0.10
Nodes (19): AiPlanService, SessionExpiredException, StatusCode, AiPlan, ApprovedByUser, PlanId, RequiredDependencies, Steps (+11 more)

### Community 15 - "Batch Session State & Serialization"
Cohesion: 0.13
Nodes (10): BatchSessionState, DataFilePath, Rows, SessionId, Status, StepColumnMap, UpdatedUtc, WorkflowId (+2 more)

### Community 16 - "File Stability & OCR Interfaces"
Cohesion: 0.11
Nodes (15): IOcrEngine, FileStabilityTracker, FileObservation, StabilityWindow, TaskSchedulerService, PersonalTask, DueAtUtc, Id (+7 more)

### Community 17 - "Domain Class Diagram"
Cohesion: 0.15
Nodes (29): BanGhiXuLy (Record), BuocThaoTac (Step), ChinhSachOnline (Policy), Sơ đồ Lớp Miền Nghiệp Vụ — SATW, GoiChiaSe (Package), PhienChay (Run), QuyTrinh (Workflow), SuKienNhatKy (AuditEvent) (+21 more)

### Community 19 - "Workflow Catalog Persistence"
Cohesion: 0.16
Nodes (11): WorkflowCatalog, WorkflowPackageService, WorkflowMetadata, Dependencies, Description, FilePath, Id, Name (+3 more)

### Community 20 - "SATW 2.1 Steering & Handover Docs"
Cohesion: 0.08
Nodes (19): SCR-02 Continuation Prompt (Flexible, Tabs, Desktop, Desktop2, Desktop 2.1), SATW 2.0 Session Handover Summary, SATW 2.0 Module Implementation Status Matrix (M01-M12), SATW Phased Roadmap P0-P4, Two-Tier Execution (Chrome MV3 Extension DOM Bridge + Windows UIA), SCR-02 Multi-Window Capture & Replay Guide (Desktop 2.1..2.2.3, Tabs, Flexible), SATW 2.0 Task Board (P0-P5), SATW 2.0 Automated Test Results & Report 5 Alignment (136/136, 66 Pass / 22 Blocked) (+11 more)

### Community 21 - "Online Policy Scope & Grants"
Cohesion: 0.12
Nodes (19): MachineScope, AllowConnector, Allowed, AllowedData, AllowExecution, AllowProposal, PolicyGrant, Allowed (+11 more)

### Community 22 - "Document Intake & Report Builder"
Cohesion: 0.12
Nodes (16): DocumentIntake, ReportBuilder, TemplateRenderer, ReportDraft, Id, PeriodKey, Sources, TemplateVersion (+8 more)

### Community 23 - "Target Guard & Window Evaluation"
Cohesion: 0.15
Nodes (15): ITargetProbe, TargetEvaluationResult, CandidateCount, DispatchAllowed, Reason, ResolvedWindow, Status, TargetGuard (+7 more)

### Community 24 - "Win32 Input Adapter & Hotkeys"
Cohesion: 0.17
Nodes (7): WindowsInputAdapter, EmergencyReleaseCount, HARDWAREINPUT, INPUT, InputUnion, KEYBDINPUT, MOUSEINPUT

### Community 25 - "Async Contracts & Validation"
Cohesion: 0.20
Nodes (7): DependencySet, Names, ValidationResult, IsValid, Message, WorkflowDefinition, Steps

### Community 26 - "Workflow Queue & Child Runs"
Cohesion: 0.11
Nodes (18): WorkflowQueue, QueueItem, EnqueuedUtc, InheritedContext, InheritedOnlineMode, Message, ParentQueueId, ParentWorkflowId (+10 more)

### Community 28 - "Study Assistant Orchestrator"
Cohesion: 0.11
Nodes (15): AnswerResolver, SubmissionGuard, AiStrategy, AiFirst, AiVerify, KnowledgeOnly, AnswerResolution, AiCalled (+7 more)

### Community 29 - "Connector Session & Results"
Cohesion: 0.14
Nodes (17): ConnectorCallResult, Message, SessionExpired, SessionState, StatusCode, Succeeded, Value, ConnectorSessionState (+9 more)

### Community 30 - "Run Repository Snapshot & Recovery"
Cohesion: 0.13
Nodes (15): IRunRepository, RunSnapshot, Confirmed, Failed, Message, Online, RecordIndex, RunId (+7 more)

### Community 31 - "Localhost Bridge HTTP Server"
Cohesion: 0.12
Nodes (8): LocalBridgeServer, AuthToken, BaseUrl, IsRunning, LastCapture, LastReport, PendingCommandCount, Port

### Community 35 - "AI Structured Answer Contracts"
Cohesion: 0.18
Nodes (6): AiStructuredAnswer, Confidence, Explanation, QuestionId, SelectedAnswers, StudyAssistantOrchestrator

### Community 36 - "Windows Target Probe & EnumWindows"
Cohesion: 0.16
Nodes (6): MatchedWindowInfo, Handle, ProcessId, Title, WindowsTargetProbe, EnumWindowsProc

### Community 37 - "Project Introduction & Risk Plan"
Cohesion: 0.11
Nodes (17): Floating Execution Control Panel, Development Milestones P0-P4, Report 1: Gioi thieu du an SATW 2.0, SATW 2.0 (Software for Automating Tasks on Windows), Four Workflow Authoring Modes (Record, Design, Template, AI), Project Risk Register (R01-R11), Report 2: Project Management Plan v2.0, Tech Stack & Infrastructure Baseline (+9 more)

### Community 39 - "Study Question & Option Models"
Cohesion: 0.11
Nodes (16): StudyOption, Label, SelectorHint, Text, StudyQuestionItem, FieldSelector, Kind, Options (+8 more)

### Community 40 - "WPF Text Input Controls"
Cohesion: 0.10
Nodes (20): DocDateInput, DocPreviewBox, KnowledgeAnswerInput, KnowledgeQuery, KnowledgeQuestionInput, KnowledgeSourceInput, Query, RecordTarget (+12 more)

### Community 41 - "AI Provider Router & HTTP Client"
Cohesion: 0.22
Nodes (3): ProviderRouter, Spent, V2FullFeatureChecks

### Community 42 - "Plan Validator & Online Policy"
Cohesion: 0.15
Nodes (11): PlanValidator, OnlinePolicy, Mode, OnlineMode, Offline, Online, AiProviderSpec, EstimatedCostPerCall (+3 more)

### Community 43 - "UML Activity Diagram"
Cohesion: 0.24
Nodes (17): Bộ thực thi Workflow (Activity Swimlane), Chặn gửi mới & tạm dừng (Mục I.8), Sơ đồ Hoạt động — Thực thi OCR, Đối chiếu, Tiếp quản & Kiểm soát Online, Đọc lớp chữ / OCR local (FR-10, FR-12), Đối chiếu bản ghi tại đích (BR-06), Gọi AI / Connector (HTTPS, FR-19/20), Người vận hành (Activity Swimlane), Nhánh lỗi / Dừng (BR-05, BR-09) (+9 more)

### Community 44 - "Knowledge Store Persistence"
Cohesion: 0.21
Nodes (7): KnowledgeStore, KnowledgeEntry, Answer, QuestionKey, Revision, SourceRef, Verified

### Community 45 - "Answer Resolution States"
Cohesion: 0.12
Nodes (15): AnswerResolutionState, BlockedPolicy, ConflictHold, MissingSourceHold, Resolved, StudySolvedItem, Confidence, Explanation (+7 more)

### Community 46 - "WPF Status TextBlocks"
Cohesion: 0.12
Nodes (16): AiPlanStatus, BackupStatus, BatchDataLabel, BatchRecoveryText, BatchStatus, BudgetDisplay, DocStatus, KnowledgeStatus (+8 more)

### Community 48 - "Step Editor Dialog & Controls"
Cohesion: 0.14
Nodes (10): StepDialog, BatchWorkflowBox, CaptureScope, RecoveryMode, RecoveryPanel, StudyApiFormatBox, StudyStrategyBox, StudySubmitModeBox (+2 more)

### Community 50 - "Recorded Action Model"
Cohesion: 0.14
Nodes (13): RecordedAction, ControlName, IsSensitive, Kind, TimestampUtc, Value, WindowTitle, RecordedActionKind (+5 more)

### Community 51 - "Backup Service & Path Guard"
Cohesion: 0.26
Nodes (3): BackupService, LocalFilePath, V2CoverageChecks

### Community 52 - "UML Use Case Diagram"
Cohesion: 0.32
Nodes (13): Sơ đồ Use Case — Trợ lý tự động hóa máy tính (SATW), Dịch vụ AI / Connector Online (Actor), Kiểm tra công tắc & quyền gửi, Người thiết kế (Actor), Người vận hành (Actor), Quản trị môi trường / dữ liệu (Actor), Sửa trường OCR theo vùng nguồn, UC-01: Quản lý, ghi & chạy quy trình (+5 more)

### Community 54 - "Desktop Lease Exclusive Lock"
Cohesion: 0.24
Nodes (6): DesktopLease, CurrentHolder, IsHeld, DesktopLeaseToken, AcquiredUtc, HolderId

### Community 56 - "Chrome Extension Manifest V3"
Cohesion: 0.18
Nodes (10): action, default_popup, default_title, content_scripts, description, host_permissions, manifest_version, name (+2 more)

### Community 57 - "Chrome Extension Popup Controller"
Cohesion: 0.29
Nodes (6): ensureContentInjected(), extractFrames(), findAccessRestriction(), normalizeLoose(), performFill(), questionTextMatchLevel()

### Community 58 - "Batch Row Record Model"
Cohesion: 0.18
Nodes (11): BatchRowRecord, Index, Message, Preview, Status, BatchRowStatus, Confirmed, Failed (+3 more)

### Community 59 - "Run Specification & Inputs"
Cohesion: 0.20
Nodes (10): RecordInput, RecordId, RecordKey, Variables, RunSpec, Dependencies, PathRef, Records (+2 more)

### Community 60 - "User Profile Configuration"
Cohesion: 0.22
Nodes (8): UserProfileConfig, ApiBudgetLimit, DataDirectory, EmergencyStopHotkey, Language, OnlineEnabled, ProfileName, ProfileStore

### Community 61 - "OpenRPA CLI Adapter"
Cohesion: 0.27
Nodes (6): OpenRpaCliAdapter, OpenRpaCliResult, ExitCode, StandardError, StandardOutput, TimedOut

### Community 62 - "Multi-Agent Coordination Docs"
Cohesion: 0.36
Nodes (10): Architecture Subagent Role, Business Subagent Role, Implementation Subagent Role, Independent Review Subagent Role, Test Subagent Role, SATW 2.0 Master Prompt (Tech Lead Guidelines, Git Protocol & Architecture), Multi-Agent Development Coordination Protocol, SATW 2.0/2.1 Project Context (+2 more)

### Community 63 - "Cursor Badge Overlay Window"
Cohesion: 0.31
Nodes (4): CursorBadge, XY, BatchRecoveryBanner, Border

### Community 64 - "AI & System Module Specs"
Cohesion: 0.20
Nodes (10): BackupService, ConsentPolicy, PlanValidator, ProfileStore, ProviderRouter, M08: AI Providers Module, M09: AI Agent Module, M12: System & Settings Module (+2 more)

### Community 65 - "Retention Cleaner Service"
Cohesion: 0.27
Nodes (7): RetentionCleaner, RetentionCleanResult, DeletedCount, DeletedFiles, KeptCount, KeptFiles, ScannedCount

### Community 66 - "Study Fill Command Model"
Cohesion: 0.22
Nodes (7): StudyFillCommand, AllowSubmit, CommandId, Items, Mode, PageUrl, PlatformId

### Community 67 - "Run Lifecycle States"
Cohesion: 0.20
Nodes (9): RunState, Cancelled, Completed, Failed, Paused, Ready, Review, Running (+1 more)

### Community 68 - "Study Fill Report Model"
Cohesion: 0.22
Nodes (7): StudyFillReport, BlockedReason, CommandId, Details, FilledCount, Submitted, TotalCount

### Community 69 - "Study Solve Result Model"
Cohesion: 0.20
Nodes (9): StudySolveResult, AiCalled, CanAutoSubmit, GuardMessage, Items, PageUrl, PlatformId, RawAiResponse (+1 more)

### Community 70 - "SQLite v1 & v2 Schema Docs"
Cohesion: 0.31
Nodes (9): IRunRepository & Ports Contracts, Infrastructure.RunRepository, SQLite Table: event, SQLite Table: record, SQLite Table: run, SQLite Table: workflow, SQLite v2 Appendix Tables (personal_task, task_run, knowledge_entry, report_draft, report_source, review_hold), SQLite v2 Schema Upgrade (upgrade-v2.sql) (+1 more)

### Community 72 - "Study Capture Payload Model"
Cohesion: 0.22
Nodes (8): StudyCapturePayload, ImagePngBytes, PageTitle, PageUrl, PlatformId, Questions, RawText, SourceKind

### Community 74 - "WPF ListBox Views"
Cohesion: 0.22
Nodes (9): AiPlanStepsList, BatchRowsList, CatalogList, Items, KnowledgeResults, PersonalTasksList, StepPreview, StudyResultsList (+1 more)

### Community 75 - "Execution & Scheduler Module Specs"
Cohesion: 0.29
Nodes (8): DesktopLease, ReportBuilder, TaskSchedulerService, M03: Execution Coordinator Module, M04: Computer Use Module, M05: Data Connectors Module, M11: Tasks & Scheduler Module, Windows & Data Handlers (WindowsInputAdapter, WindowsTargetProbe, TabularDataAdapter, PdfDocumentReader)

### Community 77 - "Package Manifest Model"
Cohesion: 0.25
Nodes (7): PackageManifest, ContentHash, Dependencies, ExportedUtc, PackageVersion, WorkflowId, WorkflowName

### Community 78 - "SDS Application Component Specs"
Cohesion: 0.29
Nodes (7): Infrastructure.ConnectorGateway, Application.ExecutionCoordinator, Application.OnlinePolicy, Presentation.RunViewModel, Application.TargetGuard, Infrastructure.WorkflowAdapter, SQLite Table: request

### Community 79 - "Batch Session Status Enum"
Cohesion: 0.29
Nodes (7): BatchSessionStatus, Completed, Paused, Ready, Review, Running, Stopped

### Community 80 - "WPF CheckBox Controls"
Cohesion: 0.29
Nodes (7): AutoApproveWindows, CaptureLinks, KnowledgeVerifiedCheck, ShowPointer, ShowTyped, StudyAllowScreenshotCheck, CheckBox

### Community 81 - "SRS Core Use Cases UC-01..04"
Cohesion: 0.33
Nodes (5): Core Functional Requirements (FR-01 to FR-20), UC-01: Batch Row Workflow Recording & Replay, UC-02: PDF/Image Local OCR & Field Review, UC-03: Manual Takeover, Reconciliation & Recovery, UC-04: Controlled Online & AI Tasks

### Community 82 - "SRS v2 Use Cases UC-05..08"
Cohesion: 0.33
Nodes (6): Integrated v2 Functional Requirements (FR-21 to FR-34), Practice Lookup Strategies & Submission Modes (SRS 3.9), UC-05: Personal Document Processing, UC-06: Source-Traced Report Preparation, UC-07: Practice & Learning Assistant, UC-08: Personal Tasks & Scheduling

### Community 83 - "M06 Document & OCR Module Spec"
Cohesion: 0.40
Nodes (6): DocumentIntake, Application.DocumentService, TemplateRenderer, SQLite Table: document, SQLite Table: field, M06: Documents & OCR Module

### Community 84 - "M07 Knowledge & M10 Study Spec"
Cohesion: 0.40
Nodes (5): AnswerResolver, KnowledgeStore, SubmissionGuard, M07: Knowledge Store Module, M10: Learning Assistant Module

### Community 85 - "Draw.io Docker Compose Config"
Cohesion: 0.40
Nodes (4): image, ports, services, drawio-mcp

### Community 86 - "TXT Prototype Baseline & Build"
Cohesion: 0.50
Nodes (4): Bootstrap.Desktop, Infrastructure.TextBatchAdapter, TXT Prototype Baseline (local.text.check v1), Build, 93/93 Automated Checks & Offline Packaging (build.ps1, package-offline.ps1)

### Community 87 - "M01/M02 Recorder & Designer Specs"
Cohesion: 0.50
Nodes (3): M01: Action Recorder, M02: Workflow Designer, Workflow Handlers (WorkflowCatalog, WorkflowRecorder, WorkflowEditor, WorkflowQueue, WorkflowPackageService)

### Community 88 - "Evidence Kind Enum"
Cohesion: 0.50
Nodes (4): EvidenceKind, NotSaved, Saved, Unknown

### Community 91 - "Target WPF Screens SCR-01..12"
Cohesion: 0.67
Nodes (3): Target WPF Screens (SCR-01 to SCR-12), WPF View Files (WorkflowsView.xaml .. BackupView.xaml), 5-Tab WPF UI (SCR-01/04/05, SCR-02, SCR-06, SCR-09/10, SCR-11/12)

### Community 92 - "WPF TabControl Navigation"
Cohesion: 0.67
Nodes (3): BatchModeTabs, MainTabs, TabControl

### Community 93 - "WPF ProgressBar Controls"
Cohesion: 0.67
Nodes (3): BatchProgress, Progress, ProgressBar

## Knowledge Gaps
- **467 isolated node(s):** `Spent`, `Pending`, `InFlight`, `Unknown`, `Confirmed` (+462 more)
  These have ≤1 connection - possible missing edges or undocumented components. (Counts symbols only; 526 node(s) total have ≤1 connection when file, concept and rationale nodes are included.)
- **33 thin communities (<3 nodes) omitted from report** — run `graphify query` to explore isolated nodes.

## Suggested Questions
_Questions this graph is uniquely positioned to answer:_

- **Why does `Desktop` connect `Desktop App Entry & Recording` to `Core Namespaces & Project Root`, `Desktop Replay & UIA Recovery`, `Document Date Field Validation`, `Global Input Hook Events`, `Sensitive Log Redactor & Secrets`, `Workflow Recorder & Window Consent`, `Execution Coordinator Control Loop`, `Run Repository & Record States`, `AI Plan Service Serialization`, `Batch Session State & Serialization`, `File Stability & OCR Interfaces`, `Workflow Catalog Persistence`, `Document Intake & Report Builder`, `Win32 Input Adapter & Hotkeys`, `Localhost Bridge HTTP Server`, `SQLite Schema Migrator & Hotkeys`, `WPF Main Tab Bindings`, `Batch Workflow Tab Controls`, `AI Structured Answer Contracts`, `AI Provider Router & HTTP Client`, `Plan Validator & Online Policy`, `Knowledge Store Persistence`, `SCR-02 Recording & Desktop Check`, `Step Editor Dialog & Controls`, `Backup Service & Path Guard`, `SQLite Read Helper Utilities`, `Desktop Lease Exclusive Lock`, `SQLite v2 Store Queries`, `User Profile Configuration`, `Cursor Badge Overlay Window`, `Study Solve Result Model`, `Tesseract OCR CLI Engine`, `Study Capture Payload Model`, `Online Policy & Scheduler Bindings`?**
  _High betweenness centrality (0.205) - this node is a cross-community bridge._
- **Are the 3 inferred relationships involving `Desktop` (e.g. with `Checks.Main()` and `StudyAssistantMvpChecks.RunAsync()`) actually correct?**
  _`Desktop` has 3 INFERRED edges - model-reasoned connections that need verification._
- **What connects `Spent`, `Pending`, `InFlight` to the rest of the system?**
  _467 weakly-connected nodes found - possible documentation gaps or missing edges._
- **Should `Core Namespaces & Project Root` be split into smaller, more focused modules?**
  _Cohesion score 0.06926024167403477 - nodes in this community are weakly interconnected._
- **Why does `Button` connect `WPF Action Buttons & View` to `Step Editor Dialog & Controls`, `Desktop Replay & UIA Recovery`, `Desktop App Entry & Recording`?**
  _High betweenness centrality (0.046) - this node is a cross-community bridge._
- **Should `Desktop Replay & UIA Recovery` be split into smaller, more focused modules?**
  _Cohesion score 0.06234177215189873 - nodes in this community are weakly interconnected._
- **Why does `WindowsGlobalInputHook` connect `Global Input Hook Events` to `Core Namespaces & Project Root`, `SQLite Schema Migrator & Hotkeys`, `Desktop Replay & UIA Recovery`, `AI Structured Answer Contracts`, `Desktop App Entry & Recording`, `AI Provider Router & HTTP Client`, `Execution Coordinator Control Loop`, `SCR-02 Recording & Desktop Check`, `Desktop Lease Exclusive Lock`, `Win32 Input Adapter & Hotkeys`?**
  _High betweenness centrality (0.041) - this node is a cross-community bridge._