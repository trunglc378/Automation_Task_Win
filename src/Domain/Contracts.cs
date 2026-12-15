using System;
using System.Collections.Generic;

namespace Automation.Domain
{
    public enum RunMode { SingleStep, Continuous }
    public enum RunState { Ready, Running, Paused, Review, Completed, Failed, Cancelled, Stopped }
    public enum RecordState { Pending, InFlight, Unknown, Confirmed, Failed }
    public enum OutcomeKind { NotDispatched, Confirmed, Failed, Unknown }
    public enum EvidenceKind { Unknown, Saved, NotSaved }
    public enum OnlineMode { Offline, Online }
    public enum Operation { Connector, Propose, Execute }
    public enum DataClass { Text, Document, Screenshot }
    public enum FieldState { Review, Valid, Corrected }

    public sealed class RunSpec
    {
        public string RunId { get; set; }
        public string PathRef { get; set; }
        public string VersionHash { get; set; }
        public DependencySet Dependencies { get; set; }
        public IReadOnlyList<RecordInput> Records { get; set; }
    }

    public sealed class RecordInput
    {
        public string RecordId { get; set; }
        public string RecordKey { get; set; }
        public IReadOnlyDictionary<string, string> Variables { get; set; }
    }

    public sealed class RunSnapshot
    {
        public string RunId { get; set; }
        public long Sequence { get; set; }
        public RunState State { get; set; }
        public int RecordIndex { get; set; }
        public int StepIndex { get; set; }
        public int Confirmed { get; set; }
        public int Failed { get; set; }
        public int Unknown { get; set; }
        public bool Online { get; set; }
        public string Message { get; set; }
    }

    public sealed class StepContext
    {
        public string RunId { get; set; }
        public string RecordId { get; set; }
        public string RecordKey { get; set; }
        public string StepKey { get; set; }
        public RecordState RecordState { get; set; }
        public bool FinalStep { get; set; }
        public bool Online { get; set; }
        public IReadOnlyDictionary<string, string> Variables { get; set; }
    }

    public sealed class Step
    {
        public string Key { get; set; }
        public string ValueTemplate { get; set; }
        public bool HasExternalEffect { get; set; }
        public TargetSpec Target { get; set; }
        public bool? Enabled { get; set; }
        public int RetryLimit { get; set; }
    }

    public sealed class BoundStep
    {
        public Step Step { get; set; }
        public string Value { get; set; }
    }

    public sealed class WorkflowDefinition
    {
        public IReadOnlyList<Step> Steps { get; set; }
    }

    public sealed class DependencySet
    {
        public IReadOnlyList<string> Names { get; set; }
    }

    public sealed class ValidationResult
    {
        public bool IsValid { get; set; }
        public string Message { get; set; }
    }

    public sealed class TargetSpec
    {
        public string Application { get; set; }
        public string Selector { get; set; }
    }

    public sealed class WindowRef
    {
        public IntPtr Handle { get; set; }
        public int ProcessId { get; set; }
    }

    public sealed class VerifiedTarget
    {
        public WindowRef Window { get; set; }
        public string RecordKey { get; set; }
        public string StepKey { get; set; }
    }

    public sealed class Evidence
    {
        public EvidenceKind Kind { get; set; }
        public string Reference { get; set; }
    }

    public sealed class StepOutcome
    {
        public OutcomeKind Kind { get; set; }
        public Evidence Evidence { get; set; }
        public string Message { get; set; }

        public static StepOutcome Of(OutcomeKind kind, string message = null, Evidence evidence = null)
        {
            return new StepOutcome { Kind = kind, Message = message, Evidence = evidence };
        }
    }
}

