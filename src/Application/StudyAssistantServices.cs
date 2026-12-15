using System;
using System.Collections.Generic;
using Automation.Domain;

namespace Automation.Application
{
    /// <summary>
    /// M10 (FR-29): Resolves answers using KnowledgeOnly, AiFirst, or AiVerify.
    /// Compares normalized content rather than option position. KnowledgeOnly never calls AI.
    /// </summary>
    public sealed class AnswerResolver
    {
        private readonly KnowledgeStore knowledgeStore;

        public AnswerResolver(KnowledgeStore knowledgeStore)
        {
            if (knowledgeStore == null) throw new ArgumentNullException("knowledgeStore");
            this.knowledgeStore = knowledgeStore;
        }

        public AnswerResolution Resolve(string questionKey, AiStrategy strategy, Func<string> aiAnswerProvider)
        {
            bool hasConflict = knowledgeStore.HasVerifiedConflict(questionKey);
            KnowledgeEntry kb = knowledgeStore.GetLatestVerified(questionKey);

            if (strategy == AiStrategy.KnowledgeOnly)
            {
                if (hasConflict)
                    return new AnswerResolution { State = AnswerResolutionState.ConflictHold, Reason = "Conflicting verified knowledge entries.", AiCalled = false };
                if (kb == null)
                    return new AnswerResolution { State = AnswerResolutionState.MissingSourceHold, Reason = "No verified knowledge entry.", AiCalled = false };
                return new AnswerResolution { State = AnswerResolutionState.Resolved, SelectedAnswerText = kb.Answer, Reason = "Matched verified knowledge.", AiCalled = false };
            }

            string aiAnswer = aiAnswerProvider != null ? aiAnswerProvider() : null;
            if (strategy == AiStrategy.AiFirst)
            {
                if (String.IsNullOrWhiteSpace(aiAnswer))
                {
                    if (hasConflict)
                        return new AnswerResolution { State = AnswerResolutionState.ConflictHold, Reason = "AI returned empty and KnowledgeStore has conflicting verified entries.", AiCalled = true };
                    if (kb != null)
                        return new AnswerResolution { State = AnswerResolutionState.Resolved, SelectedAnswerText = kb.Answer, Reason = "AI returned empty; fallback to verified knowledge.", AiCalled = true };
                    return new AnswerResolution { State = AnswerResolutionState.MissingSourceHold, Reason = "AI returned empty and no verified knowledge entry.", AiCalled = true };
                }
                return new AnswerResolution { State = AnswerResolutionState.Resolved, SelectedAnswerText = aiAnswer.Trim(), Reason = "AI First.", AiCalled = true };
            }

            // AiVerify: both KB and AI must agree on normalized content; otherwise hold for user review.
            if (hasConflict)
                return new AnswerResolution { State = AnswerResolutionState.ConflictHold, Reason = "Conflicting verified knowledge entries.", AiCalled = true };

            if (kb == null || String.IsNullOrWhiteSpace(aiAnswer))
                return new AnswerResolution { State = AnswerResolutionState.MissingSourceHold, Reason = "Missing KB or AI answer for verification.", AiCalled = true };

            if (Normalize(kb.Answer) != Normalize(aiAnswer))
                return new AnswerResolution { State = AnswerResolutionState.ConflictHold, Reason = "Conflict between KnowledgeStore and AI.", AiCalled = true };

            return new AnswerResolution { State = AnswerResolutionState.Resolved, SelectedAnswerText = kb.Answer, Reason = "Verified by both KB and AI.", AiCalled = true };
        }

        private static string Normalize(string text)
        {
            return (text ?? "").Trim().ToLowerInvariant();
        }
    }

    /// <summary>
    /// M10/M03 (FR-30): Controls whether an answer can be submitted on an allowed platform.
    /// </summary>
    public sealed class SubmissionGuard
    {
        private readonly HashSet<string> allowedPlatforms;

        public SubmissionGuard(IEnumerable<string> allowedPlatforms)
        {
            this.allowedPlatforms = new HashSet<string>(allowedPlatforms ?? new string[0], StringComparer.OrdinalIgnoreCase);
        }

        public bool CanAutoSubmit(string platformId, SubmitMode mode, AnswerResolution resolution)
        {
            if (String.IsNullOrWhiteSpace(platformId) || !allowedPlatforms.Contains(platformId))
                return false;
            if (mode != SubmitMode.Auto)
                return false;
            if (resolution == null || resolution.State != AnswerResolutionState.Resolved)
                return false;
            return !String.IsNullOrWhiteSpace(resolution.SelectedAnswerText);
        }
    }
}
