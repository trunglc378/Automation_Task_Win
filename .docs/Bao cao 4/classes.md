# Hợp đồng kiểu dữ liệu giữa các lớp

[Trở về SDS](Report4_SDS_VIE.md) · [Sơ đồ lớp](diagrams/classes.svg)

Tài liệu v2.0 ghi API đọc được từ mã bản thử TXT và hợp đồng mở rộng của SATW. Các khối thuộc kiến trúc mục tiêu mô tả chữ ký dự kiến cho OpenRPA và các adapter đích. Dấu + trên sơ đồ chỉ thao tác public, dấu − chỉ thành viên private. Runtime OpenRPA thuộc bước P0.

## Mã hiện có và cách ghép bản thử

Bản TXT giới hạn tác động ngoài ở bước cuối. Trạng thái Review chặn tiếp tục. Dừng có thể kết thúc phiên với bản ghi UNKNOWN, vì vậy cần kiểm tra cả trạng thái bản ghi và bằng chứng trước lượt mới. LocalFilePath.Validate kiểm đường dẫn cục bộ ngay trước thao tác.

`Desktop` tại [Bootstrap](../../src/Bootstrap/App.xaml.cs) ghép `TextBatchAdapter` vừa làm `IWorkflowAdapter`, vừa làm `ITargetProbe`. Bộ probe TXT luôn trả tập cửa sổ rỗng và kết quả xác minh sai. Bước TXT không khai báo mục tiêu Windows. `RunRepository` nhận đường dẫn kho và DDL v1. Hai phương thức khởi tạo/lưu chỉ ghi kho cục bộ theo từng phiên. `SnapshotChanged` gửi một bản sao DTO; WPF lọc mã phiên và số thứ tự trên luồng UI.

| Thành phần đã có | Chữ ký hoặc dữ liệu đáng chú ý | Hành vi, lỗi và giới hạn |
|---|---|---|
| `Bootstrap.Desktop` | `Desktop()`, `Window View`, `static RunRepository OpenStore(string dir)` | Nạp XAML nhúng, chọn TXT và thư mục kết quả, cập nhật tiến độ với Dispatcher. Mỗi lượt có thư mục mới. Cấu hình tìm kiếm là `.satw` chứa dấu định dạng `SATW1` và chuỗi truy vấn. |
| `Application.ExecutionCoordinator` | `ExecutionCoordinator(IRunRepository repository, IWorkflowAdapter workflow, TargetGuard guard, OnlinePolicy policy = null)`, `event Action<RunSnapshot> SnapshotChanged` | Khóa lệnh và tác động bằng semaphore theo instance. `StartAsync` nạp, kiểm workflow rồi gọi `InitializeRunAsync`. `ResumeAsync` chỉ chạy tiếp khi phiên PAUSED còn trong bộ nhớ và kiểm lại đích trên bước có mục tiêu. Nếu phiên chỉ còn trong DB, trả snapshot. |
| `Application.WorkflowVariableBinder` | `string Bind(string template, IReadOnlyDictionary<string, string> variables)` | Thay biến `${...}` bằng dữ liệu đã truyền. Thiếu biến thì báo lỗi khi chuẩn bị bước. |
| `Application.TargetGuard` | `TargetGuard(ITargetProbe probe)`, `ResolveAsync`, `VerifyContextAsync` | Dò qua cổng với timeout. Chỉ trả cửa sổ/đích khi duy nhất và ngữ cảnh còn hợp lệ. |
| `Infrastructure.TextBatchAdapter` | `TextBatchAdapter(string[] files, string output, string phrase)`, `RunSpec CreateSpec(string id)`, phương thức của `IWorkflowAdapter` và `ITargetProbe` | Ánh xạ mỗi tệp vào một bản ghi, giữ danh sách đầu vào cố định. Ghi tệp tạm rồi di chuyển tới tên kết quả mới. Xác nhận bằng tên tệp kết quả; nếu I/O không rõ nhưng đích tồn tại, trả UNKNOWN. |
| `Infrastructure.RunRepository` | `RunRepository(string databasePath, string schemaPath)` và hợp đồng `IRunRepository` bên dưới | Dùng winsqlite3.dll và DDL v1. Khóa ngoại bật mỗi kết nối. Một giao dịch cho mỗi lần ghi; state và event commit cùng nhau. Đọc phục hồi tổng hợp `IN_FLIGHT` hoặc `UNKNOWN` vào số chờ đối chiếu. Schema khác v1 bị từ chối. |
| `Application.DocumentService` | `DocumentService(IDocumentReader reader, IOcrEngine engine)`, `ExtractAsync`, `ReviewAsync`, `string ReadVerifiedValue(string fieldKey)` | Gọi cổng đọc lớp chữ và OCR. Bộ ánh xạ trường và hàm kiểm tra nhận qua `ExtractionSpec`. Kho soát trong bộ nhớ; khóa trùng hoặc giá trị sửa sai báo lỗi. Chỉ trả biến đã soát hoặc hợp lệ. |
| `Application.OnlinePolicy` | `Mode`, `Evaluate`, `SetModeAsync`, `Task<T> DispatchAsync<T>(PolicyGrant grant, Func<CancellationToken, Task<T>> start, CancellationToken ct)` | Mặc định Offline. Kiểm quyền máy, thao tác, loại dữ liệu và thế hệ quyền trước khi gọi delegate. Đổi chế độ vô hiệu quyền cũ và hủy token của thế hệ cũ. Phần giá/nhà cung cấp/quyền gửi cuối là hợp đồng v2 mục tiêu. |

Hợp đồng lưu tiến độ đang có trong [Contracts.cs](../../src/Application/Ports/Contracts.cs):

```csharp
Task InitializeRunAsync(RunSpec spec, RunSnapshot snapshot, CancellationToken ct);
Task SaveRunAsync(RunSnapshot snapshot, CancellationToken ct);
Task<bool> MarkInFlightAsync(string runId, string recordId, string stepKey, RecordState expectedState, CancellationToken ct);
Task<bool> RecordOutcomeAsync(StepContext context, StepOutcome outcome, RecordState expectedState, CancellationToken ct);
Task<RunSnapshot> LoadRecoveryAsync(string runId, CancellationToken ct);
```

`StepContext` có `FinalStep` và `Online`. Đối chiếu chỉ nhận `Unknown` hoặc `InFlight` và cần căn cứ có mã tham chiếu. `Saved` có thể xác nhận bước, `NotSaved` đưa về Pending để người vận hành quyết định tiếp tục. Trước lúc ghi bên ngoài, `MarkInFlightAsync` kiểm trạng thái và commit dấu. Kết quả ghi có hạn thời gian riêng, kể cả sau tín hiệu hủy. Phiên chỉ còn trong SQLite được mở dưới dạng snapshot; khôi phục ngữ cảnh đích, luồng đối chiếu có UI và phát lại sau khởi động cần triển khai thêm.

## Hợp đồng mở rộng v2

| Hợp đồng thiết kế | Đầu vào và đầu ra | Điều kiện hoặc lỗi |
|---|---|---|
| `DocumentIntake` và `TemplateRenderer` | Tham chiếu nguồn, mẫu có phiên bản, tập trường đã duyệt → bản làm việc hoặc tài liệu xuất có vết nguồn. | Tên trùng sinh tên riêng. Trường thiếu chuyển chờ soát. Chỉ sử dụng tài nguyên được cấu hình. |
| `ReportBuilder` và `KnowledgeStore` | Kỳ, phạm vi/chỉ tiêu hoặc câu hỏi chuẩn hóa và nguồn → báo cáo với tập đóng góp hoặc kết quả tìm có căn cứ. | Xung đột nguồn cần xem xét. Mẫu số 0 trả chưa tính được. Các bản kiến thức còn giữ lịch sử theo nguồn và phiên bản. |
| `ProviderRouter`, `ConsentPolicy` và `PlanValidator` | Nhà cung cấp, ngân sách, loại dữ liệu, quyền và kế hoạch bước → quyền gửi hoặc kết quả kiểm kế hoạch. | Ngân sách mặc định 0, chuyển dịch vụ cần cấp phép. Kiểm tách quyền dữ liệu, quyền thực thi, quyền gửi cuối. Bước cần mạng được đánh dấu nếu cấu hình là Offline. |
| `AnswerResolver` và `SubmissionGuard` | Câu hỏi, nguồn, chiến lược và chế độ → gợi ý có căn cứ hoặc yêu cầu chạy bước qua M03. | Xung đột, thiếu điều kiện hay tác động trước chưa rõ thì chờ người dùng. |
| `TaskSchedulerService` và `DesktopLease` | Công việc, điều kiện kích hoạt, thông tin desktop → khóa lần chạy và quyền thực thi có hiệu lực giới hạn. | Bản ghi kích hoạt trùng dùng lại phiên. Tác vụ UI chờ nếu khóa máy hoặc desktop bận. Hạn công việc được quản lý riêng. |
| `ProfileStore` và `BackupService` | Hồ sơ Windows, đường dẫn kho, manifest → cấu hình cục bộ hoặc snapshot sao lưu/khôi phục. | Kiểm toàn vẹn, phiên bản và quyền ở vùng tạm trước đổi kho, bảo toàn kho hiện tại khi phép kiểm thất bại. |

## Hợp đồng kiến trúc mục tiêu của tám lớp

### Thành viên chính

| Lớp | Trường private đề xuất | Mục đích và vòng đời |
|---|---|---|
| RunViewModel | `ExecutionCoordinator coordinator`, `RunSnapshot current` | Gửi lệnh, thay ảnh chụp trạng thái theo phiên và số thứ tự trên luồng UI. |
| ExecutionCoordinator | `RunRepository repository`, `TargetGuard guard`, `CancellationTokenSource stop` | Điều phối một lần chạy. Hủy nguồn token khi kết thúc và giải phóng quyền điều khiển desktop. |
| WorkflowAdapter | `string versionHash` | Ràng buộc phiên với nội dung workflow đã nạp. |
| TargetGuard | `WindowRef target` | Giữ định danh cửa sổ quan sát được. Hủy tham chiếu khi đổi focus hoặc tiếp quản. |
| RunRepository | `DbConnection connection` | Mở kết nối SQLite theo đơn vị công việc. Không chia sẻ một transaction giữa các luồng. |
| DocumentService | `IOcrEngine engine` | Sử dụng mô hình có sẵn trên máy và giải phóng ảnh từng trang. |
| OnlinePolicy | `bool enabled`, `long generation` | Vô hiệu hóa quyền cũ ngay khi đổi chính sách. |
| ConnectorGateway | `OnlinePolicy policy`, `HttpClient client` | Kiểm tra lần cuối trước khi gửi, tái sử dụng client theo cấu hình dịch vụ. |

### Các phương thức công khai

Mỗi khối bắt đầu bằng tên lớp. Tham số `ct` kiểu `CancellationToken` dùng để dừng công việc có hỗ trợ hủy. Sau khi tác động bên ngoài có thể đã xảy ra, phần cập nhật nhật ký dùng thời hạn riêng để ghi nhận kết quả chưa xác định kể cả khi token thao tác đã hủy.

```csharp
// RunViewModel
public Task StartAsync(RunSpec runSpec, RunMode mode, CancellationToken ct);
public Task PauseAsync(string runId);
public Task ResumeAsync(string runId, CancellationToken ct);
public Task CancelAsync(string runId);
public Task EmergencyStopAsync(string runId);

// ExecutionCoordinator
public Task<RunSnapshot> StartAsync(RunSpec runSpec, RunMode mode, CancellationToken ct);
public Task<RunSnapshot> ResumeAsync(string runId, CancellationToken ct);
public Task<StepOutcome> ExecuteStepAsync(StepContext context, Step step, CancellationToken ct);
public Task<StepOutcome> ReconcileAsync(StepContext context, Evidence evidence, CancellationToken ct);
public Task PauseAsync(string runId);
public Task CancelAsync(string runId);
public Task EmergencyStopAsync(string runId);

// WorkflowAdapter
public Task<WorkflowDefinition> LoadAsync(string pathRef, string versionHash, CancellationToken ct);
public Task<ValidationResult> ValidateAsync(WorkflowDefinition definition, DependencySet dependencies, CancellationToken ct);
public Task<StepOutcome> ExecuteAsync(BoundStep boundStep, VerifiedTarget verifiedTarget, CancellationToken ct);

// TargetGuard
public Task<WindowRef> ResolveAsync(TargetSpec targetSpec, TimeSpan timeout, CancellationToken ct);
public Task<VerifiedTarget> VerifyContextAsync(WindowRef windowRef, string recordKey, string stepKey, CancellationToken ct);

// RunRepository
public Task<bool> MarkInFlightAsync(string runId, string recordId, string stepKey, RecordState expectedState, CancellationToken ct);
public Task<bool> RecordOutcomeAsync(StepContext context, StepOutcome outcome, RecordState expectedState, CancellationToken ct);
public Task<RunSnapshot> LoadRecoveryAsync(string runId, CancellationToken ct);

// DocumentService
public Task<ExtractionResult> ExtractAsync(DocumentRef documentRef, ExtractionSpec extractionSpec, CancellationToken ct);
public Task<FieldResult> ReviewAsync(string fieldKey, string correctedValue, CancellationToken ct);

// OnlinePolicy
public PolicyGrant Evaluate(Operation operation, DataClass[] dataClasses, MachineScope machineScope);
public Task SetModeAsync(OnlineMode mode, CancellationToken ct);

// ConnectorGateway
public Task<RemoteOutcome> SendAsync(OutboundRequest request, PolicyGrant policyGrant, CancellationToken ct);
public Task<RemoteOutcome> ReconcileAsync(string connector, string operationKey, CancellationToken ct);
```

### Ngữ nghĩa tham số và kết quả

| Nhóm | Quy ước |
|---|---|
| RunSpec, RunMode, RunSnapshot | Đầu vào gồm tham chiếu định nghĩa, mã băm, nguồn và tham số. Chế độ chạy từng bước hoặc toàn bộ. Snapshot mang runId, thứ tự cập nhật, trạng thái, bước và tổng số dòng từng nhóm. |
| StepContext, Step, BoundStep | Ngữ cảnh chứa định danh phiên, bản ghi và bước. Step mô tả hành động, điều kiện và giới hạn thử. BoundStep chứa tham số đã giải quyết sau kiểm tra kiểu và phạm vi. |
| WorkflowDefinition, DependencySet, ValidationResult | Định nghĩa giữ cấu trúc OpenRPA. Bộ phụ thuộc gồm tên, phiên bản và nguồn được phép. Kết quả trả các mục thiếu hoặc xung đột theo bước. |
| TargetSpec, WindowRef, VerifiedTarget | Tiêu chí tìm đích, mã tiến trình và cửa sổ, bằng chứng xác minh gắn với recordKey và stepKey. Hết hạn hoặc nhiều kết quả thì dừng trước khi phát thao tác. |
| Evidence, StepOutcome | Bằng chứng bao gồm nguồn đối chiếu, thời điểm và mã tham chiếu. Kết quả phân biệt chưa phát, đã xác minh, lỗi đã biết và chưa xác định. Kết quả chưa xác định bắt buộc qua ReconcileAsync. |
| RecordState và kết quả bool | expectedState là trạng thái đã đọc. true khi đổi đúng một dòng và commit sự kiện thành công. false nếu có xung đột, cần nạp lại trạng thái. Lỗi lưu trữ phát sinh ngoại lệ và chặn thao tác mới. |
| DocumentRef, ExtractionSpec | Tham chiếu tệp, băm nguồn, trang, mẫu, ngôn ngữ OCR và quy tắc kiểm tra. |
| ExtractionResult, FieldResult | Các trường kèm vị trí và lỗi từng trang. fieldKey là id trường trong phiên được phép. correctedValue được kiểm lại trước khi trả CORRECTED. |
| Operation, DataClass, MachineScope, OnlineMode | Hành động và đích yêu cầu, nhóm dữ liệu, điều kiện máy được cấp, chế độ ứng dụng. Kiểm độc lập quyền thực thi và quyền gửi. |
| PolicyGrant, OutboundRequest, RemoteOutcome | Quyết định gồm lý do, phạm vi và thế hệ. Gói gửi gắn connector, operationKey và nội dung được phép. Kết quả gồm trạng thái và mã đối chiếu đã lọc. Dịch vụ thiếu khả năng tra cứu thì giữ UNKNOWN để xử lý thủ công. |
