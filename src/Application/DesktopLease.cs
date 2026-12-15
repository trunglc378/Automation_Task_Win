using System;

namespace Automation.Application
{
    public sealed class DesktopLeaseToken : IDisposable
    {
        private readonly DesktopLease owner;
        private readonly string leaseId;
        private bool disposed;

        internal DesktopLeaseToken(DesktopLease owner, string leaseId, string holderId)
        {
            this.owner = owner;
            this.leaseId = leaseId;
            HolderId = holderId;
            AcquiredUtc = DateTime.UtcNow;
        }

        public string HolderId { get; private set; }
        public DateTime AcquiredUtc { get; private set; }

        public void Dispose()
        {
            if (!disposed)
            {
                disposed = true;
                owner.Release(leaseId);
            }
        }
    }

    /// <summary>
    /// M03 (FR-32): Ensures only one automation task owns desktop control at a time.
    /// </summary>
    public sealed class DesktopLease
    {
        private readonly object gate = new object();
        private string activeLeaseId;
        private string activeHolderId;

        public bool IsHeld
        {
            get
            {
                lock (gate) { return activeLeaseId != null; }
            }
        }

        public string CurrentHolder
        {
            get
            {
                lock (gate) { return activeHolderId; }
            }
        }

        public DesktopLeaseToken TryAcquire(string holderId)
        {
            if (String.IsNullOrWhiteSpace(holderId))
                throw new ArgumentException("Holder ID is required.", "holderId");

            lock (gate)
            {
                if (activeLeaseId != null)
                    return null;

                activeLeaseId = Guid.NewGuid().ToString("N");
                activeHolderId = holderId;
                return new DesktopLeaseToken(this, activeLeaseId, holderId);
            }
        }

        public DesktopLeaseToken AcquireOrThrow(string holderId)
        {
            DesktopLeaseToken token = TryAcquire(holderId);
            if (token == null)
                throw new InvalidOperationException("Desktop control is already held by: " + CurrentHolder);
            return token;
        }

        internal void Release(string leaseId)
        {
            lock (gate)
            {
                if (activeLeaseId == leaseId)
                {
                    activeLeaseId = null;
                    activeHolderId = null;
                }
            }
        }
    }
}
