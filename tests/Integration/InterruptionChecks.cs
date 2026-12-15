using System;
using System.IO;
using System.Threading;
using System.Threading.Tasks;
using Automation.Application;
using Automation.Application.Ports;
using Automation.Bootstrap;
using Automation.Domain;

// Deterministic barrier between target effect and acknowledgement.
internal sealed class InterruptionChecks : IWorkflowAdapter
{
    private readonly TaskCompletionSource<bool> entered =
        new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);
    private int writes;
    public Task<WorkflowDefinition> LoadAsync(string path, string hash, CancellationToken ct)
    {
        return Task.FromResult(new WorkflowDefinition {
            Steps = new[] { new Step { Key = "save", HasExternalEffect = true } }
        });
    }
    public Task<ValidationResult> ValidateAsync(WorkflowDefinition definition, DependencySet deps, CancellationToken ct)
    {
        return Task.FromResult(new ValidationResult { IsValid = true });
    }
    public async Task<StepOutcome> ExecuteAsync(BoundStep step, VerifiedTarget target, CancellationToken ct)
    {
        Interlocked.Increment(ref writes);
        entered.TrySetResult(true);
        await Task.Delay(5000, ct);
        throw new TimeoutException("Expected interruption");
    }

    public static async Task Run(string dir)
    {
        foreach (bool stop in new[] { false, true })
        {
            var id = stop ? "stop-during-write" : "pause-during-write";
            var folder = Directory.CreateDirectory(Path.Combine(dir, id)).FullName;
            var store = Desktop.OpenStore(folder);
            var adapter = new InterruptionChecks();
            var engine = new ExecutionCoordinator(store, adapter, null);
            var spec = new RunSpec { RunId = id, PathRef = "target", VersionHash = "1",
                Records = new[] { new RecordInput { RecordId = "row", RecordKey = "012" },
                                  new RecordInput { RecordId = "next", RecordKey = "013" } } };
            var ct = CancellationToken.None;
            var run = engine.StartAsync(spec, RunMode.Continuous, ct);
            if (await Task.WhenAny(adapter.entered.Task, run, Task.Delay(5000)) != adapter.entered.Task)
                throw new Exception("No write observed");
            var interrupt = stop ? engine.EmergencyStopAsync(id) : engine.PauseAsync(id);
            if (await Task.WhenAny(interrupt, Task.Delay(6000)) != interrupt)
                throw new Exception("Control command timed out");
            await interrupt;
            var result = await run;
            var expected = stop ? RunState.Stopped : RunState.Review;
            var recovered = await Desktop.OpenStore(folder).LoadRecoveryAsync(id, ct);
            var resumed = await engine.ResumeAsync(id, ct);
            if (result.State != expected || recovered.State != expected || resumed.State != expected ||
                recovered.Unknown != 1 || recovered.Confirmed != 0 || adapter.writes != 1)
                throw new Exception("Unresolved side effect replayed or lost: " + id);
            Console.WriteLine("PASS " + id + " no duplicate and durable uncertainty");
        }
    }
}
