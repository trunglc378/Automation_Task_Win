using System;
using System.Threading;
using System.Threading.Tasks;
using Automation.Application;
using Automation.Domain;

static class P3Checks
{
    public static void Run(Action<bool, string> check)
    {
        // M08 ProviderRouter: budget 0 blocks paid/unknown-price providers
        var policy = new OnlinePolicy();
        policy.SetModeAsync(OnlineMode.Online, CancellationToken.None).GetAwaiter().GetResult();
        var scope = new MachineScope { Allowed = true, AllowProposal = true, AllowedData = new[] { DataClass.Text } };
        var routerFree = new ProviderRouter(policy, 0m);

        bool blockedPaid = false;
        try
        {
            routerFree.InvokeAsync(new AiProviderSpec { ProviderId = "paid", IsFreeTier = false, EstimatedCostPerCall = 0.01m },
                scope, new[] { DataClass.Text }, t => Task.FromResult("ok"), CancellationToken.None).GetAwaiter().GetResult();
        }
        catch (InvalidOperationException) { blockedPaid = true; }
        check(blockedPaid, "P3 ProviderRouter blocks paid provider when budget is 0");

        bool blockedUnknown = false;
        try
        {
            routerFree.InvokeAsync(new AiProviderSpec { ProviderId = "unknown", IsFreeTier = true, EstimatedCostPerCall = null },
                scope, new[] { DataClass.Text }, t => Task.FromResult("ok"), CancellationToken.None).GetAwaiter().GetResult();
        }
        catch (InvalidOperationException) { blockedUnknown = true; }
        check(blockedUnknown, "P3 ProviderRouter blocks unknown-price provider when budget is 0");

        string freeRes = routerFree.InvokeAsync(new AiProviderSpec { ProviderId = "free", IsFreeTier = true, EstimatedCostPerCall = 0m },
            scope, new[] { DataClass.Text }, t => Task.FromResult("de-xuat"), CancellationToken.None).GetAwaiter().GetResult();
        check(freeRes == "de-xuat" && routerFree.Spent == 0m, "P3 ProviderRouter allows verified free provider");

        // M09 PlanValidator: requires user approval & dependencies
        var validator = new PlanValidator();
        var plan = new AiPlan { PlanId = "p1", ApprovedByUser = false };
        plan.Steps.Add(new AiPlanStep { Key = "s1", HasExternalEffect = true });
        check(!validator.Validate(plan, new[] { "win32" }).IsValid, "P3 PlanValidator blocks unapproved AI plan");
        plan.ApprovedByUser = true;
        check(validator.Validate(plan, new[] { "win32" }).IsValid, "P3 PlanValidator accepts approved valid plan");

        // M10 AnswerResolver & SubmissionGuard
        var kb = new KnowledgeStore();
        kb.AddOrUpdate(new KnowledgeEntry { QuestionKey = "Q-ND30", SourceRef = "ND30", Revision = 1, Answer = "Nghị định 30/2020/NĐ-CP", Verified = true });
        var resolver = new AnswerResolver(kb);

        int aiCalls = 0;
        AnswerResolution rKb = resolver.Resolve("Q-ND30", AiStrategy.KnowledgeOnly, delegate { aiCalls++; return "AI"; });
        check(rKb.State == AnswerResolutionState.Resolved && aiCalls == 0, "P3 KnowledgeOnly never calls AI");

        AnswerResolution rConflict = resolver.Resolve("Q-ND30", AiStrategy.AiVerify, delegate { aiCalls++; return "Đáp án khác"; });
        check(rConflict.State == AnswerResolutionState.ConflictHold && aiCalls == 1, "P3 AiVerify holds on conflict");

        AnswerResolution rMatch = resolver.Resolve("Q-ND30", AiStrategy.AiVerify, delegate { aiCalls++; return "  nghị định 30/2020/nđ-cp "; });
        check(rMatch.State == AnswerResolutionState.Resolved, "P3 AiVerify matches normalized content");

        var guard = new SubmissionGuard(new[] { "internal-lms" });
        check(guard.CanAutoSubmit("internal-lms", SubmitMode.Auto, rMatch), "P3 SubmissionGuard allows auto-submit on allowed platform");
        check(!guard.CanAutoSubmit("blocked-site", SubmitMode.Auto, rMatch), "P3 SubmissionGuard blocks unlisted platform");
        check(!guard.CanAutoSubmit("internal-lms", SubmitMode.Auto, rConflict), "P3 SubmissionGuard blocks auto-submit on conflict");
    }
}
