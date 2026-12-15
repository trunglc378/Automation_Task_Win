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

        public PersonalTask GetTask(string taskId)
        {
            if (String.IsNullOrWhiteSpace(taskId)) return null;
            lock (gate)
            {
                PersonalTask task;
                return tasks.TryGetValue(taskId, out task) ? task : null;
            }
        }

        /// <summary>
        /// FR-31 / BR-13: Updates only personal DueAtUtc without altering TriggerKind or TriggerValue (auto-run schedule).
        /// </summary>
        public PersonalTask PostponePersonalDueDate(string taskId, DateTime newDueAtUtc)
        {
            return UpdatePersonalDueDate(taskId, newDueAtUtc);
        }

        /// <summary>
        /// FR-31 / BR-13: Updates only personal DueAtUtc without altering TriggerKind or TriggerValue (auto-run schedule).
        /// </summary>
        public PersonalTask UpdatePersonalDueDate(string taskId, DateTime? newDueAtUtc)
        {
            if (String.IsNullOrWhiteSpace(taskId))
                throw new ArgumentException("TaskId required.", "taskId");

            lock (gate)
            {
                PersonalTask task;
                if (!tasks.TryGetValue(taskId, out task))
                    throw new InvalidOperationException("Task not found: " + taskId);

                task.DueAtUtc = newDueAtUtc;
                return task;
            }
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

    /// <summary>
    /// M11 (FR-31, IT-V2-012, TC-40): Debounces bursts of file write events and emits
    /// exactly one trigger per file after its size remains stable across StabilityWindow.
    /// </summary>
    public sealed class FileStabilityTracker
    {
        private sealed class FileObservation
        {
            public string FilePath;
            public long LastSizeBytes;
            public DateTime StableSinceUtc;
            public bool Triggered;
        }

        private readonly object gate = new object();
        private readonly TimeSpan stabilityWindow;
        private readonly Dictionary<string, FileObservation> observations =
            new Dictionary<string, FileObservation>(StringComparer.OrdinalIgnoreCase);

        public FileStabilityTracker(TimeSpan stabilityWindow)
        {
            if (stabilityWindow < TimeSpan.Zero)
                throw new ArgumentOutOfRangeException("stabilityWindow", "Stability window cannot be negative.");
            this.stabilityWindow = stabilityWindow;
        }

        public TimeSpan StabilityWindow { get { return stabilityWindow; } }

        public bool RecordEvent(string filePath, long fileSizeBytes, DateTime observedUtc)
        {
            if (String.IsNullOrWhiteSpace(filePath))
                throw new ArgumentException("File path required.", "filePath");
            if (fileSizeBytes < 0)
                throw new ArgumentOutOfRangeException("fileSizeBytes", "File size cannot be negative.");

            string key = filePath.Trim();
            DateTime utc = observedUtc.ToUniversalTime();

            lock (gate)
            {
                FileObservation obs;
                if (!observations.TryGetValue(key, out obs))
                {
                    obs = new FileObservation
                    {
                        FilePath = key,
                        LastSizeBytes = fileSizeBytes,
                        StableSinceUtc = utc,
                        Triggered = false
                    };
                    observations[key] = obs;
                }
                else if (obs.LastSizeBytes != fileSizeBytes)
                {
                    obs.LastSizeBytes = fileSizeBytes;
                    obs.StableSinceUtc = utc;
                    obs.Triggered = false;
                }

                if (!obs.Triggered && (utc - obs.StableSinceUtc) >= stabilityWindow)
                {
                    obs.Triggered = true;
                    return true;
                }

                return false;
            }
        }

        public IReadOnlyList<string> CollectStableFiles(DateTime nowUtc)
        {
            DateTime utc = nowUtc.ToUniversalTime();
            var ready = new List<string>();
            lock (gate)
            {
                foreach (KeyValuePair<string, FileObservation> kv in observations)
                {
                    FileObservation obs = kv.Value;
                    if (!obs.Triggered && (utc - obs.StableSinceUtc) >= stabilityWindow)
                    {
                        obs.Triggered = true;
                        ready.Add(obs.FilePath);
                    }
                }
            }
            return ready;
        }

        public void Reset(string filePath)
        {
            if (String.IsNullOrWhiteSpace(filePath)) return;
            lock (gate)
            {
                observations.Remove(filePath.Trim());
            }
        }
    }
}
