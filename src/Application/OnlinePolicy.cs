using System;
using System.Threading;
using System.Threading.Tasks;
using Automation.Application.Ports;
using Automation.Domain;

namespace Automation.Application
{
    public sealed class MachineScope
    {
        public bool Allowed { get; set; }
        public bool AllowConnector { get; set; }
        public bool AllowProposal { get; set; }
        public bool AllowExecution { get; set; }
        public DataClass[] AllowedData { get; set; }
    }

    public sealed class PolicyGrant
    {
        internal PolicyGrant(OnlinePolicy owner, bool allowed, long generation)
        {
            Owner = owner;
            Allowed = allowed;
            Generation = generation;
        }

        internal OnlinePolicy Owner { get; private set; }
        public bool Allowed { get; private set; }
        public long Generation { get; private set; }
    }

    public sealed class OnlinePolicy : IOnlinePolicy
    {
        private readonly object gate = new object();
        private CancellationTokenSource generationToken = new CancellationTokenSource();
        private OnlineMode mode;
        private long generation;

        public OnlineMode Mode { get { lock (gate) return mode; } }

        public PolicyGrant Evaluate(Operation operation, DataClass[] dataClasses, MachineScope machineScope)
        {
            lock (gate)
            {
                bool allowed = mode == OnlineMode.Online && machineScope != null &&
                    machineScope.Allowed && AllowsAction(operation, machineScope) &&
                    dataClasses != null && Array.TrueForAll(dataClasses, delegate(DataClass value)
                    {
                        return machineScope.AllowedData != null && Array.IndexOf(machineScope.AllowedData, value) >= 0;
                    });
                return new PolicyGrant(this, allowed, generation);
            }
        }

        public Task SetModeAsync(OnlineMode newMode, CancellationToken ct)
        {
            ct.ThrowIfCancellationRequested();
            CancellationTokenSource previous;
            lock (gate)
            {
                if (mode == newMode) return Task.FromResult(0);
                mode = newMode;
                generation++;
                previous = generationToken;
                generationToken = new CancellationTokenSource();
            }

            try { previous.Cancel(); }
            finally { previous.Dispose(); }
            return Task.FromResult(0);
        }

        // The transport must initiate the request inside start, before returning its Task.
        public async Task<T> DispatchAsync<T>(PolicyGrant grant, Func<CancellationToken, Task<T>> start, CancellationToken ct)
        {
            CancellationTokenSource linked = null;
            try
            {
                Task<T> request;
                lock (gate)
                {
                    if (mode != OnlineMode.Online || grant == null || !grant.Allowed ||
                        grant.Owner != this || grant.Generation != generation)
                        throw new InvalidOperationException("Online dispatch is not authorized.");

                    linked = CancellationTokenSource.CreateLinkedTokenSource(ct, generationToken.Token);
                    linked.Token.ThrowIfCancellationRequested();
                    request = start(linked.Token);
                }
                return await request.ConfigureAwait(false);
            }
            finally
            {
                if (linked != null) linked.Dispose();
            }
        }

        private static bool AllowsAction(Operation operation, MachineScope scope)
        {
            switch (operation)
            {
                case Operation.Connector: return scope.AllowConnector;
                case Operation.Propose: return scope.AllowProposal;
                case Operation.Execute: return scope.AllowExecution;
                default: return false;
            }
        }
    }
}
