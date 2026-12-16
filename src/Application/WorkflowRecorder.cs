using System;
using System.Collections.Generic;
using Automation.Domain;

namespace Automation.Application
{
    /// <summary>
    /// M01 (FR-02, FR-03): Records actions in an explicitly selected target window.
    /// Never captures passwords or sensitive fields.
    /// </summary>
    public sealed class WorkflowRecorder
    {
        private static readonly string[] SensitiveKeywords = new[]
        {
            "password", "passwd", "pwd", "matkhau", "mat_khau", "secret", "token", "otp", "pin", "cvv", "apikey"
        };

        private readonly object gate = new object();
        private readonly List<RecordedAction> actions = new List<RecordedAction>();
        private string targetWindowTitle;
        private bool isRecording;
        private HashSet<string> approved;

        public bool IsRecording
        {
            get { lock (gate) { return isRecording; } }
        }

        public string TargetWindowTitle
        {
            get { lock (gate) { return targetWindowTitle; } }
        }

        public void Start(string selectedWindowTitle)
        {
            if (String.IsNullOrWhiteSpace(selectedWindowTitle))
                throw new ArgumentException("A target window must be explicitly selected before recording.", "selectedWindowTitle");

            lock (gate)
            {
                actions.Clear();
                targetWindowTitle = selectedWindowTitle;
                approved = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
                foreach(string name in selectedWindowTitle.Split(';'))
                    if(!String.IsNullOrWhiteSpace(name)) approved.Add(name.Trim());
                isRecording = true;
            }
        }

        public void StartFlexible()
        {
            lock(gate)
            {
                actions.Clear();
                targetWindowTitle="Linh hoạt";
                approved=new HashSet<string>(StringComparer.OrdinalIgnoreCase);
                isRecording=true;
            }
        }

        public void ApproveWindow(string name)
        {
            lock(gate)
            {
                if(!isRecording || String.IsNullOrWhiteSpace(name)) throw new InvalidOperationException("Không có phiên ghi.");
                approved.Add(name);
            }
        }

        public void Stop()
        {
            lock (gate)
            {
                isRecording = false;
            }
        }

        public bool TryCapture(RecordedActionKind kind, string windowTitle, string controlName, string value, bool isPasswordControl, string replaySelector=null)
        {
            lock (gate)
            {
                if (!isRecording) return false;
                if (!approved.Contains(windowTitle))
                    return false;

                bool sensitive = isPasswordControl || IsSensitiveControl(controlName);
                if (sensitive)
                {
                    // Never store password or sensitive field values.
                    actions.Add(new RecordedAction
                    {
                        TimestampUtc = DateTime.UtcNow,
                        Kind = kind,
                        WindowTitle = windowTitle,
                        ControlName = controlName,
                        Value = null,
                        IsSensitive = true
                    });
                    return false;
                }

                actions.Add(new RecordedAction
                {
                    TimestampUtc = DateTime.UtcNow,
                    Kind = kind,
                    WindowTitle = windowTitle,
                    ControlName = replaySelector ?? controlName,
                    Value = value,
                    IsSensitive = false
                });
                return true;
            }
        }

        public bool RemoveLastNonSensitiveAction()
        {
            lock (gate)
            {
                if (!isRecording || actions.Count == 0) return false;
                for (int i = actions.Count - 1; i >= 0; i--)
                {
                    if (!actions[i].IsSensitive && actions[i].Kind==RecordedActionKind.KeyPress)
                    {
                        actions.RemoveAt(i);
                        return true;
                    }
                }
                return false;
            }
        }

        public IReadOnlyList<RecordedAction> GetActions()
        {
            lock (gate) { return new List<RecordedAction>(actions); }
        }

        public WorkflowDefinition ToWorkflowDefinition(string applicationName)
        {
            var steps = new List<Step>();
            lock (gate)
            {
                int index = 0;
                foreach (RecordedAction act in actions)
                {
                    if (act.IsSensitive) continue;
                    index++;
                    steps.Add(new Step
                    {
                        Key = "step-" + index + "-" + act.Kind.ToString().ToLowerInvariant(),
                        ValueTemplate = act.Value ?? "",
                        HasExternalEffect = false,
                        Target = new TargetSpec
                        {
                            Application = act.WindowTitle,
                            Selector = act.ControlName ?? ""
                        }
                    });
                }
            }
            return new WorkflowDefinition { Steps = steps };
        }

        public static bool IsSensitiveControl(string controlName)
        {
            if (String.IsNullOrWhiteSpace(controlName)) return false;
            string lower = controlName.ToLowerInvariant();
            for (int i = 0; i < SensitiveKeywords.Length; i++)
            {
                if (lower.Contains(SensitiveKeywords[i])) return true;
            }
            return false;
        }
    }
}
