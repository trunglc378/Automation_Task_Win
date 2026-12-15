using System;
using System.Collections.Generic;
using Automation.Domain;

namespace Automation.Application
{
    /// <summary>
    /// M11 (FR-31): Personal task scheduler with occurrence deduplication and lock-screen awareness.
    /// Tasks requiring UI (NeedsUi = true) are deferred when the workstation is locked.
    /// </summary>
    public sealed class TaskSchedulerService
    {
        private readonly object gate = new object();
        private readonly Dictionary<string, PersonalTask> tasks = new Dictionary<string, PersonalTask>(StringComparer.OrdinalIgnoreCase);
        private readonly HashSet<string> executedOccurrences = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        private readonly Func<bool> isDesktopUnlocked;

        public TaskSchedulerService(Func<bool> isDesktopUnlocked)
        {
            this.isDesktopUnlocked = isDesktopUnlocked ?? delegate { return true; };
        }

        public void Register(PersonalTask task)
        {
            if (task == null) throw new ArgumentNullException("task");
            if (String.IsNullOrWhiteSpace(task.Id)) throw new ArgumentException("Task ID required.");
            if (String.IsNullOrWhiteSpace(task.Title)) throw new ArgumentException("Task title required.");
            if (task.TriggerKind != TriggerKind.Manual && String.IsNullOrWhiteSpace(task.TriggerValue))
                throw new ArgumentException("Non-manual trigger requires TriggerValue.");

            lock (gate) { tasks[task.Id] = task; }
        }

        public TaskDispatchResult TryTrigger(string taskId, string occurrenceKey)
        {
            if (String.IsNullOrWhiteSpace(taskId)) throw new ArgumentException("TaskId required.", "taskId");
            if (String.IsNullOrWhiteSpace(occurrenceKey)) throw new ArgumentException("OccurrenceKey required.", "occurrenceKey");

            lock (gate)
            {
                PersonalTask task;
                if (!tasks.TryGetValue(taskId, out task))
                    return new TaskDispatchResult { Status = TaskDispatchStatus.NotDue, Message = "Task not found." };

                string dedupKey = taskId + "::" + occurrenceKey;
                if (executedOccurrences.Contains(dedupKey))
                    return new TaskDispatchResult { Status = TaskDispatchStatus.SkippedDuplicate, Message = "Occurrence already executed." };

                if (task.NeedsUi && !isDesktopUnlocked())
                    return new TaskDispatchResult { Status = TaskDispatchStatus.DeferredLocked, Message = "Workstation locked; UI task deferred." };

                executedOccurrences.Add(dedupKey);
                return new TaskDispatchResult
                {
                    Status = TaskDispatchStatus.Dispatched,
                    RunId = "run-" + Guid.NewGuid().ToString("N"),
                    Message = "Dispatched."
                };
            }
        }
    }
}
