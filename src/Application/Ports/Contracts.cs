using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using Automation.Domain;

namespace Automation.Application.Ports
{
    public interface IRunRepository
    {
        Task InitializeRunAsync(RunSpec spec, RunSnapshot snapshot, CancellationToken ct);
        Task SaveRunAsync(RunSnapshot snapshot, CancellationToken ct);
        Task<bool> MarkInFlightAsync(string runId, string recordId, string stepKey, RecordState expectedState, CancellationToken ct);
        Task<bool> RecordOutcomeAsync(StepContext context, StepOutcome outcome, RecordState expectedState, CancellationToken ct);
        Task<RunSnapshot> LoadRecoveryAsync(string runId, CancellationToken ct);
    }

    public interface IWorkflowAdapter
    {
        Task<WorkflowDefinition> LoadAsync(string pathRef, string versionHash, CancellationToken ct);
        Task<ValidationResult> ValidateAsync(WorkflowDefinition definition, DependencySet dependencies, CancellationToken ct);
        Task<StepOutcome> ExecuteAsync(BoundStep boundStep, VerifiedTarget verifiedTarget, CancellationToken ct);
    }

    public interface ITargetProbe
    {
        Task<IReadOnlyList<WindowRef>> FindAsync(TargetSpec spec, CancellationToken ct);
        Task<bool> IsCurrentAsync(WindowRef target, string recordKey, string stepKey, CancellationToken ct);
    }

    public interface IOnlinePolicy
    {
        PolicyGrant Evaluate(Operation operation, DataClass[] dataClasses, MachineScope machineScope);
        Task<T> DispatchAsync<T>(PolicyGrant grant, Func<CancellationToken, Task<T>> start, CancellationToken ct);
    }

    public interface IDocumentReader
    {
        Task<IReadOnlyList<PageText>> ReadTextAsync(DocumentRef document, CancellationToken ct);
        Task<byte[]> RenderAsync(DocumentRef document, int page, CancellationToken ct);
    }

    public interface IOcrEngine
    {
        Task<string> RecognizeAsync(byte[] image, string language, CancellationToken ct);
    }
}

