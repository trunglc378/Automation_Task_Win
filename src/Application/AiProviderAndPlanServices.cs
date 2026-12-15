using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using Automation.Application.Ports;
using Automation.Domain;

namespace Automation.Application
{
    /// <summary>
    /// M08 (FR-19, FR-26, FR-27): Routes AI calls with strict OnlinePolicy, budget (default 0) and pricing guards.
    /// Unknown pricing is blocked in free mode (budget == 0).
    /// </summary>
    public sealed class ProviderRouter
    {
        private readonly IOnlinePolicy onlinePolicy;
        private readonly decimal budgetLimit;
        private decimal spent;

        public ProviderRouter(IOnlinePolicy onlinePolicy, decimal budgetLimit)
        {
            if (onlinePolicy == null) throw new ArgumentNullException("onlinePolicy");
            if (budgetLimit < 0m) throw new ArgumentOutOfRangeException("budgetLimit");
            this.onlinePolicy = onlinePolicy;
            this.budgetLimit = budgetLimit;
        }

        public decimal Spent { get { return spent; } }

        public Task<string> InvokeAsync(
            AiProviderSpec provider,
            MachineScope scope,
            DataClass[] dataClasses,
            Func<CancellationToken, Task<string>> call,
            CancellationToken ct)
        {
            if (provider == null) throw new ArgumentNullException("provider");
            if (call == null) throw new ArgumentNullException("call");

            if (budgetLimit == 0m)
            {
                if (!provider.IsFreeTier || !provider.EstimatedCostPerCall.HasValue || provider.EstimatedCostPerCall.Value > 0m)
                    throw new InvalidOperationException("Paid or unknown-price provider blocked when budget is 0.");
            }
            else
            {
                if (!provider.EstimatedCostPerCall.HasValue)
                    throw new InvalidOperationException("Provider with unknown pricing is blocked.");
                if (spent + provider.EstimatedCostPerCall.Value > budgetLimit)
                    throw new InvalidOperationException("AI API budget limit exceeded.");
            }

            PolicyGrant grant = onlinePolicy.Evaluate(Operation.Propose, dataClasses, scope);
            if (!grant.Allowed)
                throw new InvalidOperationException("OnlinePolicy denied AI request.");

            return onlinePolicy.DispatchAsync(grant, async delegate(CancellationToken token)
            {
                string result = await call(token);
                if (provider.EstimatedCostPerCall.HasValue)
                    spent += provider.EstimatedCostPerCall.Value;
                return result;
            }, ct);
        }
    }

    /// <summary>
    /// M09 (FR-20, FR-28): Validates AI-generated plans before handing off to M03.
    /// AI can never self-grant execution permission.
    /// </summary>
    public sealed class PlanValidator
    {
        public ValidationResult Validate(AiPlan plan, ICollection<string> availableDependencies)
        {
            if (plan == null || plan.Steps == null || plan.Steps.Count == 0)
                return new ValidationResult { IsValid = false, Message = "Plan has no steps." };

            if (!plan.ApprovedByUser)
                return new ValidationResult { IsValid = false, Message = "User approval is required before execution." };

            if (plan.RequiredDependencies != null)
            {
                foreach (string dep in plan.RequiredDependencies)
                {
                    if (availableDependencies == null || !availableDependencies.Contains(dep))
                        return new ValidationResult { IsValid = false, Message = "Missing dependency: " + dep };
                }
            }

            for (int i = 0; i < plan.Steps.Count - 1; i++)
            {
                if (plan.Steps[i].HasExternalEffect)
                    return new ValidationResult { IsValid = false, Message = "Non-final external write step is not allowed." };
            }

            return new ValidationResult { IsValid = true, Message = "Valid" };
        }

        /// <summary>
        /// FR-28 / IT-V2-011 / TC-37: Re-evaluates plan steps for the current OnlineMode,
        /// marking online-API steps as BlockedOffline with a clear Vietnamese message when Offline.
        /// </summary>
        public ValidationResult ValidateForMode(AiPlan plan, ICollection<string> availableDependencies, OnlineMode currentMode)
        {
            ValidationResult baseResult = Validate(plan, availableDependencies);
            if (!baseResult.IsValid) return baseResult;

            var blockedSteps = new List<string>();
            for (int i = 0; i < plan.Steps.Count; i++)
            {
                AiPlanStep step = plan.Steps[i];
                if (currentMode == OnlineMode.Offline && step.RequiresOnlineApi)
                {
                    step.Status = PlanStepStatus.BlockedOffline;
                    step.StatusMessage = "Bị chặn ở chế độ Ngoại tuyến (Offline): bước '" + (step.Key ?? "") + "' yêu cầu gọi API trực tuyến.";
                    blockedSteps.Add(step.Key ?? ("step-" + (i + 1)));
                }
                else
                {
                    step.Status = PlanStepStatus.Ready;
                    step.StatusMessage = "Sẵn sàng.";
                }
            }

            if (blockedSteps.Count > 0)
            {
                return new ValidationResult
                {
                    IsValid = false,
                    Message = "Kế hoạch có bước yêu cầu API trực tuyến đang bị chặn ở chế độ Ngoại tuyến (Offline): " +
                        String.Join(", ", blockedSteps.ToArray())
                };
            }

            return new ValidationResult { IsValid = true, Message = "Hợp lệ." };
        }
    }

    /// <summary>
    /// M09 (FR-28, IT-V2-011, TC-37): Persists, reloads, and re-evaluates AI plans against OnlineMode.
    /// </summary>
    public sealed class AiPlanService
    {
        public string Serialize(AiPlan plan)
        {
            if (plan == null) throw new ArgumentNullException("plan");

            var sb = new StringBuilder();
            sb.AppendLine("SATW_AIPLAN_V2");
            sb.AppendLine("PLAN_ID=" + Escape(plan.PlanId ?? ""));
            sb.AppendLine("APPROVED=" + (plan.ApprovedByUser ? "1" : "0"));

            if (plan.RequiredDependencies != null && plan.RequiredDependencies.Count > 0)
            {
                var deps = new List<string>();
                foreach (string d in plan.RequiredDependencies)
                {
                    if (!String.IsNullOrWhiteSpace(d)) deps.Add(Escape(d.Trim()));
                }
                if (deps.Count > 0)
                    sb.AppendLine("DEPS=" + String.Join(",", deps.ToArray()));
            }

            if (plan.Steps != null)
            {
                foreach (AiPlanStep s in plan.Steps)
                {
                    if (s == null) continue;
                    sb.AppendLine("STEP=" + Escape(s.Key ?? "") + "|" +
                                  Escape(s.Description ?? "") + "|" +
                                  (s.HasExternalEffect ? "1" : "0") + "|" +
                                  (s.RequiresUserApproval ? "1" : "0") + "|" +
                                  (s.RequiresOnlineApi ? "1" : "0") + "|" +
                                  s.Status.ToString() + "|" +
                                  Escape(s.StatusMessage ?? ""));
                }
            }

            return sb.ToString();
        }

        public AiPlan Deserialize(string serialized)
        {
            var plan = new AiPlan();
            using (var reader = new StringReader(serialized ?? ""))
            {
                string line;
                while ((line = reader.ReadLine()) != null)
                {
                    if (line.StartsWith("PLAN_ID=", StringComparison.Ordinal))
                    {
                        plan.PlanId = Unescape(line.Substring(8));
                    }
                    else if (line.StartsWith("APPROVED=", StringComparison.Ordinal))
                    {
                        plan.ApprovedByUser = line.Substring(9).Trim() == "1";
                    }
                    else if (line.StartsWith("DEPS=", StringComparison.Ordinal))
                    {
                        string raw = line.Substring(5);
                        if (!String.IsNullOrWhiteSpace(raw))
                        {
                            foreach (string part in raw.Split(','))
                            {
                                string cleaned = Unescape(part).Trim();
                                if (!String.IsNullOrEmpty(cleaned)) plan.RequiredDependencies.Add(cleaned);
                            }
                        }
                    }
                    else if (line.StartsWith("STEP=", StringComparison.Ordinal))
                    {
                        string[] parts = line.Substring(5).Split('|');
                        if (parts.Length >= 5)
                        {
                            PlanStepStatus status = PlanStepStatus.Ready;
                            if (parts.Length >= 6)
                            {
                                PlanStepStatus parsedStatus;
                                if (Enum.TryParse<PlanStepStatus>(parts[5], true, out parsedStatus))
                                    status = parsedStatus;
                            }

                            plan.Steps.Add(new AiPlanStep
                            {
                                Key = Unescape(parts[0]),
                                Description = Unescape(parts[1]),
                                HasExternalEffect = parts[2] == "1",
                                RequiresUserApproval = parts[3] == "1",
                                RequiresOnlineApi = parts[4] == "1",
                                Status = status,
                                StatusMessage = parts.Length >= 7 ? Unescape(parts[6]) : null
                            });
                        }
                    }
                }
            }
            return plan;
        }

        public void SavePlan(AiPlan plan, string filePath)
        {
            if (plan == null) throw new ArgumentNullException("plan");
            if (String.IsNullOrWhiteSpace(filePath)) throw new ArgumentException("File path is required.", "filePath");

            string fullPath = Path.GetFullPath(filePath);
            string dir = Path.GetDirectoryName(fullPath);
            if (!String.IsNullOrEmpty(dir)) Directory.CreateDirectory(dir);

            string content = Serialize(plan);
            string tempPath = fullPath + "." + Guid.NewGuid().ToString("N") + ".tmp";
            File.WriteAllText(tempPath, content, new UTF8Encoding(false));
            if (File.Exists(fullPath)) File.Delete(fullPath);
            File.Move(tempPath, fullPath);
        }

        public AiPlan LoadPlan(string filePath)
        {
            if (String.IsNullOrWhiteSpace(filePath) || !File.Exists(filePath))
                throw new FileNotFoundException("Plan file not found.", filePath);

            string content = File.ReadAllText(filePath, Encoding.UTF8);
            return Deserialize(content);
        }

        public AiPlan LoadPlan(string filePath, OnlineMode currentMode)
        {
            AiPlan plan = LoadPlan(filePath);
            return EvaluateForMode(plan, currentMode);
        }

        public AiPlan EvaluateForMode(AiPlan plan, OnlineMode currentMode)
        {
            if (plan == null) throw new ArgumentNullException("plan");
            if (plan.Steps == null) return plan;

            for (int i = 0; i < plan.Steps.Count; i++)
            {
                AiPlanStep step = plan.Steps[i];
                if (step == null) continue;

                if (currentMode == OnlineMode.Offline && step.RequiresOnlineApi)
                {
                    step.Status = PlanStepStatus.BlockedOffline;
                    step.StatusMessage = "Bị chặn ở chế độ Ngoại tuyến (Offline): bước '" + (step.Key ?? "") + "' yêu cầu gọi API trực tuyến.";
                }
                else
                {
                    step.Status = PlanStepStatus.Ready;
                    step.StatusMessage = "Sẵn sàng.";
                }
            }
            return plan;
        }

        private static string Escape(string s)
        {
            return (s ?? "").Replace("\\", "\\\\").Replace("\r", "\\r").Replace("\n", "\\n").Replace("|", "\\p");
        }

        private static string Unescape(string s)
        {
            return (s ?? "").Replace("\\p", "|").Replace("\\n", "\n").Replace("\\r", "\r").Replace("\\\\", "\\");
        }
    }
}
