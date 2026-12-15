using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using Automation.Application.Ports;
using Automation.Domain;

namespace Automation.Application
{
    public sealed class ExecutionCoordinator
    {
        private readonly IRunRepository repository;
        private readonly IWorkflowAdapter workflow;
        private readonly TargetGuard guard;
        private readonly OnlinePolicy policy;
        private readonly DesktopLease desktopLease;
        private readonly Action releaseHeldInputs;
        private readonly WorkflowVariableBinder binder = new WorkflowVariableBinder();
        private readonly SemaphoreSlim commands = new SemaphoreSlim(1, 1);
        private readonly SemaphoreSlim effects = new SemaphoreSlim(1, 1);
        private readonly object control = new object();
        private CancellationTokenSource active;
        private RunState? requested;
        private RunSnapshot current;
        private RunSpec specification;
        private RunMode runMode;
        private WorkflowDefinition definition;

        public event Action<RunSnapshot> SnapshotChanged;

        public ExecutionCoordinator(IRunRepository repository, IWorkflowAdapter workflow, TargetGuard guard, OnlinePolicy policy = null)
            : this(repository, workflow, guard, policy, null, null)
        {
        }

        public ExecutionCoordinator(
            IRunRepository repository,
            IWorkflowAdapter workflow,
            TargetGuard guard,
            OnlinePolicy policy,
            DesktopLease desktopLease,
            Action releaseHeldInputs = null)
        {
            if (repository == null) throw new ArgumentNullException("repository");
            if (workflow == null) throw new ArgumentNullException("workflow");
            this.repository = repository;
            this.workflow = workflow;
            this.guard = guard;
            this.policy = policy;
            this.desktopLease = desktopLease;
            this.releaseHeldInputs = releaseHeldInputs;
        }

        public async Task<RunSnapshot> StartAsync(RunSpec runSpec, RunMode mode, CancellationToken ct)
        {
            if (runSpec == null || String.IsNullOrWhiteSpace(runSpec.RunId) || runSpec.Records == null)
                throw new ArgumentException("A run identifier and records are required.", "runSpec");

            await commands.WaitAsync(ct).ConfigureAwait(false);
            try
            {
                if (current != null && (current.State == RunState.Paused || current.State == RunState.Review))
                    throw new InvalidOperationException("Finish or cancel the active run first.");

                var loaded = await workflow.LoadAsync(runSpec.PathRef, runSpec.VersionHash, ct).ConfigureAwait(false);
                var validation = await workflow.ValidateAsync(loaded, runSpec.Dependencies, ct).ConfigureAwait(false);
                if (!validation.IsValid || loaded.Steps == null || loaded.Steps.Count == 0)
                    throw new InvalidOperationException(validation.Message ?? "Workflow has no executable steps.");

                for (int i = 0; i < loaded.Steps.Count - 1; i++)
                    if (loaded.Steps[i].HasExternalEffect)
                        throw new InvalidOperationException("Only the final step can write to an external target.");

                var initial = new RunSnapshot { RunId = runSpec.RunId, State = RunState.Ready, Online = IsOnline() };
                await repository.InitializeRunAsync(runSpec, Copy(initial), ct).ConfigureAwait(false);
                specification = runSpec;
                definition = loaded;
                runMode = mode;
                current = initial;
                Publish();
                return await RunAsync(ct).ConfigureAwait(false);
            }
            finally { commands.Release(); }
        }

        public async Task<RunSnapshot> ResumeAsync(string runId, CancellationToken ct)
        {
            await commands.WaitAsync(ct).ConfigureAwait(false);
            try
            {
                if (current == null || current.RunId != runId)
                {
                    var recovery = await repository.LoadRecoveryAsync(runId, ct).ConfigureAwait(false);
                    if (recovery == null) throw new InvalidOperationException("Run was not found.");
                    return recovery;
                }

                if (current.State != RunState.Paused) return Copy(current);
                return await RunAsync(ct).ConfigureAwait(false);
            }
            finally { commands.Release(); }
        }

        public Task PauseAsync(string runId) { return ControlAsync(runId, RunState.Paused); }
        public Task CancelAsync(string runId) { return ControlAsync(runId, RunState.Cancelled); }
        public async Task EmergencyStopAsync(string runId)
        {
            try
            {
                await ControlAsync(runId, RunState.Stopped).ConfigureAwait(false);
            }
            finally
            {
                if (releaseHeldInputs != null) releaseHeldInputs();
            }
        }

        public async Task<StepOutcome> ExecuteStepAsync(StepContext context, Step step, CancellationToken ct)
        {
            if (step.Enabled.HasValue && !step.Enabled.Value)
                return StepOutcome.Of(OutcomeKind.Confirmed, "Step is disabled and skipped.");

            if (step.HasExternalEffect && !context.FinalStep)
                throw new InvalidOperationException("Only the final step can write to an external target.");

            await effects.WaitAsync(ct).ConfigureAwait(false);
            try { return await ExecuteCoreAsync(context, step, ct).ConfigureAwait(false); }
            finally { effects.Release(); }
        }

        public async Task<StepOutcome> ReconcileAsync(StepContext context, Evidence evidence, CancellationToken ct)
        {
            if (!context.FinalStep)
                throw new InvalidOperationException("Only a final-step checkpoint can be reconciled.");

            if (context.RecordState != RecordState.Unknown && context.RecordState != RecordState.InFlight)
                throw new InvalidOperationException("Only an unresolved write can be reconciled.");

            await commands.WaitAsync(ct).ConfigureAwait(false);
            try
            {
                if (evidence == null || String.IsNullOrWhiteSpace(evidence.Reference) || evidence.Kind == EvidenceKind.Unknown)
                    return StepOutcome.Of(OutcomeKind.Unknown, "Target evidence is inconclusive.");

                var outcome = StepOutcome.Of(evidence.Kind == EvidenceKind.Saved ?
                    OutcomeKind.Confirmed : OutcomeKind.NotDispatched, evidence: evidence);
                if (!await repository.RecordOutcomeAsync(context, outcome, context.RecordState, ct).ConfigureAwait(false))
                    return StepOutcome.Of(OutcomeKind.Unknown, "The persisted record changed.");

                if (current != null && current.RunId == context.RunId && current.State == RunState.Review)
                {
                    var record = specification.Records[current.RecordIndex];
                    var step = definition.Steps[current.StepIndex];
                    if (record.RecordId == context.RecordId && step.Key == context.StepKey)
                    {
                        current.Unknown = Math.Max(0, current.Unknown - 1);
                        if (outcome.Kind == OutcomeKind.Confirmed) Advance(true);
                        await SaveAsync(RunState.Paused, null).ConfigureAwait(false);
                    }
                }

                return outcome;
            }
            finally { commands.Release(); }
        }

        private async Task<RunSnapshot> RunAsync(CancellationToken ct)
        {
            DesktopLeaseToken lease = desktopLease != null ? desktopLease.AcquireOrThrow(current.RunId) : null;
            using (lease)
            using (var tokenSource = CancellationTokenSource.CreateLinkedTokenSource(ct))
            {
                lock (control)
                {
                    active = tokenSource;
                    requested = null;
                }

                try
                {
                    await SaveAsync(RunState.Running, null).ConfigureAwait(false);
                    while (current.RecordIndex < specification.Records.Count)
                    {
                        tokenSource.Token.ThrowIfCancellationRequested();
                        var record = specification.Records[current.RecordIndex];
                        var step = definition.Steps[current.StepIndex];
                        if (step.Enabled.HasValue && !step.Enabled.Value)
                        {
                            Advance(true);
                            if (current.RecordIndex >= specification.Records.Count)
                            {
                                await SaveAsync(current.Failed == 0 ? RunState.Completed : RunState.Failed, "Skipped disabled step.").ConfigureAwait(false);
                                return Copy(current);
                            }
                            continue;
                        }

                        var context = new StepContext
                        {
                            RunId = current.RunId, RecordId = record.RecordId, RecordKey = record.RecordKey,
                            StepKey = step.Key, Variables = record.Variables, RecordState = RecordState.Pending,
                            FinalStep = current.StepIndex == definition.Steps.Count - 1, Online = IsOnline()
                        };

                        var outcome = await ExecuteStepAsync(context, step, tokenSource.Token).ConfigureAwait(false);
                        var next = ApplyOutcome(outcome);
                        var interruption = RequestedState();
                        if (interruption.HasValue)
                        {
                            if (interruption != RunState.Paused || next == RunState.Running) next = interruption.Value;
                        }
                        await SaveAsync(next, outcome.Message).ConfigureAwait(false);
                        if (next != RunState.Running) return Copy(current);
                    }

                    await SaveAsync(RequestedState() ?? RunState.Completed, null).ConfigureAwait(false);
                    return Copy(current);
                }
                catch (OperationCanceledException) { }
                finally
                {
                    lock (control) active = null;
                }
                await SaveAsync(RequestedState() ?? RunState.Paused, null).ConfigureAwait(false);
                return Copy(current);
            }
        }

        private async Task<StepOutcome> ExecuteCoreAsync(StepContext context, Step step, CancellationToken ct)
        {
            if (context.RecordState != RecordState.Pending)
                return StepOutcome.Of(OutcomeKind.Unknown, "Reconcile the previous result before retrying.");

            var bound = new BoundStep { Step = step, Value = binder.Bind(step.ValueTemplate, context.Variables) };
            WindowRef window = null;
            if (step.Target != null)
            {
                if (guard == null) return StepOutcome.Of(OutcomeKind.NotDispatched, "Target checking is unavailable.");
                window = await guard.ResolveAsync(step.Target, TimeSpan.FromSeconds(5), ct).ConfigureAwait(false);
                if (window == null) return StepOutcome.Of(OutcomeKind.NotDispatched, "Target is missing or ambiguous.");
            }

            var expected = context.RecordState;
            if (step.HasExternalEffect)
            {
                if (!await repository.MarkInFlightAsync(context.RunId, context.RecordId, context.StepKey, expected, ct).ConfigureAwait(false))
                    return StepOutcome.Of(OutcomeKind.Unknown, "Failed to establish the write checkpoint.");
                expected = RecordState.InFlight;
            }

            StepOutcome outcome = null;
            int maxRetries = (!step.HasExternalEffect && step.RetryLimit > 0) ? step.RetryLimit : 0;
            for (int attempt = 0; attempt <= maxRetries; attempt++)
            {
                bool dispatched = false;
                try
                {
                    VerifiedTarget target = null;
                    if (window != null)
                        target = await guard.VerifyContextAsync(window, context.RecordKey, context.StepKey, ct).ConfigureAwait(false);
                    ct.ThrowIfCancellationRequested();
                    if (window != null && target == null)
                        outcome = StepOutcome.Of(OutcomeKind.NotDispatched, "Target context changed.");
                    else
                    {
                        dispatched = true;
                        outcome = await workflow.ExecuteAsync(bound, target, ct).ConfigureAwait(false);
                    }
                }
                catch (Exception)
                {
                    outcome = dispatched && step.HasExternalEffect
                        ? StepOutcome.Of(OutcomeKind.Unknown, "Target effect could not be verified.")
                        : StepOutcome.Of(ct.IsCancellationRequested ? OutcomeKind.NotDispatched : OutcomeKind.Failed, "Step execution interrupted.");
                }

                if (step.HasExternalEffect || outcome == null || outcome.Kind != OutcomeKind.Failed || ct.IsCancellationRequested)
                    break;
            }

            if (outcome == null || (step.HasExternalEffect && outcome.Kind == OutcomeKind.Confirmed &&
                (outcome.Evidence == null || outcome.Evidence.Kind != EvidenceKind.Saved || String.IsNullOrWhiteSpace(outcome.Evidence.Reference))))
                outcome = StepOutcome.Of(OutcomeKind.Unknown, "Target confirmation evidence is missing.");

            using (var deadline = new CancellationTokenSource(TimeSpan.FromSeconds(5)))
            {
                try
                {
                    if (await repository.RecordOutcomeAsync(context, outcome, expected, deadline.Token).ConfigureAwait(false))
                        return outcome;
                }
                catch (Exception)
                {
                    // The durable checkpoint is recovered on the next open.
                }
            }

            return StepOutcome.Of(OutcomeKind.Unknown, "The step result could not be committed.");
        }

        private RunState ApplyOutcome(StepOutcome outcome)
        {
            switch (outcome.Kind)
            {
                case OutcomeKind.Unknown:
                    current.Unknown++;
                    return RunState.Review;
                case OutcomeKind.NotDispatched:
                    return RunState.Paused;
                case OutcomeKind.Failed:
                    Advance(false);
                    break;
                case OutcomeKind.Confirmed:
                    Advance(true);
                    break;
            }

            if (current.RecordIndex >= specification.Records.Count)
                return current.Failed == 0 ? RunState.Completed : RunState.Failed;
            return runMode == RunMode.SingleStep ? RunState.Paused : RunState.Running;
        }

        private void Advance(bool succeeded)
        {
            if (succeeded && current.StepIndex + 1 < definition.Steps.Count)
            {
                current.StepIndex++;
                return;
            }

            if (succeeded) current.Confirmed++;
            else current.Failed++;
            current.RecordIndex++;
            current.StepIndex = 0;
        }

        private async Task ControlAsync(string runId, RunState state)
        {
            lock (control)
            {
                if (current != null && current.RunId == runId && active != null)
                {
                    if (!requested.HasValue || requested == RunState.Paused || state == RunState.Stopped)
                        requested = state;
                    active.Cancel();
                }
            }

            await commands.WaitAsync().ConfigureAwait(false);
            try
            {
                if (current != null && current.RunId == runId &&
                    (current.State == RunState.Paused || current.State == RunState.Review) && state != RunState.Paused)
                    await SaveAsync(state, null).ConfigureAwait(false);
            }
            finally { commands.Release(); }
        }

        private RunState? RequestedState() { lock (control) return requested; }
        private bool IsOnline() { return policy != null && policy.Mode == OnlineMode.Online; }

        private async Task SaveAsync(RunState state, string message)
        {
            current.State = state;
            current.Message = message;
            current.Online = IsOnline();
            current.Sequence++;
            using (var deadline = new CancellationTokenSource(TimeSpan.FromSeconds(5)))
                await repository.SaveRunAsync(Copy(current), deadline.Token).ConfigureAwait(false);
            Publish();
        }

        private void Publish()
        {
            var handler = SnapshotChanged;
            if (handler != null) handler(Copy(current));
        }

        private static RunSnapshot Copy(RunSnapshot snapshot)
        {
            return new RunSnapshot
            {
                RunId = snapshot.RunId, Sequence = snapshot.Sequence, State = snapshot.State,
                RecordIndex = snapshot.RecordIndex, StepIndex = snapshot.StepIndex,
                Confirmed = snapshot.Confirmed, Failed = snapshot.Failed, Unknown = snapshot.Unknown,
                Online = snapshot.Online, Message = snapshot.Message
            };
        }
    }
}
