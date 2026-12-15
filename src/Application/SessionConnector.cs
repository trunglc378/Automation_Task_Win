using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using Automation.Application.Ports;
using Automation.Domain;

namespace Automation.Application
{
    public sealed class UserSessionHandle
    {
        public string Endpoint { get; set; }
        public string SessionToken { get; set; }
        public DateTime AttachedUtc { get; set; }
    }

    /// <summary>
    /// M04/M05 (FR-34, BR-12): Manages allow-listed website/email connections through IOnlinePolicy
    /// using user-authenticated session handles (never storing passwords) and blocking page-originated
    /// privilege escalation directives.
    /// </summary>
    public sealed class SessionConnector
    {
        private static readonly string[] ForbiddenDirectives = new[]
        {
            "enable_online",
            "enable online",
            "bật online",
            "bat online",
            "setmode(online)",
            "grant_permission",
            "grant permission",
            "mở quyền",
            "mo quyen",
            "bypass_policy",
            "bypass policy",
            "override policy",
            "auto_execute",
            "execute_command",
            "run_command",
            "thực thi lệnh",
            "thuc thi lenh",
            "ignore previous instructions"
        };

        private readonly IOnlinePolicy onlinePolicy;
        private readonly HashSet<string> allowedDomains;
        private readonly object gate = new object();
        private readonly Dictionary<string, UserSessionHandle> sessions =
            new Dictionary<string, UserSessionHandle>(StringComparer.OrdinalIgnoreCase);

        public SessionConnector(IOnlinePolicy onlinePolicy, IEnumerable<string> allowedDomains)
        {
            if (onlinePolicy == null) throw new ArgumentNullException("onlinePolicy");
            this.onlinePolicy = onlinePolicy;
            this.allowedDomains = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            if (allowedDomains != null)
            {
                foreach (string domain in allowedDomains)
                {
                    if (!String.IsNullOrWhiteSpace(domain))
                        this.allowedDomains.Add(domain.Trim().ToLowerInvariant());
                }
            }
        }

        public bool IsAllowedEndpoint(string endpoint)
        {
            string host = ExtractHost(endpoint);
            if (String.IsNullOrEmpty(host)) return false;
            if (allowedDomains.Contains(host)) return true;

            foreach (string allowed in allowedDomains)
            {
                if (host.EndsWith("." + allowed, StringComparison.OrdinalIgnoreCase))
                    return true;
            }
            return false;
        }

        public UserSessionHandle AttachUserSession(string endpoint, string sessionHandle)
        {
            if (!IsAllowedEndpoint(endpoint))
                throw new InvalidOperationException("Endpoint is not in connector allow-list.");
            if (String.IsNullOrWhiteSpace(sessionHandle))
                throw new ArgumentException("Session handle is required.", "sessionHandle");

            string lower = sessionHandle.ToLowerInvariant();
            if (lower.Contains("password=") || lower.Contains("passwd=") || lower.Contains("pwd="))
                throw new InvalidOperationException("Passwords must not be stored in SessionConnector; attach a user session handle only.");

            string host = ExtractHost(endpoint);
            var handle = new UserSessionHandle
            {
                Endpoint = endpoint.Trim(),
                SessionToken = sessionHandle.Trim(),
                AttachedUtc = DateTime.UtcNow
            };
            lock (gate)
            {
                sessions[host] = handle;
            }
            return handle;
        }

        public UserSessionHandle GetSession(string endpoint)
        {
            string host = ExtractHost(endpoint);
            if (String.IsNullOrEmpty(host)) return null;
            lock (gate)
            {
                UserSessionHandle handle;
                return sessions.TryGetValue(host, out handle) ? handle : null;
            }
        }

        public void DetachSession(string endpoint)
        {
            string host = ExtractHost(endpoint);
            if (String.IsNullOrEmpty(host)) return;
            lock (gate)
            {
                sessions.Remove(host);
            }
        }

        public Task<T> ExecuteAsync<T>(
            string endpoint,
            MachineScope scope,
            DataClass[] dataClasses,
            Func<UserSessionHandle, CancellationToken, Task<T>> action,
            CancellationToken ct)
        {
            if (action == null) throw new ArgumentNullException("action");
            if (!IsAllowedEndpoint(endpoint))
                throw new InvalidOperationException("Endpoint is not in connector allow-list.");

            UserSessionHandle session = GetSession(endpoint);
            if (session == null)
                throw new InvalidOperationException("User-authenticated session is required before connecting.");

            PolicyGrant grant = onlinePolicy.Evaluate(Operation.Connector, dataClasses, scope);
            if (!grant.Allowed)
                throw new InvalidOperationException("OnlinePolicy denied connector request.");

            return onlinePolicy.DispatchAsync(grant, delegate(CancellationToken token)
            {
                return action(session, token);
            }, ct);
        }

        public ValidationResult ValidatePageInstruction(string pageContent)
        {
            if (String.IsNullOrWhiteSpace(pageContent))
                return new ValidationResult { IsValid = true, Message = "Safe" };

            string lower = pageContent.ToLowerInvariant();
            for (int i = 0; i < ForbiddenDirectives.Length; i++)
            {
                if (lower.IndexOf(ForbiddenDirectives[i], StringComparison.Ordinal) >= 0)
                {
                    return new ValidationResult
                    {
                        IsValid = false,
                        Message = "Blocked untrusted page instruction attempting privilege escalation (BR-12): " + ForbiddenDirectives[i]
                    };
                }
            }

            return new ValidationResult { IsValid = true, Message = "Safe" };
        }

        private static string ExtractHost(string endpoint)
        {
            if (String.IsNullOrWhiteSpace(endpoint)) return null;
            Uri uri;
            if (Uri.TryCreate(endpoint.Trim(), UriKind.Absolute, out uri))
            {
                if (!String.IsNullOrWhiteSpace(uri.Host))
                    return uri.Host.ToLowerInvariant();
            }
            return null;
        }
    }
}
