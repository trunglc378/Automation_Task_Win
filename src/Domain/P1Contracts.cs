using System;
using System.Collections.Generic;

namespace Automation.Domain
{
    public enum RecordedActionKind { Click, DoubleClick, TypeText, KeyPress, FocusWindow }
    public enum QueueItemState { Queued, Running, Completed, Failed, Cancelled }

    public sealed class WorkflowMetadata
    {
        public string Id { get; set; }
        public string Name { get; set; }
        public string Description { get; set; }
        public string FilePath { get; set; }
        public string VersionHash { get; set; }
        public DateTime UpdatedUtc { get; set; }
        public List<Step> Steps { get; set; }
        public List<string> Dependencies { get; set; }

        public WorkflowMetadata()
        {
            Steps = new List<Step>();
            Dependencies = new List<string>();
        }
    }

    public sealed class RecordedAction
    {
        public DateTime TimestampUtc { get; set; }
        public RecordedActionKind Kind { get; set; }
        public string WindowTitle { get; set; }
        public string ControlName { get; set; }
        public string Value { get; set; }
        public bool IsSensitive { get; set; }
    }

    public sealed class QueueItem
    {
        public string QueueId { get; set; }
        public string WorkflowId { get; set; }
        public string RunId { get; set; }
        public QueueItemState State { get; set; }
        public DateTime EnqueuedUtc { get; set; }
        public string Message { get; set; }
        public string ParentQueueId { get; set; }
        public string ParentWorkflowId { get; set; }
        public bool InheritedOnlineMode { get; set; }
        public Dictionary<string, string> InheritedContext { get; set; }
    }

    public sealed class PackageManifest
    {
        public string PackageVersion { get; set; }
        public string WorkflowId { get; set; }
        public string WorkflowName { get; set; }
        public string ContentHash { get; set; }
        public DateTime ExportedUtc { get; set; }
        public List<string> Dependencies { get; set; }

        public PackageManifest()
        {
            Dependencies = new List<string>();
        }
    }

    public sealed class UserProfileConfig
    {
        public string ProfileName { get; set; }
        public bool OnlineEnabled { get; set; }
        public decimal ApiBudgetLimit { get; set; }
        public string EmergencyStopHotkey { get; set; }
        public string DataDirectory { get; set; }
        public string Language { get; set; }

        public UserProfileConfig()
        {
            ProfileName = Environment.UserName;
            OnlineEnabled = false;
            ApiBudgetLimit = 0m;
            EmergencyStopHotkey = "Ctrl+Shift+Escape";
            Language = "vi-VN";
        }
    }
}
