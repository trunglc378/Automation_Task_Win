using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using Automation.Application.Ports;
using Automation.Domain;

namespace Automation.Infrastructure
{
    /// <summary>
    /// Kết quả thực thi tách tiến trình từ OpenRPA.exe.
    /// </summary>
    public sealed class OpenRpaCliResult
    {
        public int ExitCode { get; set; }
        public string StandardOutput { get; set; }
        public string StandardError { get; set; }
        public bool TimedOut { get; set; }
    }

    /// <summary>
    /// M03 (TD-01): Adapter gọi OpenRPA.exe tách tiến trình (out-of-process) qua CLI.
    /// Không nhúng thư viện OpenRPA trực tiếp vào tiến trình SATW; báo lỗi tiếng Việt rõ ràng nếu thiếu binary.
    /// </summary>
    public sealed class OpenRpaCliAdapter : IWorkflowAdapter
    {
        public const int DefaultTimeoutMs = 60000;

        private readonly string configuredExecutablePath;
        private readonly int timeoutMs;

        public OpenRpaCliAdapter(string openRpaExePath = null, int timeoutMs = DefaultTimeoutMs)
        {
            if (timeoutMs <= 0)
                throw new ArgumentOutOfRangeException("timeoutMs", "Thời gian chờ thực thi OpenRPA phải lớn hơn 0 ms.");

            this.configuredExecutablePath = String.IsNullOrWhiteSpace(openRpaExePath) ? null : openRpaExePath.Trim();
            this.timeoutMs = timeoutMs;
        }

        public string ResolveExecutablePath()
        {
            if (!String.IsNullOrEmpty(configuredExecutablePath))
            {
                string explicitPath = Path.GetFullPath(configuredExecutablePath);
                if (!File.Exists(explicitPath))
                {
                    throw new FileNotFoundException(
                        "Không tìm thấy tệp thực thi OpenRPA.exe tại đường dẫn đã cấu hình: " + explicitPath,
                        explicitPath);
                }
                return explicitPath;
            }

            string envPath = Environment.GetEnvironmentVariable("OPENRPA_EXE");
            if (String.IsNullOrWhiteSpace(envPath))
                envPath = Environment.GetEnvironmentVariable("OPENRPA_PATH");
            if (!String.IsNullOrWhiteSpace(envPath))
            {
                string trimmed = envPath.Trim().Trim('"');
                if (File.Exists(trimmed)) return Path.GetFullPath(trimmed);
                string combined = Path.Combine(trimmed, "OpenRPA.exe");
                if (File.Exists(combined)) return Path.GetFullPath(combined);
            }

            var candidates = new List<string>();
            string baseDir = AppDomain.CurrentDomain.BaseDirectory;
            if (!String.IsNullOrEmpty(baseDir))
            {
                candidates.Add(Path.Combine(baseDir, "OpenRPA.exe"));
                candidates.Add(Path.Combine(baseDir, "tools", "openrpa", "OpenRPA.exe"));
            }

            string programFiles = Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles);
            if (!String.IsNullOrEmpty(programFiles))
                candidates.Add(Path.Combine(programFiles, "OpenRPA", "OpenRPA.exe"));

            string localAppData = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
            if (!String.IsNullOrEmpty(localAppData))
                candidates.Add(Path.Combine(localAppData, "Programs", "OpenRPA", "OpenRPA.exe"));

            for (int i = 0; i < candidates.Count; i++)
            {
                if (File.Exists(candidates[i]))
                    return Path.GetFullPath(candidates[i]);
            }

            string pathEnv = Environment.GetEnvironmentVariable("PATH");
            if (!String.IsNullOrEmpty(pathEnv))
            {
                string[] dirs = pathEnv.Split(Path.PathSeparator);
                for (int i = 0; i < dirs.Length; i++)
                {
                    string dir = dirs[i] != null ? dirs[i].Trim().Trim('"') : "";
                    if (String.IsNullOrEmpty(dir)) continue;
                    string candidate = Path.Combine(dir, "OpenRPA.exe");
                    if (File.Exists(candidate))
                        return Path.GetFullPath(candidate);
                }
            }

            throw new FileNotFoundException(
                "Không tìm thấy tệp thực thi OpenRPA.exe cục bộ. Vui lòng cài đặt OpenRPA hoặc cấu hình biến môi trường OPENRPA_EXE.",
                "OpenRPA.exe");
        }

        public Task<OpenRpaCliResult> RunWorkflowAsync(
            string workflowPathOrId,
            IDictionary<string, string> arguments,
            CancellationToken ct)
        {
            if (String.IsNullOrWhiteSpace(workflowPathOrId))
                throw new ArgumentException("Đường dẫn hoặc mã quy trình OpenRPA không được để trống.", "workflowPathOrId");

            ct.ThrowIfCancellationRequested();
            string exePath = ResolveExecutablePath();
            string cliArgs = BuildArguments(workflowPathOrId.Trim(), arguments);

            return Task.Run<OpenRpaCliResult>(delegate
            {
                ct.ThrowIfCancellationRequested();
                return ExecuteProcess(exePath, cliArgs, ct);
            }, ct);
        }

        public Task<WorkflowDefinition> LoadAsync(string pathRef, string versionHash, CancellationToken ct)
        {
            if (String.IsNullOrWhiteSpace(pathRef))
                throw new ArgumentException("Đường dẫn quy trình OpenRPA không được để trống.", "pathRef");

            ct.ThrowIfCancellationRequested();
            string fullPath = Path.GetFullPath(pathRef);
            if (!File.Exists(fullPath))
            {
                throw new FileNotFoundException(
                    "Không tìm thấy tệp quy trình OpenRPA tại: " + fullPath,
                    fullPath);
            }

            var definition = new WorkflowDefinition
            {
                Steps = new List<Step>
                {
                    new Step
                    {
                        Key = "openrpa-run",
                        ValueTemplate = fullPath,
                        HasExternalEffect = true,
                        Target = new TargetSpec
                        {
                            Application = "OpenRPA",
                            Selector = Path.GetFileName(fullPath)
                        }
                    }
                }
            };

            return Task.FromResult(definition);
        }

        public Task<ValidationResult> ValidateAsync(WorkflowDefinition definition, DependencySet dependencies, CancellationToken ct)
        {
            ct.ThrowIfCancellationRequested();
            if (definition == null || definition.Steps == null || definition.Steps.Count == 0)
            {
                return Task.FromResult(new ValidationResult
                {
                    IsValid = false,
                    Message = "Quy trình OpenRPA không có bước thực thi hợp lệ."
                });
            }

            try
            {
                ResolveExecutablePath();
                return Task.FromResult(new ValidationResult
                {
                    IsValid = true,
                    Message = "Sẵn sàng thực thi OpenRPA.exe tách tiến trình."
                });
            }
            catch (FileNotFoundException ex)
            {
                return Task.FromResult(new ValidationResult
                {
                    IsValid = false,
                    Message = ex.Message
                });
            }
        }

        public async Task<StepOutcome> ExecuteAsync(BoundStep boundStep, VerifiedTarget verifiedTarget, CancellationToken ct)
        {
            if (boundStep == null || boundStep.Step == null)
                throw new ArgumentNullException("boundStep");

            string workflowRef = !String.IsNullOrWhiteSpace(boundStep.Value)
                ? boundStep.Value
                : boundStep.Step.ValueTemplate;

            var args = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            if (verifiedTarget != null && !String.IsNullOrWhiteSpace(verifiedTarget.RecordKey))
                args["recordKey"] = verifiedTarget.RecordKey;
            if (verifiedTarget != null && !String.IsNullOrWhiteSpace(verifiedTarget.StepKey))
                args["stepKey"] = verifiedTarget.StepKey;

            OpenRpaCliResult result = await RunWorkflowAsync(workflowRef, args, ct).ConfigureAwait(false);
            if (result.TimedOut)
            {
                return StepOutcome.Of(
                    OutcomeKind.Unknown,
                    "Tiến trình OpenRPA.exe vượt quá thời gian chờ (" + timeoutMs + " ms).");
            }

            if (result.ExitCode == 0)
            {
                return StepOutcome.Of(
                    OutcomeKind.Confirmed,
                    String.IsNullOrWhiteSpace(result.StandardOutput) ? "OpenRPA thực thi thành công." : result.StandardOutput.Trim(),
                    new Evidence { Kind = EvidenceKind.Saved, Reference = workflowRef });
            }

            string err = String.IsNullOrWhiteSpace(result.StandardError)
                ? "OpenRPA.exe trả về mã lỗi " + result.ExitCode + "."
                : result.StandardError.Trim();
            return StepOutcome.Of(OutcomeKind.Failed, err);
        }

        private OpenRpaCliResult ExecuteProcess(string exePath, string arguments, CancellationToken ct)
        {
            var startInfo = new ProcessStartInfo
            {
                FileName = exePath,
                Arguments = arguments,
                UseShellExecute = false,
                RedirectStandardOutput = true,
                RedirectStandardError = true,
                CreateNoWindow = true,
                StandardOutputEncoding = Encoding.UTF8,
                StandardErrorEncoding = Encoding.UTF8
            };

            using (var process = new Process { StartInfo = startInfo })
            {
                try
                {
                    if (!process.Start())
                        throw new InvalidOperationException("Không thể khởi chạy tiến trình OpenRPA.exe.");
                }
                catch (System.ComponentModel.Win32Exception ex)
                {
                    throw new InvalidOperationException("Không thể khởi chạy OpenRPA.exe: " + ex.Message, ex);
                }

                Task<string> stdoutTask = process.StandardOutput.ReadToEndAsync();
                Task<string> stderrTask = process.StandardError.ReadToEndAsync();

                var stopwatch = Stopwatch.StartNew();
                while (!process.HasExited)
                {
                    if (ct.IsCancellationRequested)
                    {
                        TryKill(process);
                        ct.ThrowIfCancellationRequested();
                    }

                    if (stopwatch.ElapsedMilliseconds >= timeoutMs)
                    {
                        TryKill(process);
                        return new OpenRpaCliResult
                        {
                            ExitCode = -1,
                            StandardOutput = "",
                            StandardError = "Quá thời gian chờ thực thi OpenRPA.exe.",
                            TimedOut = true
                        };
                    }

                    process.WaitForExit(50);
                }

                return new OpenRpaCliResult
                {
                    ExitCode = process.ExitCode,
                    StandardOutput = stdoutTask.GetAwaiter().GetResult() ?? "",
                    StandardError = stderrTask.GetAwaiter().GetResult() ?? "",
                    TimedOut = false
                };
            }
        }

        private static string BuildArguments(string workflowPathOrId, IDictionary<string, string> arguments)
        {
            var sb = new StringBuilder();
            if (File.Exists(workflowPathOrId) ||
                workflowPathOrId.IndexOf('\\') >= 0 ||
                workflowPathOrId.IndexOf('/') >= 0 ||
                workflowPathOrId.EndsWith(".xaml", StringComparison.OrdinalIgnoreCase))
            {
                sb.Append("-file \"");
                sb.Append(workflowPathOrId.Replace("\"", "\\\""));
                sb.Append("\"");
            }
            else
            {
                sb.Append("-workflowid \"");
                sb.Append(workflowPathOrId.Replace("\"", "\\\""));
                sb.Append("\"");
            }

            if (arguments != null)
            {
                foreach (KeyValuePair<string, string> kv in arguments)
                {
                    if (String.IsNullOrWhiteSpace(kv.Key)) continue;
                    sb.Append(" -");
                    sb.Append(kv.Key.Trim());
                    sb.Append(" \"");
                    sb.Append((kv.Value ?? "").Replace("\"", "\\\""));
                    sb.Append("\"");
                }
            }

            return sb.ToString();
        }

        private static void TryKill(Process process)
        {
            try
            {
                if (!process.HasExited)
                    process.Kill();
            }
            catch (InvalidOperationException)
            {
            }
            catch (System.ComponentModel.Win32Exception)
            {
            }
        }
    }
}
