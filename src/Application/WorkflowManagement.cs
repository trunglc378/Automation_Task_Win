using System;
using System.Collections.Generic;
using System.IO;
using System.Security.Cryptography;
using System.Text;
using Automation.Domain;

namespace Automation.Application
{
    /// <summary>
    /// M02 (FR-01, FR-03): Manages workflow catalog (create, open, save, duplicate, delete).
    /// </summary>
    public sealed class WorkflowCatalog
    {
        private readonly string rootDirectory;

        public WorkflowCatalog(string rootDirectory)
        {
            if (String.IsNullOrWhiteSpace(rootDirectory))
                throw new ArgumentException("Catalog directory is required.", "rootDirectory");
            this.rootDirectory = Path.GetFullPath(rootDirectory);
            Directory.CreateDirectory(this.rootDirectory);
        }

        public WorkflowMetadata Save(WorkflowMetadata workflow)
        {
            if (workflow == null) throw new ArgumentNullException("workflow");
            if (String.IsNullOrWhiteSpace(workflow.Name))
                throw new ArgumentException("Workflow name is required.");
            if (String.IsNullOrWhiteSpace(workflow.Id))
                workflow.Id = Guid.NewGuid().ToString("N");

            workflow.UpdatedUtc = DateTime.UtcNow;
            string path = Path.Combine(rootDirectory, workflow.Id + ".satw");
            string content = Serialize(workflow);
            workflow.VersionHash = ComputeSha256(content);
            workflow.FilePath = path;

            string tempPath = path + "." + Guid.NewGuid().ToString("N") + ".tmp";
            File.WriteAllText(tempPath, content, new UTF8Encoding(false));
            try
            {
                if (File.Exists(path)) File.Replace(tempPath, path, null);
                else File.Move(tempPath, path);
            }
            finally { if (File.Exists(tempPath)) File.Delete(tempPath); }
            return workflow;
        }

        public WorkflowMetadata Load(string workflowId)
        {
            if (String.IsNullOrWhiteSpace(workflowId))
                throw new ArgumentException("Workflow ID is required.", "workflowId");
            string path = Path.Combine(rootDirectory, workflowId + ".satw");
            if (!File.Exists(path)) return null;
            string content = File.ReadAllText(path, Encoding.UTF8);
            WorkflowMetadata meta = Deserialize(content);
            meta.FilePath = path;
            meta.VersionHash = ComputeSha256(content);
            return meta;
        }

        public IReadOnlyList<WorkflowMetadata> ListAll()
        {
            var list = new List<WorkflowMetadata>();
            foreach (string file in Directory.GetFiles(rootDirectory, "*.satw"))
            {
                string content = File.ReadAllText(file, Encoding.UTF8);
                WorkflowMetadata meta = Deserialize(content);
                meta.FilePath = file;
                meta.VersionHash = ComputeSha256(content);
                list.Add(meta);
            }
            return list;
        }

        public WorkflowMetadata Duplicate(string workflowId, string newName)
        {
            WorkflowMetadata source = Load(workflowId);
            if (source == null) throw new FileNotFoundException("Workflow not found.", workflowId);
            var copy = new WorkflowMetadata
            {
                Id = Guid.NewGuid().ToString("N"),
                Name = String.IsNullOrWhiteSpace(newName) ? source.Name + " (Ban sao)" : newName,
                Description = source.Description,
                Steps = new List<Step>(source.Steps),
                Dependencies = source.Dependencies != null ? new List<string>(source.Dependencies) : new List<string>()
            };
            return Save(copy);
        }

        public bool Delete(string workflowId)
        {
            if (String.IsNullOrWhiteSpace(workflowId)) return false;
            string path = Path.Combine(rootDirectory, workflowId + ".satw");
            if (!File.Exists(path)) return false;
            File.Delete(path);
            return true;
        }

        public static string Serialize(WorkflowMetadata wf)
        {
            var sb = new StringBuilder();
            sb.AppendLine("ID=" + Escape(wf.Id));
            sb.AppendLine("NAME=" + Escape(wf.Name));
            sb.AppendLine("DESC=" + Escape(wf.Description ?? ""));
            sb.AppendLine("UPDATED=" + wf.UpdatedUtc.ToString("O"));
            if (wf.Dependencies != null && wf.Dependencies.Count > 0)
            {
                var escapedDeps = new List<string>();
                foreach (string d in wf.Dependencies)
                {
                    if (!String.IsNullOrWhiteSpace(d)) escapedDeps.Add(Escape(d.Trim()));
                }
                if (escapedDeps.Count > 0)
                    sb.AppendLine("DEPS=" + String.Join(",", escapedDeps.ToArray()));
            }
            if (wf.Steps != null)
            {
                foreach (Step s in wf.Steps)
                {
                    string app = s.Target != null ? (s.Target.Application ?? "") : "";
                    string sel = s.Target != null ? (s.Target.Selector ?? "") : "";
                    sb.AppendLine("STEP=" + Escape(s.Key ?? "") + "|" + Escape(s.ValueTemplate ?? "") + "|" +
                                  (s.HasExternalEffect ? "1" : "0") + "|" + Escape(app) + "|" + Escape(sel));
                }
            }
            return sb.ToString();
        }

        public static WorkflowMetadata Deserialize(string text)
        {
            var wf = new WorkflowMetadata();
            using (var reader = new StringReader(text ?? ""))
            {
                string line;
                while ((line = reader.ReadLine()) != null)
                {
                    if (line.StartsWith("ID=")) wf.Id = Unescape(line.Substring(3));
                    else if (line.StartsWith("NAME=")) wf.Name = Unescape(line.Substring(5));
                    else if (line.StartsWith("DESC=")) wf.Description = Unescape(line.Substring(5));
                    else if (line.StartsWith("UPDATED="))
                    {
                        DateTime dt;
                        if (DateTime.TryParse(line.Substring(8), out dt)) wf.UpdatedUtc = dt.ToUniversalTime();
                    }
                    else if (line.StartsWith("DEPS="))
                    {
                        string rawDeps = line.Substring(5);
                        if (!String.IsNullOrWhiteSpace(rawDeps))
                        {
                            foreach (string dep in rawDeps.Split(','))
                            {
                                string cleaned = Unescape(dep).Trim();
                                if (!String.IsNullOrEmpty(cleaned)) wf.Dependencies.Add(cleaned);
                            }
                        }
                    }
                    else if (line.StartsWith("STEP="))
                    {
                        string[] parts = line.Substring(5).Split('|');
                        if (parts.Length >= 5)
                        {
                            wf.Steps.Add(new Step
                            {
                                Key = Unescape(parts[0]),
                                ValueTemplate = Unescape(parts[1]),
                                HasExternalEffect = parts[2] == "1",
                                Target = new TargetSpec
                                {
                                    Application = Unescape(parts[3]),
                                    Selector = Unescape(parts[4])
                                }
                            });
                        }
                    }
                }
            }
            return wf;
        }

        public static string ComputeSha256(string content)
        {
            using (var sha = SHA256.Create())
            {
                byte[] hash = sha.ComputeHash(Encoding.UTF8.GetBytes(content ?? ""));
                return BitConverter.ToString(hash).Replace("-", "").ToLowerInvariant();
            }
        }

        private static string Escape(string s)
        {
            return (s ?? "").Replace("\\", "\\\\").Replace("\r", "\\r").Replace("\n", "\\n").Replace("|", "\\p");
        }

        private static string Unescape(string s)
        {
            var result = new StringBuilder();
            for (int i = 0; i < s.Length; i++)
            {
                if (s[i] == '\\' && i + 1 < s.Length)
                {
                    char c = s[i + 1];
                    if (c == 'p' || c == 'n' || c == 'r' || c == '\\')
                    {
                        result.Append(c == 'p' ? '|' : c == 'n' ? '\n' : c == 'r' ? '\r' : '\\');
                        i++;
                        continue;
                    }
                }
                result.Append(s[i]);
            }
            return result.ToString();
        }
    }

    /// <summary>
    /// M02/M03 (FR-17): FIFO queue for workflow runs with sub-workflow context inheritance.
    /// While a parent workflow is running, its child sub-workflows may execute under the parent's
    /// context/permissions while unrelated queued workflows wait until the parent completes.
    /// </summary>
    public sealed class WorkflowQueue
    {
        private readonly object gate = new object();
        private readonly List<QueueItem> items = new List<QueueItem>();

        public QueueItem Enqueue(string workflowId, string runId)
        {
            return Enqueue(workflowId, runId, false, null);
        }

        public QueueItem Enqueue(string workflowId, string runId, bool onlineMode, IDictionary<string, string> context)
        {
            if (String.IsNullOrWhiteSpace(workflowId)) throw new ArgumentException("WorkflowId required.", "workflowId");
            if (String.IsNullOrWhiteSpace(runId)) throw new ArgumentException("RunId required.", "runId");
            var item = new QueueItem
            {
                QueueId = Guid.NewGuid().ToString("N"),
                WorkflowId = workflowId,
                RunId = runId,
                State = QueueItemState.Queued,
                EnqueuedUtc = DateTime.UtcNow,
                InheritedOnlineMode = onlineMode,
                InheritedContext = CloneContext(context)
            };
            lock (gate) { items.Add(item); }
            return item;
        }

        public QueueItem EnqueueChild(string parentQueueId, string childWorkflowId, string childRunId)
        {
            if (String.IsNullOrWhiteSpace(parentQueueId)) throw new ArgumentException("ParentQueueId required.", "parentQueueId");
            if (String.IsNullOrWhiteSpace(childWorkflowId)) throw new ArgumentException("ChildWorkflowId required.", "childWorkflowId");
            if (String.IsNullOrWhiteSpace(childRunId)) throw new ArgumentException("ChildRunId required.", "childRunId");

            lock (gate)
            {
                QueueItem parent = FindByQueueId(parentQueueId);
                if (parent == null)
                    throw new InvalidOperationException("Parent queue item not found: " + parentQueueId);
                if (parent.State != QueueItemState.Running)
                    throw new InvalidOperationException("Child workflow can only be enqueued while parent workflow is running.");

                var child = new QueueItem
                {
                    QueueId = Guid.NewGuid().ToString("N"),
                    WorkflowId = childWorkflowId,
                    RunId = childRunId,
                    State = QueueItemState.Queued,
                    EnqueuedUtc = DateTime.UtcNow,
                    ParentQueueId = parent.QueueId,
                    ParentWorkflowId = parent.WorkflowId,
                    InheritedOnlineMode = parent.InheritedOnlineMode,
                    InheritedContext = CloneContext(parent.InheritedContext)
                };
                items.Add(child);
                return child;
            }
        }

        public QueueItem DequeueNext()
        {
            lock (gate)
            {
                var runningIds = new HashSet<string>(StringComparer.Ordinal);
                for (int i = 0; i < items.Count; i++)
                {
                    if (items[i].State == QueueItemState.Running)
                        runningIds.Add(items[i].QueueId);
                }

                if (runningIds.Count > 0)
                {
                    for (int i = 0; i < items.Count; i++)
                    {
                        if (items[i].State == QueueItemState.Queued &&
                            !String.IsNullOrEmpty(items[i].ParentQueueId) &&
                            runningIds.Contains(items[i].ParentQueueId))
                        {
                            items[i].State = QueueItemState.Running;
                            return items[i];
                        }
                    }
                    return null;
                }

                for (int i = 0; i < items.Count; i++)
                {
                    if (items[i].State == QueueItemState.Queued && String.IsNullOrEmpty(items[i].ParentQueueId))
                    {
                        items[i].State = QueueItemState.Running;
                        return items[i];
                    }
                }
                return null;
            }
        }

        public void Complete(string queueId, QueueItemState finalState, string message)
        {
            lock (gate)
            {
                for (int i = 0; i < items.Count; i++)
                {
                    if (items[i].QueueId == queueId)
                    {
                        items[i].State = finalState;
                        items[i].Message = message;
                        return;
                    }
                }
            }
        }

        public IReadOnlyList<QueueItem> Snapshot()
        {
            lock (gate) { return new List<QueueItem>(items); }
        }

        private QueueItem FindByQueueId(string queueId)
        {
            for (int i = 0; i < items.Count; i++)
            {
                if (items[i].QueueId == queueId) return items[i];
            }
            return null;
        }

        private static Dictionary<string, string> CloneContext(IDictionary<string, string> source)
        {
            var copy = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            if (source != null)
            {
                foreach (KeyValuePair<string, string> kv in source)
                {
                    copy[kv.Key] = kv.Value;
                }
            }
            return copy;
        }
    }

    /// <summary>
    /// M02/M12 (FR-18): Export and import workflow packages with SHA-256 manifest verification.
    /// </summary>
    public sealed class WorkflowPackageService
    {
        public PackageManifest ExportPackage(WorkflowMetadata workflow, string packagePath)
        {
            if (workflow == null) throw new ArgumentNullException("workflow");
            if (String.IsNullOrWhiteSpace(packagePath)) throw new ArgumentException("Package path required.", "packagePath");

            var deps = new List<string>();
            if (workflow.Dependencies != null)
            {
                foreach (string d in workflow.Dependencies)
                {
                    if (!String.IsNullOrWhiteSpace(d)) deps.Add(d.Trim());
                }
            }

            string body = WorkflowCatalog.Serialize(workflow);
            string hash = WorkflowCatalog.ComputeSha256(body);
            var manifest = new PackageManifest
            {
                PackageVersion = "2.0",
                WorkflowId = workflow.Id ?? Guid.NewGuid().ToString("N"),
                WorkflowName = workflow.Name ?? "Unnamed",
                ContentHash = hash,
                ExportedUtc = DateTime.UtcNow,
                Dependencies = deps
            };

            var sb = new StringBuilder();
            sb.AppendLine("SATW_PACKAGE_V2");
            sb.AppendLine("PKG_VERSION=" + manifest.PackageVersion);
            sb.AppendLine("WF_ID=" + manifest.WorkflowId);
            sb.AppendLine("WF_NAME=" + manifest.WorkflowName);
            sb.AppendLine("SHA256=" + manifest.ContentHash);
            sb.AppendLine("EXPORTED=" + manifest.ExportedUtc.ToString("O"));
            sb.AppendLine("DEPS=" + String.Join(",", deps.ToArray()));
            sb.AppendLine("---BODY---");
            sb.Append(body);

            string dir = Path.GetDirectoryName(Path.GetFullPath(packagePath));
            if (!String.IsNullOrEmpty(dir)) Directory.CreateDirectory(dir);
            File.WriteAllText(packagePath, sb.ToString(), new UTF8Encoding(false));
            return manifest;
        }

        public WorkflowMetadata ImportPackage(string packagePath)
        {
            return ImportPackageCore(packagePath, null, false);
        }

        public WorkflowMetadata ImportPackage(string packagePath, ICollection<string> availableDependencies)
        {
            return ImportPackageCore(packagePath, availableDependencies, true);
        }

        private WorkflowMetadata ImportPackageCore(string packagePath, ICollection<string> availableDependencies, bool enforceDependencies)
        {
            if (String.IsNullOrWhiteSpace(packagePath) || !File.Exists(packagePath))
                throw new FileNotFoundException("Package file not found.", packagePath);

            string raw = File.ReadAllText(packagePath, Encoding.UTF8);
            const string marker = "---BODY---";
            int idx = raw.IndexOf(marker, StringComparison.Ordinal);
            if (idx < 0 || !raw.StartsWith("SATW_PACKAGE_V2", StringComparison.Ordinal))
                throw new InvalidDataException("Invalid SATW package format.");

            string header = raw.Substring(0, idx);
            string body = raw.Substring(idx + marker.Length).TrimStart('\r', '\n');

            string expectedHash = null;
            var headerDeps = new List<string>();
            using (var reader = new StringReader(header))
            {
                string line;
                while ((line = reader.ReadLine()) != null)
                {
                    if (line.StartsWith("SHA256=")) expectedHash = line.Substring(7).Trim();
                    else if (line.StartsWith("DEPS="))
                    {
                        string rawDeps = line.Substring(5).Trim();
                        if (!String.IsNullOrEmpty(rawDeps))
                        {
                            foreach (string dep in rawDeps.Split(','))
                            {
                                string cleaned = dep.Trim();
                                if (!String.IsNullOrEmpty(cleaned)) headerDeps.Add(cleaned);
                            }
                        }
                    }
                }
            }

            string actualHash = WorkflowCatalog.ComputeSha256(body);
            if (String.IsNullOrEmpty(expectedHash) || !String.Equals(expectedHash, actualHash, StringComparison.OrdinalIgnoreCase))
                throw new InvalidDataException("Package integrity check failed (SHA-256 mismatch).");

            WorkflowMetadata wf = WorkflowCatalog.Deserialize(body);
            wf.VersionHash = actualHash;

            var mergedDeps = new List<string>();
            var seenDeps = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            foreach (string d in headerDeps)
            {
                if (seenDeps.Add(d)) mergedDeps.Add(d);
            }
            if (wf.Dependencies != null)
            {
                foreach (string d in wf.Dependencies)
                {
                    if (!String.IsNullOrWhiteSpace(d) && seenDeps.Add(d.Trim())) mergedDeps.Add(d.Trim());
                }
            }
            wf.Dependencies = mergedDeps;

            if (enforceDependencies && mergedDeps.Count > 0)
            {
                var available = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
                if (availableDependencies != null)
                {
                    foreach (string a in availableDependencies)
                    {
                        if (!String.IsNullOrWhiteSpace(a)) available.Add(a.Trim());
                    }
                }

                var missing = new List<string>();
                foreach (string req in mergedDeps)
                {
                    if (!available.Contains(req)) missing.Add(req);
                }

                if (missing.Count > 0)
                    throw new InvalidOperationException("Missing required package dependencies: " + String.Join(", ", missing.ToArray()));
            }

            return wf;
        }
    }
}
