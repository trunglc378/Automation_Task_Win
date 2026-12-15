using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using Automation.Application.Ports;
using Automation.Domain;

namespace Automation.Application
{
    public enum ConnectorSessionState
    {
        Active,
        SessionExpired,
        WaitingForUserLogin
    }

    public sealed class SessionExpiredException : Exception
    {
        public int? StatusCode { get; private set; }

        public SessionExpiredException(string message, int? statusCode = null)
            : base(message)
        {
            StatusCode = statusCode;
        }
    }

    public sealed class ConnectorCallResult<T>
    {
        public bool Succeeded { get; set; }
        public int? StatusCode { get; set; }
        public bool SessionExpired { get; set; }
        public ConnectorSessionState SessionState { get; set; }
        public T Value { get; set; }
        public string Message { get; set; }
    }

    public sealed class UserSessionHandle
    {
        public string Endpoint { get; set; }
        public string SessionToken { get; set; }
        public DateTime AttachedUtc { get; set; }
        public ConnectorSessionState State { get; set; }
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
        private readonly Dictionary<string, ConnectorSessionState> sessionStates =
            new Dictionary<string, ConnectorSessionState>(StringComparer.OrdinalIgnoreCase);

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
                AttachedUtc = DateTime.UtcNow,
                State = ConnectorSessionState.Active
            };
            lock (gate)
            {
                sessions[host] = handle;
                sessionStates[host] = ConnectorSessionState.Active;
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

        public ConnectorSessionState GetSessionState(string endpoint)
        {
            string host = ExtractHost(endpoint);
            if (String.IsNullOrEmpty(host)) return ConnectorSessionState.WaitingForUserLogin;
            lock (gate)
            {
                ConnectorSessionState state;
                if (sessionStates.TryGetValue(host, out state))
                    return state;
                return sessions.ContainsKey(host) ? ConnectorSessionState.Active : ConnectorSessionState.WaitingForUserLogin;
            }
        }

        public void MarkSessionExpired(string endpoint, string reason = null)
        {
            string host = ExtractHost(endpoint);
            if (String.IsNullOrEmpty(host)) return;
            lock (gate)
            {
                sessions.Remove(host);
                sessionStates[host] = ConnectorSessionState.WaitingForUserLogin;
            }
        }

        public void DetachSession(string endpoint)
        {
            string host = ExtractHost(endpoint);
            if (String.IsNullOrEmpty(host)) return;
            lock (gate)
            {
                sessions.Remove(host);
                sessionStates[host] = ConnectorSessionState.WaitingForUserLogin;
            }
        }

        public async Task<ConnectorCallResult<T>> ExecuteWithSessionCheckAsync<T>(
            string endpoint,
            MachineScope scope,
            DataClass[] dataClasses,
            Func<UserSessionHandle, CancellationToken, Task<ConnectorCallResult<T>>> action,
            CancellationToken ct)
        {
            if (action == null) throw new ArgumentNullException("action");
            if (!IsAllowedEndpoint(endpoint))
                throw new InvalidOperationException("Endpoint is not in connector allow-list.");

            UserSessionHandle session = GetSession(endpoint);
            if (session == null)
            {
                return new ConnectorCallResult<T>
                {
                    Succeeded = false,
                    SessionExpired = true,
                    SessionState = ConnectorSessionState.WaitingForUserLogin,
                    Message = "Phiên đăng nhập đã hết hạn hoặc chưa gắn phiên; tác vụ tạm dừng chờ người dùng tự đăng nhập lại (không lưu mật khẩu)."
                };
            }

            PolicyGrant grant = onlinePolicy.Evaluate(Operation.Connector, dataClasses, scope);
            if (!grant.Allowed)
                throw new InvalidOperationException("OnlinePolicy denied connector request.");

            try
            {
                ConnectorCallResult<T> result = await onlinePolicy.DispatchAsync(grant, delegate(CancellationToken token)
                {
                    return action(session, token);
                }, ct).ConfigureAwait(false);

                if (result == null)
                {
                    return new ConnectorCallResult<T>
                    {
                        Succeeded = false,
                        SessionState = ConnectorSessionState.Active,
                        Message = "Không nhận được phản hồi từ bộ kết nối."
                    };
                }

                if (result.SessionExpired || result.StatusCode == 401 || result.StatusCode == 403)
                {
                    MarkSessionExpired(endpoint, result.Message);
                    string codeLabel = result.StatusCode.HasValue ? result.StatusCode.Value.ToString() : "SessionExpired";
                    return new ConnectorCallResult<T>
                    {
                        Succeeded = false,
                        StatusCode = result.StatusCode,
                        SessionExpired = true,
                        SessionState = ConnectorSessionState.WaitingForUserLogin,
                        Message = "Phiên đăng nhập đã hết hạn (" + codeLabel + "); tác vụ tạm dừng ở trạng thái chờ người dùng tự đăng nhập lại."
                    };
                }

                result.SessionState = ConnectorSessionState.Active;
                return result;
            }
            catch (SessionExpiredException ex)
            {
                MarkSessionExpired(endpoint, ex.Message);
                return new ConnectorCallResult<T>
                {
                    Succeeded = false,
                    StatusCode = ex.StatusCode,
                    SessionExpired = true,
                    SessionState = ConnectorSessionState.WaitingForUserLogin,
                    Message = "Phiên đăng nhập đã hết hạn; tác vụ tạm dừng ở trạng thái chờ người dùng tự đăng nhập lại."
                };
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
