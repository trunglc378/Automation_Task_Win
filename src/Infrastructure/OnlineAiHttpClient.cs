using System;
using System.IO;
using System.Net;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using Automation.Application;
using Automation.Application.Ports;
using Automation.Domain;

namespace Automation.Infrastructure
{
    /// <summary>
    /// M08: Cấu hình kết nối tới nhà cung cấp AI trực tuyến.
    /// </summary>
    public sealed class AiProviderConfig
    {
        public string ProviderId { get; set; }
        public string EndpointUrl { get; set; }
        public string Model { get; set; }
        public string ApiKey { get; set; }
        public bool IsFreeTier { get; set; }
        public decimal? EstimatedCostPerCall { get; set; }
        public int TimeoutMs { get; set; }

        public AiProviderConfig()
        {
            TimeoutMs = OnlineAiHttpClient.DefaultTimeoutMs;
        }

        public AiProviderSpec ToSpec()
        {
            return new AiProviderSpec
            {
                ProviderId = ProviderId,
                IsFreeTier = IsFreeTier,
                EstimatedCostPerCall = EstimatedCostPerCall
            };
        }
    }

    /// <summary>
    /// M08 (FR-19, FR-26, FR-27, NFR-02): HTTP client gọi API AI trực tuyến qua HttpWebRequest.
    /// Luôn kiểm tra OnlinePolicy, định tuyến/ngân sách qua ProviderRouter và ẩn dữ liệu nhạy cảm qua SensitiveLogRedactor.
    /// </summary>
    public sealed class OnlineAiHttpClient
    {
        public const int DefaultTimeoutMs = 30000;

        private readonly IOnlinePolicy onlinePolicy;
        private readonly ProviderRouter providerRouter;
        private readonly SensitiveLogRedactor redactor;
        private readonly MachineScope defaultScope;
        private string lastRedactedLog;

        public OnlineAiHttpClient(
            IOnlinePolicy onlinePolicy,
            ProviderRouter providerRouter,
            SensitiveLogRedactor redactor = null,
            MachineScope defaultScope = null)
        {
            if (onlinePolicy == null) throw new ArgumentNullException("onlinePolicy");
            if (providerRouter == null) throw new ArgumentNullException("providerRouter");

            this.onlinePolicy = onlinePolicy;
            this.providerRouter = providerRouter;
            this.redactor = redactor ?? new SensitiveLogRedactor();
            this.defaultScope = defaultScope ?? new MachineScope
            {
                Allowed = true,
                AllowProposal = true,
                AllowedData = new DataClass[] { DataClass.Text }
            };
        }

        public string LastRedactedLog
        {
            get { return lastRedactedLog; }
        }

        public Task<string> SendPromptAsync(AiProviderConfig provider, string prompt, CancellationToken ct)
        {
            return SendPromptAsync(provider, defaultScope, prompt, ct);
        }

        public async Task<string> SendPromptAsync(
            AiProviderConfig provider,
            MachineScope scope,
            string prompt,
            CancellationToken ct)
        {
            if (provider == null)
                throw new ArgumentNullException("provider");
            if (String.IsNullOrWhiteSpace(provider.EndpointUrl))
                throw new ArgumentException("Địa chỉ EndpointUrl của nhà cung cấp AI không được để trống.", "provider");
            if (String.IsNullOrWhiteSpace(prompt))
                throw new ArgumentException("Nội dung prompt gửi tới AI không được để trống.", "prompt");

            Uri endpointUri;
            if (!Uri.TryCreate(provider.EndpointUrl.Trim(), UriKind.Absolute, out endpointUri) ||
                (endpointUri.Scheme != Uri.UriSchemeHttps &&
                 !(endpointUri.Scheme == Uri.UriSchemeHttp && endpointUri.IsLoopback)))
            {
                throw new ArgumentException("Địa chỉ EndpointUrl của nhà cung cấp AI không hợp lệ (bắt buộc HTTPS; chỉ cho phép HTTP với localhost/loopback).", "provider");
            }

            ct.ThrowIfCancellationRequested();

            if (!String.IsNullOrWhiteSpace(provider.ApiKey))
                redactor.RegisterSecret(provider.ApiKey);

            MachineScope effectiveScope = scope ?? defaultScope;
            DataClass[] dataClasses = new DataClass[] { DataClass.Text };

            PolicyGrant preflightGrant = onlinePolicy.Evaluate(Operation.Propose, dataClasses, effectiveScope);
            if (!preflightGrant.Allowed)
            {
                throw new InvalidOperationException(
                    "Chính sách Trực tuyến/Ngoại tuyến (OnlinePolicy) không cho phép gửi văn bản tới AI. " +
                    "Vui lòng bật chế độ Trực tuyến và cấp quyền gửi văn bản.");
            }

            string sanitizedPrompt = redactor.Redact(prompt);
            string payloadJson = BuildRequestJson(provider.Model, sanitizedPrompt);
            lastRedactedLog = redactor.Redact(
                "AI_POST provider=" + (provider.ProviderId ?? "unknown") +
                " endpoint=" + endpointUri.AbsoluteUri +
                " payload_bytes=" + Encoding.UTF8.GetByteCount(payloadJson));

            try
            {
                return await providerRouter.InvokeAsync(
                    provider.ToSpec(),
                    effectiveScope,
                    dataClasses,
                    delegate(CancellationToken dispatchToken)
                    {
                        return PostJsonAsync(endpointUri, provider, payloadJson, dispatchToken);
                    },
                    ct).ConfigureAwait(false);
            }
            catch (InvalidOperationException ex)
            {
                throw new InvalidOperationException(TranslatePolicyOrBudgetError(ex.Message), ex);
            }
        }

        private async Task<string> PostJsonAsync(
            Uri endpointUri,
            AiProviderConfig provider,
            string payloadJson,
            CancellationToken ct)
        {
            ct.ThrowIfCancellationRequested();

            int timeoutMs = provider.TimeoutMs > 0 ? provider.TimeoutMs : DefaultTimeoutMs;
            HttpWebRequest request = (HttpWebRequest)WebRequest.Create(endpointUri);
            request.Method = "POST";
            request.ContentType = "application/json; charset=utf-8";
            request.Accept = "application/json";
            request.Timeout = timeoutMs;
            request.ReadWriteTimeout = timeoutMs;

            if (!String.IsNullOrWhiteSpace(provider.ApiKey))
                request.Headers["Authorization"] = "Bearer " + provider.ApiKey.Trim();

            byte[] bodyBytes = Encoding.UTF8.GetBytes(payloadJson);
            request.ContentLength = bodyBytes.Length;

            using (var linkedCts = CancellationTokenSource.CreateLinkedTokenSource(ct))
            {
                linkedCts.CancelAfter(timeoutMs);
                using (linkedCts.Token.Register(delegate
                {
                    try { request.Abort(); }
                    catch { }
                }))
                {
                    try
                    {
                        using (Stream reqStream = await request.GetRequestStreamAsync().ConfigureAwait(false))
                        {
                            await reqStream.WriteAsync(bodyBytes, 0, bodyBytes.Length, linkedCts.Token).ConfigureAwait(false);
                        }

                        using (WebResponse response = await request.GetResponseAsync().ConfigureAwait(false))
                        using (Stream respStream = response.GetResponseStream())
                        {
                            if (respStream == null) return "";
                            using (var reader = new StreamReader(respStream, Encoding.UTF8))
                            {
                                return await reader.ReadToEndAsync().ConfigureAwait(false);
                            }
                        }
                    }
                    catch (WebException ex)
                    {
                        if (ex.Response != null)
                        {
                            try { ex.Response.Dispose(); }
                            catch { }
                        }

                        if (ct.IsCancellationRequested)
                            throw new OperationCanceledException("Yêu cầu gọi API AI đã bị hủy.", ct);

                        if (linkedCts.IsCancellationRequested)
                            throw new TimeoutException("Yêu cầu gọi API AI vượt quá thời gian chờ cho phép.");

                        string safeDetail = redactor.Redact(ex.Message ?? "Lỗi kết nối HTTP.");
                        lastRedactedLog = redactor.Redact("AI_POST_ERROR provider=" + (provider.ProviderId ?? "unknown") + " detail=" + safeDetail);
                        throw new InvalidOperationException("Gọi API AI thất bại: " + safeDetail);
                    }
                }
            }
        }

        private string TranslatePolicyOrBudgetError(string message)
        {
            if (String.IsNullOrEmpty(message))
                return "Yêu cầu gọi API AI bị chặn bởi chính sách hoặc ngân sách.";

            string safe = redactor.Redact(message);
            if (safe.IndexOf("budget is 0", StringComparison.OrdinalIgnoreCase) >= 0)
                return "Chặn gọi nhà cung cấp AI trả phí hoặc chưa rõ giá khi ngân sách API đang là 0.";
            if (safe.IndexOf("unknown pricing", StringComparison.OrdinalIgnoreCase) >= 0)
                return "Chặn gọi nhà cung cấp AI do chưa có thông tin chi phí ước tính.";
            if (safe.IndexOf("budget limit exceeded", StringComparison.OrdinalIgnoreCase) >= 0)
                return "Đã vượt quá hạn mức ngân sách gọi API AI cho phép.";
            if (safe.IndexOf("OnlinePolicy denied", StringComparison.OrdinalIgnoreCase) >= 0 ||
                safe.IndexOf("Online dispatch is not authorized", StringComparison.OrdinalIgnoreCase) >= 0)
                return "Chính sách Trực tuyến/Ngoại tuyến (OnlinePolicy) từ chối yêu cầu gọi API AI.";

            return safe;
        }

        private static string BuildRequestJson(string model, string prompt)
        {
            var sb = new StringBuilder();
            sb.Append("{\"model\":\"");
            sb.Append(EscapeJson(String.IsNullOrWhiteSpace(model) ? "default" : model.Trim()));
            sb.Append("\",\"prompt\":\"");
            sb.Append(EscapeJson(prompt ?? ""));
            sb.Append("\"}");
            return sb.ToString();
        }

        private static string EscapeJson(string text)
        {
            var sb = new StringBuilder(text.Length + 16);
            for (int i = 0; i < text.Length; i++)
            {
                char ch = text[i];
                switch (ch)
                {
                    case '\\': sb.Append("\\\\"); break;
                    case '"': sb.Append("\\\""); break;
                    case '\r': sb.Append("\\r"); break;
                    case '\n': sb.Append("\\n"); break;
                    case '\t': sb.Append("\\t"); break;
                    case '\b': sb.Append("\\b"); break;
                    case '\f': sb.Append("\\f"); break;
                    default:
                        if (ch < 0x20)
                            sb.Append("\\u" + ((int)ch).ToString("x4"));
                        else
                            sb.Append(ch);
                        break;
                }
            }
            return sb.ToString();
        }
    }
}
