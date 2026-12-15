using System;
using System.Threading;
using System.Threading.Tasks;
using Automation.Application.Ports;
using Automation.Domain;

namespace Automation.Application
{
    public sealed class TargetGuard
    {
        private readonly ITargetProbe probe;

        public TargetGuard(ITargetProbe probe)
        {
            if (probe == null) throw new ArgumentNullException("probe");
            this.probe = probe;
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
