using System;
using System.Collections.Generic;

namespace Automation.Domain
{
    public enum AiApiFormat
    {
        Auto,
        Gemini,
        OpenAiCompatible,
        LegacyPrompt
    }

    public enum StudyQuestionKind
    {
        SingleChoice,
        MultipleChoice,
        TrueFalse,
        ShortText,
        Essay
    }

    public sealed class StudyOption
    {
        public string Label { get; set; }
        public string Text { get; set; }
        public string SelectorHint { get; set; }
    }

    public sealed class StudyQuestionItem
    {
        public string QuestionId { get; set; }
        public string QuestionText { get; set; }
        public StudyQuestionKind Kind { get; set; }
        public List<StudyOption> Options { get; set; }
        public string FieldSelector { get; set; }

        public StudyQuestionItem()
        {
            Options = new List<StudyOption>();
        }
    }

    public sealed class StudyCapturePayload
    {
        public string SourceKind { get; set; }
        public string PlatformId { get; set; }
        public string PageTitle { get; set; }
        public string PageUrl { get; set; }
        public string RawText { get; set; }
        public byte[] ImagePngBytes { get; set; }
        public List<StudyQuestionItem> Questions { get; set; }

        public StudyCapturePayload()
        {
            Questions = new List<StudyQuestionItem>();
        }
    }

    public sealed class StudySolvedItem
    {
        public string QuestionId { get; set; }
        public string QuestionText { get; set; }
        public List<string> SelectedAnswers { get; set; }
        public string Explanation { get; set; }
        public double Confidence { get; set; }
        public string Source { get; set; }
        public AnswerResolutionState ResolutionState { get; set; }
        public string StatusNote { get; set; }

        public StudySolvedItem()
        {
            SelectedAnswers = new List<string>();
        }

        public string PrimaryAnswerText
        {
            get
            {
                if (SelectedAnswers == null || SelectedAnswers.Count == 0) return "";
                return String.Join("; ", SelectedAnswers.ToArray());
            }
        }
    }

    public sealed class StudySolveResult
    {
        public string PlatformId { get; set; }
        public string PageUrl { get; set; }
        public SubmitMode RequestedMode { get; set; }
        public bool CanAutoSubmit { get; set; }
        public string GuardMessage { get; set; }
        public bool AiCalled { get; set; }
        public string RawAiResponse { get; set; }
        public List<StudySolvedItem> Items { get; set; }

        public StudySolveResult()
        {
            Items = new List<StudySolvedItem>();
        }
    }

    public sealed class StudyFillCommand
    {
        public string CommandId { get; set; }
        public string PlatformId { get; set; }
        public string PageUrl { get; set; }
        public SubmitMode Mode { get; set; }
        public bool AllowSubmit { get; set; }
        public List<StudySolvedItem> Items { get; set; }

        public StudyFillCommand()
        {
            Items = new List<StudySolvedItem>();
        }
    }

    public sealed class StudyFillReport
    {
        public string CommandId { get; set; }
        public int FilledCount { get; set; }
        public int TotalCount { get; set; }
        public bool Submitted { get; set; }
        public string BlockedReason { get; set; }
        public List<string> Details { get; set; }

        public StudyFillReport()
        {
            Details = new List<string>();
        }
    }
}
