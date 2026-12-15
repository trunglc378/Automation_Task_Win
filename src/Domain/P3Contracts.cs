using System;
using System.Collections.Generic;

namespace Automation.Domain
{
    public enum AiStrategy { KnowledgeOnly, AiFirst, AiVerify }
    public enum SubmitMode { Suggest, Manual, Auto }
    public enum AnswerResolutionState { Resolved, ConflictHold, MissingSourceHold, BlockedPolicy }
    public enum PlanStepStatus { Ready, BlockedOffline }

    public sealed class AiProviderSpec
    {
        public string ProviderId { get; set; }
        public bool IsFreeTier { get; set; }
        public decimal? EstimatedCostPerCall { get; set; }
    }

    public sealed class AiPlanStep
    {
        public string Key { get; set; }
        public string Description { get; set; }
        public bool HasExternalEffect { get; set; }
        public bool RequiresUserApproval { get; set; }
        public bool RequiresOnlineApi { get; set; }
        public PlanStepStatus Status { get; set; }
        public string StatusMessage { get; set; }
    }

    public sealed class AiPlan
    {
        public string PlanId { get; set; }
        public bool ApprovedByUser { get; set; }
        public List<string> RequiredDependencies { get; set; }
        public List<AiPlanStep> Steps { get; set; }

        public AiPlan()
        {
            RequiredDependencies = new List<string>();
            Steps = new List<AiPlanStep>();
        }
    }

    public sealed class AnswerResolution
    {
        public AnswerResolutionState State { get; set; }
        public string SelectedAnswerText { get; set; }
        public string Reason { get; set; }
        public bool AiCalled { get; set; }
    }
}
