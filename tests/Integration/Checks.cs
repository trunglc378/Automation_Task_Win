using System;
using System.IO;
using System.Threading;
using System.Threading.Tasks;
using Automation.Application;
using Automation.Application.Ports;
using Automation.Bootstrap;
using Automation.Domain;
using Automation.Infrastructure;

class Checks
{
    static readonly CancellationToken ct=CancellationToken.None;
    static void Check(bool ok,string name)
    {
        if (!ok) throw new Exception(name);
        Console.WriteLine("PASS "+name);
    }
    [STAThread]
    static int Main()
    {
        string dir=Path.Combine(Path.GetTempPath(),"satw-"+Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(dir);
        try {
            var badgeType=typeof(Desktop).Assembly.GetType("Automation.Bootstrap.CursorBadge",true);
            var badge=(System.Windows.Window)Activator.CreateInstance(badgeType,new object[]{true,true});
            var handle=new System.Windows.Interop.WindowInteropHelper(badge).EnsureHandle();
            Check(handle!=IntPtr.Zero && !badge.ShowActivated && !badge.IsHitTestVisible && !badge.Focusable && badge.Topmost,
                  "pointer overlay initializes without activation or WPF hit testing");
            badge.Close();
            var desktop=new Desktop();
            var view=desktop.View;
            var panel=(System.Windows.Controls.ScrollViewer)view.FindName("RecoveryPanel");
            var pause=typeof(Desktop).GetMethod("PauseReplay",System.Reflection.BindingFlags.Instance|System.Reflection.BindingFlags.NonPublic);
            var pending=(Task)pause.Invoke(desktop,new object[]{"33/44","Chrome",false,ct,null,false,false});
            Check(!pending.IsCompleted && panel.Visibility==System.Windows.Visibility.Visible,"inline recovery waits without modal window");
            var stack=(System.Windows.Controls.StackPanel)panel.Content;
            var actions=(System.Windows.Controls.WrapPanel)stack.Children[stack.Children.Count-1];
            ((System.Windows.Controls.Button)actions.Children[0]).RaiseEvent(new System.Windows.RoutedEventArgs(System.Windows.Controls.Button.ClickEvent));
            Check(pending.IsCompleted && panel.Content==null && panel.Visibility==System.Windows.Visibility.Collapsed,"resume clears recovery panel");
            var uncertain=(Task)pause.Invoke(desktop,new object[]{"33/44","Chrome",true,ct,null,false,false});
            stack=(System.Windows.Controls.StackPanel)panel.Content;
            actions=(System.Windows.Controls.WrapPanel)stack.Children[stack.Children.Count-1];
            Check(actions.Children.Count==3 && ((System.Windows.Controls.Button)actions.Children[0]).Content.ToString()=="Thử lại","no blind resume after partial dispatch");
            ((System.Windows.Controls.Button)actions.Children[2]).RaiseEvent(new System.Windows.RoutedEventArgs(System.Windows.Controls.Button.ClickEvent));
            Check(uncertain.IsCompleted && panel.Content==null,"stop clears inline recovery");
            Check(view.FindName("PauseReplayButton")!=null && view.FindName("CaptureLinks")!=null,"pause and Chrome capture controls");
            Check(view.FindName("RepeatCount")!=null && view.FindName("StopReplay")!=null &&
                  view.FindName("StepPreview")!=null, "macro controls and preview loaded");
            foreach(var control in new[]{"StepAdd","StepEdit","StepDelete","StepUp","StepDown","ShowTyped","ReplayFromStep","RecoveryAttempts","RecoverySeconds","CaptureScope","ShowPointer","CheckPoint","RecoveryMode","RecoveryPanel"})
                Check(view.FindName(control)!=null,"step editor "+control);
            Check(view.FindName("Start")!=null && view.FindName("Items")!=null,"WPF resource and bindings");
            Check(view.FindName("MainTabs")!=null && view.FindName("OnlineToggle")!=null && view.FindName("KnowledgeSearch")!=null && view.FindName("BackupButton")!=null,"WPF new tabs and controls");
            view.Close();
            Run(dir).GetAwaiter().GetResult();
            return 0;
        } catch(Exception e) { Console.Error.WriteLine(e); return 1; }
        finally { Directory.Delete(dir,true); }
    }
    static bool RejectsPath(string path)
    {
        try { LocalFilePath.Validate(path,true); return false; }
        catch(IOException) { return true; }
    }
    sealed class NonFinalWriteAdapter : IWorkflowAdapter
    {
        public int DispatchCount { get; private set; }

        public Task<WorkflowDefinition> LoadAsync(string path, string version, CancellationToken token)
        {
            return Task.FromResult(new WorkflowDefinition { Steps = new[] {
                new Step { Key = "write", HasExternalEffect = true }, new Step { Key = "read" }
            } });
        }

        public Task<ValidationResult> ValidateAsync(WorkflowDefinition workflow, DependencySet dependencies, CancellationToken token)
        {
            return Task.FromResult(new ValidationResult { IsValid = true });
        }

        public Task<StepOutcome> ExecuteAsync(BoundStep step, VerifiedTarget target, CancellationToken token)
        {
            DispatchCount++;
            return Task.FromResult(StepOutcome.Of(OutcomeKind.Confirmed));
        }
    }

    static async Task<bool> RejectsOperation(Func<Task> operation)
    {
        try { await operation(); return false; }
        catch (InvalidOperationException) { return true; }
    }

    static async Task CheckNonFinalWrite(RunRepository store, RunSpec spec)
    {
        var adapter = new NonFinalWriteAdapter();
        var engine = new ExecutionCoordinator(store, adapter, null);
        Check(await RejectsOperation(() => engine.StartAsync(spec, RunMode.Continuous, ct))
            && await store.LoadRecoveryAsync(spec.RunId, ct) == null
            && adapter.DispatchCount == 0, "non-final write rejected before run creation");

        await store.InitializeRunAsync(spec, new RunSnapshot { RunId = spec.RunId, State = RunState.Ready }, ct);
        var context = new StepContext { RunId = spec.RunId, RecordId = spec.Records[0].RecordId,
            RecordKey = spec.Records[0].RecordKey, StepKey = "write", RecordState = RecordState.Pending };
        Check(await RejectsOperation(() => engine.ExecuteStepAsync(context, new Step { Key = "write", HasExternalEffect = true }, ct))
            && adapter.DispatchCount == 0, "standalone non-final write never dispatches");
        Check(await store.MarkInFlightAsync(context.RunId, context.RecordId, context.StepKey, RecordState.Pending, ct),
            "standalone rejection preserved pending state");
        context.RecordState = RecordState.InFlight;
        var evidence = new Evidence { Kind = EvidenceKind.Saved, Reference = "receipt" };
        Check(await RejectsOperation(() => engine.ReconcileAsync(context, evidence, ct))
            && !await store.RecordOutcomeAsync(context, StepOutcome.Of(OutcomeKind.Confirmed, evidence: evidence), RecordState.InFlight, ct)
            && (await store.LoadRecoveryAsync(spec.RunId, ct)).State == RunState.Review,
            "invalid reconciliation preserves durable checkpoint");
    }

    static async Task Run(string dir)
    {
        var path=Path.Combine(dir,"sample.txt");
        var second=Path.Combine(dir,"second.txt");
        File.WriteAllText(path,"Hồ sơ");
        File.WriteAllText(second,"ABC");
        var adapter=new TextBatchAdapter(new[]{path,second},dir,"HỒ");
        var store=Desktop.OpenStore(dir);
        var engine=new ExecutionCoordinator(store,adapter,new TargetGuard(adapter));
        var spec=adapter.CreateSpec("r1");
        var first=await engine.StartAsync(spec,RunMode.SingleStep,ct);
        Check(first.State==RunState.Paused && first.Confirmed==1 && !File.Exists(Path.Combine(dir,"00002.txt")),"pause after first");
        var end=await engine.ResumeAsync("r1",ct);
        Check(end.State==RunState.Completed && end.Confirmed==2,"resume and complete");
        var result=Path.Combine(dir,"00001.txt");
        Check(File.ReadAllText(result).EndsWith("Đạt") && File.ReadAllText(Path.Combine(dir,"00002.txt")).EndsWith("Không đạt"),"Vietnamese matching");
        var recovered=await Desktop.OpenStore(dir).LoadRecoveryAsync("r1",ct);
        Check(recovered.Confirmed==2 && recovered.State==RunState.Completed,"SQLite reopen");
        File.WriteAllText(result,"existing");
        var collision=await engine.StartAsync(adapter.CreateSpec("r2"),RunMode.Continuous,ct);
        Check(collision.State==RunState.Review && File.ReadAllText(result)=="existing","collision needs review");
        var blocked=await engine.ResumeAsync("r2",ct);
        Check(blocked.State==RunState.Review && blocked.Sequence==collision.Sequence && File.ReadAllText(result)=="existing","resume blocked while review remains");
        await engine.EmergencyStopAsync("r2");
        Check((await engine.ResumeAsync("r2",ct)).State==RunState.Stopped,"stopped run cannot resume");
        Check((await store.LoadRecoveryAsync("r2",ct)).State==RunState.Stopped,"stop state persisted before return");
        Check(RejectsPath(@"\\server\share\sample.txt") && RejectsPath(path+":alternate") && RejectsPath("input.txt"),"offline paths reject UNC, ADS and relative paths");
        Check(File.ReadAllText(path)=="Hồ sơ","source unchanged");
        File.WriteAllBytes(path,new byte[]{255,255});
        var step=new BoundStep { Step=new Step { Key="check" },Value="0" };
        Check((await adapter.ExecuteAsync(step,null,ct)).Kind==OutcomeKind.Failed,"invalid UTF-8");
        var policy=new OnlinePolicy();
        var scope=new MachineScope { Allowed=true,AllowConnector=true,AllowedData=new[]{DataClass.Text} };
        Check(!policy.Evaluate(Operation.Connector,new[]{DataClass.Text},scope).Allowed,"offline default");
        await policy.SetModeAsync(OnlineMode.Online,ct);
        var grant=policy.Evaluate(Operation.Connector,new[]{DataClass.Text},scope);
        Check(grant.Allowed && !policy.Evaluate(Operation.Execute,new[]{DataClass.Text},scope).Allowed,"separate permission");
        await policy.SetModeAsync(OnlineMode.Offline,ct);
        await policy.SetModeAsync(OnlineMode.Online,ct);
        int sent=0;
        try { await policy.DispatchAsync(grant,t=>Task.FromResult(++sent),ct); }
        catch(InvalidOperationException) {}
        Check(sent==0,"stale grant rejected");
        await CheckNonFinalWrite(store, adapter.CreateSpec("non-final"));
        await DocumentChecks.Run();
        await InterruptionChecks.Run(dir);
        MacroChecks.Run(Check);
        P1Checks.Run(dir, Check);
        P2Checks.Run(dir, Check);
        P3Checks.Run(Check);
        V2CoverageChecks.RunAll();
        V2FullFeatureChecks.RunAll();
        StudyAssistantMvpChecks.Run(Check);
    }
}
