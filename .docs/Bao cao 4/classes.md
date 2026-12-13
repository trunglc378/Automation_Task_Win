# Hợp đồng kiểu dữ liệu giữa các lớp

[Trở về SDS](Report4_SDS_VIE.md) · [Sơ đồ lớp](diagrams/classes.svg)

Các chữ ký dưới đây là đề xuất C# để thống nhất cách gọi. Dấu + trên sơ đồ chỉ thao tác public, dấu − chỉ thành viên private. Hình rút gọn danh sách tham số. Các kiểu vận chuyển dữ liệu do dự án định nghĩa cần được kiểm chứng với runtime của commit OpenRPA tại M3.

## Thành viên chính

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

## Các phương thức công khai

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

## Ngữ nghĩa tham số và kết quả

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
