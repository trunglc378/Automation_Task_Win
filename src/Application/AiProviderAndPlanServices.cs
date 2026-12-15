using System;
using System.Collections.Generic;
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
    }
}
