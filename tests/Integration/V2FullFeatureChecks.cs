using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using System.Threading;
using System.Windows;
using System.Windows.Threading;
using Automation.Application;
using Automation.Bootstrap;
using Automation.Domain;
using Automation.Infrastructure;

static class V2FullFeatureChecks
{
    private static readonly CancellationToken Ct = CancellationToken.None;

    private static void Check(bool condition, string name)
    {
        if (!condition)
            throw new Exception("FAILED: " + name);
        Console.WriteLine("PASS " + name);
    }

    public static void RunAll()
    {
        CheckHook01();
        CheckHook02VietnameseKeyTranslation();
        CheckAiHttp01();
        CheckAiHttp02();
        CheckOpenRpa01();
        CheckPack01();
        CheckWpfV2Controls();
    }

    private static void CheckHook01()
    {
        var hook = new WindowsGlobalInputHook();
        hook.TargetWindowTitleFilter = "SoanThao";

        bool matchIgnoreCase = hook.ShouldCaptureWindow("Tai lieu - SOANTHAO - Phien ban 2");
        bool rejectOther = !hook.ShouldCaptureWindow("Trinh duyet khac");
        bool rejectEmpty = !hook.ShouldCaptureWindow("");

        bool stopValid = hook.IsEmergencyStopKey(0x7B, true, true);
        bool stopNoCtrl = !hook.IsEmergencyStopKey(0x7B, false, true);
        bool stopNoShift = !hook.IsEmergencyStopKey(0x7B, true, false);
        bool stopNoMod = !hook.IsEmergencyStopKey(0x7B, false, false);
        bool stopWrongKey = !hook.IsEmergencyStopKey(0x7A, true, true);

        hook.Dispose();
        hook.Dispose();
        bool disposedSafe = !hook.IsRunning;

        Check(
            matchIgnoreCase &&
            rejectOther &&
            rejectEmpty &&
            stopValid &&
            stopNoCtrl &&
            stopNoShift &&
            stopNoMod &&
            stopWrongKey &&
            disposedSafe,
            "HOOK-01");
    }

    private static void CheckHook02VietnameseKeyTranslation()
    {
        string packetD = WindowsGlobalInputHook.TranslateVirtualKey(0xE7, (int)'Đ', false, false);
        string packetU = WindowsGlobalInputHook.TranslateVirtualKey(0xE7, (int)'ư', false, false);
        string shiftIgnored = WindowsGlobalInputHook.TranslateVirtualKey(0xA0, 0, true, false);
        string lowerA = WindowsGlobalInputHook.TranslateVirtualKey(0x41, 0, false, false);
        string upperA = WindowsGlobalInputHook.TranslateVirtualKey(0x41, 0, true, false);
        string semicolon = WindowsGlobalInputHook.TranslateVirtualKey(0xBA, 0, false, false);

        Check(packetD == "Đ" && packetU == "ư" && shiftIgnored == null &&
              lowerA == "a" && upperA == "A" && semicolon == ";",
              "HOOK-02");
    }

    private static void CheckAiHttp01()
    {
        var policy = new OnlinePolicy();
        var router = new ProviderRouter(policy, 0m);
        var client = new OnlineAiHttpClient(policy, router);
        var provider = new AiProviderConfig
        {
            ProviderId = "free-local-test",
            EndpointUrl = "https://127.0.0.1:1/v1/prompt",
            Model = "test-model",
            IsFreeTier = true,
            EstimatedCostPerCall = 0m
        };

        bool blockedOffline = false;
        try
        {
            client.SendPromptAsync(provider, "Xin chao offline", Ct).GetAwaiter().GetResult();
        }
        catch (InvalidOperationException)
        {
            blockedOffline = true;
        }

        Check(blockedOffline && client.LastRedactedLog == null, "AIHTTP-01");
    }

    private static void CheckAiHttp02()
    {
        var policy = new OnlinePolicy();
        policy.SetModeAsync(OnlineMode.Online, Ct).GetAwaiter().GetResult();
        var router = new ProviderRouter(policy, 0m);
        var client = new OnlineAiHttpClient(policy, router);

        var paidProvider = new AiProviderConfig
        {
            ProviderId = "paid-provider",
            EndpointUrl = "https://127.0.0.1:1/v1/prompt",
            Model = "paid-model",
            IsFreeTier = false,
            EstimatedCostPerCall = 0.05m
        };

        var unknownPriceProvider = new AiProviderConfig
        {
            ProviderId = "unknown-price-provider",
            EndpointUrl = "https://127.0.0.1:1/v1/prompt",
            Model = "unknown-model",
            IsFreeTier = true,
            EstimatedCostPerCall = null
        };

        bool paidBlocked = false;
        try
        {
            client.SendPromptAsync(paidProvider, "Yeu cau tra phi", Ct).GetAwaiter().GetResult();
        }
        catch (InvalidOperationException)
        {
            paidBlocked = true;
        }

        bool unknownBlocked = false;
        try
        {
            client.SendPromptAsync(unknownPriceProvider, "Yeu cau khong ro gia", Ct).GetAwaiter().GetResult();
        }
        catch (InvalidOperationException)
        {
            unknownBlocked = true;
        }

        Check(paidBlocked && unknownBlocked && router.Spent == 0m, "AIHTTP-02");
    }

    private static void CheckOpenRpa01()
    {
        string missingPath = Path.Combine(
            Path.GetTempPath(),
            "satw-missing-openrpa-" + Guid.NewGuid().ToString("N"),
            "OpenRPA.exe");
        var adapter = new OpenRpaCliAdapter(missingPath);

        bool resolveThrewVietnamese = false;
        try
        {
            adapter.ResolveExecutablePath();
        }
        catch (FileNotFoundException ex)
        {
            resolveThrewVietnamese =
                !String.IsNullOrWhiteSpace(ex.Message) &&
                ex.Message.IndexOf("Không tìm thấy", StringComparison.OrdinalIgnoreCase) >= 0 &&
                ex.Message.IndexOf("OpenRPA.exe", StringComparison.OrdinalIgnoreCase) >= 0;
        }

        bool runThrewVietnamese = false;
        try
        {
            adapter.RunWorkflowAsync("wf-demo", null, Ct).GetAwaiter().GetResult();
        }
        catch (FileNotFoundException ex)
        {
            runThrewVietnamese =
                !String.IsNullOrWhiteSpace(ex.Message) &&
                ex.Message.IndexOf("Không tìm thấy", StringComparison.OrdinalIgnoreCase) >= 0 &&
                ex.Message.IndexOf("OpenRPA.exe", StringComparison.OrdinalIgnoreCase) >= 0;
        }

        Check(resolveThrewVietnamese && runThrewVietnamese, "OPENRPA-01");
    }

    private static void CheckPack01()
    {
        string repoRoot = FindRepoRoot();
        string manifestPath = Path.Combine(repoRoot, "src", "Bootstrap", "app.manifest");
        string issPath = Path.Combine(repoRoot, "tools", "SATW-Setup.iss");

        bool filesExist = File.Exists(manifestPath) && File.Exists(issPath);
        string manifestText = filesExist ? File.ReadAllText(manifestPath, Encoding.UTF8) : "";
        string issText = filesExist ? File.ReadAllText(issPath, Encoding.UTF8) : "";

        bool hasPerMonitorV2 = manifestText.IndexOf("PerMonitorV2", StringComparison.Ordinal) >= 0;
        bool hasX64Compatible = issText.IndexOf("x64compatible", StringComparison.Ordinal) >= 0;
        bool hasAutomationExe = issText.IndexOf("Automation.exe", StringComparison.Ordinal) >= 0;

        Check(filesExist && hasPerMonitorV2 && hasX64Compatible && hasAutomationExe, "PACK-01");
    }

    private static void CheckWpfV2Controls()
    {
        string[] requiredControls = new string[]
        {
            "DeleteWorkflowButton",
            "ChooseDocButton",
            "DocPreviewBox",
            "DocDateInput",
            "DocValidateButton",
            "DocOcrCheckButton",
            "DocStatus",
            "CreateSamplePlanButton",
            "EvaluatePlanButton",
            "ApprovePlanButton",
            "AiPlanStepsList",
            "AiPlanStatus",
            "TaskTitleInput",
            "TaskTriggerInput",
            "AddTaskButton",
            "PostponeTaskButton",
            "PersonalTasksList",
            "SchedulerStatus",
            "RestoreBackupButton",
            "KnowledgeSaveButton",
            "ReplayWorkflowButton"
        };

        List<string> missingControls = null;
        Exception staException = null;

        ThreadStart work = delegate
        {
            Window view = null;
            try
            {
                view = new Desktop().View;
                var missing = new List<string>();
                for (int i = 0; i < requiredControls.Length; i++)
                {
                    if (view.FindName(requiredControls[i]) == null)
                        missing.Add(requiredControls[i]);
                }
                missingControls = missing;
            }
            catch (Exception ex)
            {
                staException = ex;
            }
            finally
            {
                if (view != null)
                    view.Close();
            }
        };

        if (Thread.CurrentThread.GetApartmentState() == ApartmentState.STA)
        {
            work();
        }
        else
        {
            var thread = new Thread(new ThreadStart(delegate
            {
                try
                {
                    work();
                }
                finally
                {
                    Dispatcher.CurrentDispatcher.InvokeShutdown();
                }
            }));
            thread.SetApartmentState(ApartmentState.STA);
            thread.Start();
            thread.Join();
        }

        if (staException != null)
            throw new Exception("WPF-V2-CONTROLS failed to load WorkflowsView.xaml: " + staException.Message, staException);

        Check(missingControls != null && missingControls.Count == 0, "WPF-V2-CONTROLS");
    }

    private static string FindRepoRoot()
    {
        string[] startDirs = new string[]
        {
            Directory.GetCurrentDirectory(),
            AppDomain.CurrentDomain.BaseDirectory
        };

        for (int i = 0; i < startDirs.Length; i++)
        {
            string dir = startDirs[i];
            while (!String.IsNullOrEmpty(dir))
            {
                string manifestCandidate = Path.Combine(dir, "src", "Bootstrap", "app.manifest");
                string issCandidate = Path.Combine(dir, "tools", "SATW-Setup.iss");
                if (File.Exists(manifestCandidate) && File.Exists(issCandidate))
                    return dir;

                DirectoryInfo parent = Directory.GetParent(dir);
                dir = parent != null ? parent.FullName : null;
            }
        }

        return Directory.GetCurrentDirectory();
    }
}
