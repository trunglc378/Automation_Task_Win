using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using Automation.Application.Ports;
using Automation.Domain;

namespace Automation.Application
{
    public enum TargetEvaluationStatus
    {
        Allowed,
        NotFound,
        AmbiguousTarget,
        FocusChanged
    }

    public sealed class TargetEvaluationResult
    {
        public TargetEvaluationStatus Status { get; set; }
        public bool DispatchAllowed { get; set; }
        public WindowRef ResolvedWindow { get; set; }
        public int CandidateCount { get; set; }
        public string Reason { get; set; }
    }

    public sealed class TargetGuard
    {
        private readonly ITargetProbe probe;

        public TargetGuard(ITargetProbe probe)
        {
            if (probe == null) throw new ArgumentNullException("probe");
            this.probe = probe;
        }

        public TargetEvaluationResult EvaluateCandidates(IReadOnlyList<WindowRef> candidates, WindowRef expectedFocusWindow = null)
        {
            if (candidates == null || candidates.Count == 0)
            {
                return new TargetEvaluationResult
                {
                    Status = TargetEvaluationStatus.NotFound,
                    DispatchAllowed = false,
                    ResolvedWindow = null,
                    CandidateCount = 0,
                    Reason = "Không tìm thấy cửa sổ đích phù hợp; chặn phát thao tác."
                };
            }

            if (candidates.Count > 1)
            {
                return new TargetEvaluationResult
                {
                    Status = TargetEvaluationStatus.AmbiguousTarget,
                    DispatchAllowed = false,
                    ResolvedWindow = null,
                    CandidateCount = candidates.Count,
                    Reason = "Phát hiện " + candidates.Count + " cửa sổ đích cùng khớp điều kiện (AmbiguousTarget); chặn phát thao tác."
                };
            }

            WindowRef matched = candidates[0];
            if (matched == null)
            {
                return new TargetEvaluationResult
                {
                    Status = TargetEvaluationStatus.NotFound,
                    DispatchAllowed = false,
                    ResolvedWindow = null,
                    CandidateCount = 0,
                    Reason = "Ứng viên cửa sổ đích không hợp lệ; chặn phát thao tác."
                };
            }

            if (expectedFocusWindow != null && !IsSameWindowHandle(expectedFocusWindow, matched))
            {
                return new TargetEvaluationResult
                {
                    Status = TargetEvaluationStatus.FocusChanged,
                    DispatchAllowed = false,
                    ResolvedWindow = null,
                    CandidateCount = 1,
                    Reason = "Focus đã chuyển sang cửa sổ khác handle hoặc khác tiến trình; chặn phát thao tác."
                };
            }

            return new TargetEvaluationResult
            {
                Status = TargetEvaluationStatus.Allowed,
                DispatchAllowed = true,
                ResolvedWindow = matched,
                CandidateCount = 1,
                Reason = "Đã xác thực duy nhất 1 cửa sổ đích."
            };
        }

        public bool IsSameWindowHandle(WindowRef expected, WindowRef actual)
        {
            return expected != null && actual != null &&
                expected.Handle == actual.Handle && expected.ProcessId == actual.ProcessId;
        }

        public async Task<TargetEvaluationResult> EvaluateAsync(
            TargetSpec targetSpec,
            TimeSpan timeout,
            CancellationToken ct,
            WindowRef expectedFocusWindow = null)
        {
            if (targetSpec == null) throw new ArgumentNullException("targetSpec");
            using (var deadline = CancellationTokenSource.CreateLinkedTokenSource(ct))
            {
                deadline.CancelAfter(timeout);
                try
                {
                    var candidates = await probe.FindAsync(targetSpec, deadline.Token).ConfigureAwait(false);
                    deadline.Token.ThrowIfCancellationRequested();
                    return EvaluateCandidates(candidates, expectedFocusWindow);
                }
                catch (OperationCanceledException)
                {
                    ct.ThrowIfCancellationRequested();
                    return new TargetEvaluationResult
                    {
                        Status = TargetEvaluationStatus.NotFound,
                        DispatchAllowed = false,
                        ResolvedWindow = null,
                        CandidateCount = 0,
                        Reason = "Hết thời gian tìm kiếm cửa sổ đích; chặn phát thao tác."
                    };
                }
            }
        }

        public async Task<WindowRef> ResolveAsync(TargetSpec targetSpec, TimeSpan timeout, CancellationToken ct)
        {
            if (targetSpec == null) throw new ArgumentNullException("targetSpec");
            using (var deadline = CancellationTokenSource.CreateLinkedTokenSource(ct))
            {
                deadline.CancelAfter(timeout);
                try
                {
                    var candidates = await probe.FindAsync(targetSpec, deadline.Token).ConfigureAwait(false);
                    deadline.Token.ThrowIfCancellationRequested();
                    return candidates != null && candidates.Count == 1 ? candidates[0] : null;
                }
                catch (OperationCanceledException)
                {
                    ct.ThrowIfCancellationRequested();
                    return null;
                }
            }
        }

        public async Task<VerifiedTarget> VerifyContextAsync(WindowRef windowRef, string recordKey, string stepKey, CancellationToken ct)
        {
            if (windowRef == null || !await probe.IsCurrentAsync(windowRef, recordKey, stepKey, ct).ConfigureAwait(false))
                return null;
            ct.ThrowIfCancellationRequested();
            return new VerifiedTarget { Window = windowRef, RecordKey = recordKey, StepKey = stepKey };
        }
    }
}
