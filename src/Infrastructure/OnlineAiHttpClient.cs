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
        public AiApiFormat ApiFormat { get; set; }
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

        /// <summary>
        /// M08/M10 (TD-05): Gửi văn bản và/hoặc ảnh PNG (base64) tới Gemini API hoặc chuẩn OpenAI-compatible.
        /// Bắt buộc kiểm tra quyền DataClass.Screenshot qua OnlinePolicy khi có ảnh đính kèm.
        /// </summary>
        public async Task<string> SendMultimodalAsync(
            AiProviderConfig provider,
            MachineScope scope,
            string systemInstruction,
            string userPrompt,
            byte[] imagePngBytes,
            CancellationToken ct)
        {
            if (provider == null)
                throw new ArgumentNullException("provider");
            if (String.IsNullOrWhiteSpace(provider.EndpointUrl))
                throw new ArgumentException("Địa chỉ EndpointUrl của nhà cung cấp AI không được để trống.", "provider");

            bool hasImage = imagePngBytes != null && imagePngBytes.Length > 0;
            if (String.IsNullOrWhiteSpace(userPrompt) && !hasImage)
                throw new ArgumentException("Cần ít nhất văn bản hoặc hình ảnh để gửi tới AI.", "userPrompt");

            Uri endpointUri = ResolveEndpointUri(provider);
            ct.ThrowIfCancellationRequested();

            if (!String.IsNullOrWhiteSpace(provider.ApiKey))
                redactor.RegisterSecret(provider.ApiKey);

            MachineScope effectiveScope = scope ?? defaultScope;
            DataClass[] dataClasses = hasImage
                ? new DataClass[] { DataClass.Text, DataClass.Screenshot }
                : new DataClass[] { DataClass.Text };

            PolicyGrant preflightGrant = onlinePolicy.Evaluate(Operation.Propose, dataClasses, effectiveScope);
            if (!preflightGrant.Allowed)
            {
                throw new InvalidOperationException(
                    hasImage
                        ? "Chính sách Trực tuyến/Ngoại tuyến (OnlinePolicy) không cho phép gửi ảnh chụp màn hình tới AI. Vui lòng bật chế độ Trực tuyến và cấp quyền gửi ảnh."
                        : "Chính sách Trực tuyến/Ngoại tuyến (OnlinePolicy) không cho phép gửi văn bản tới AI. Vui lòng bật chế độ Trực tuyến và cấp quyền gửi văn bản.");
            }

            AiApiFormat format = ResolveApiFormat(provider, endpointUri);
            string safeSystem = String.IsNullOrWhiteSpace(systemInstruction) ? "" : redactor.Redact(systemInstruction);
            string safePrompt = String.IsNullOrWhiteSpace(userPrompt) ? "" : redactor.Redact(userPrompt);
            string imageBase64 = hasImage ? Convert.ToBase64String(imagePngBytes) : null;

            string payloadJson;
            if (format == AiApiFormat.Gemini)
                payloadJson = BuildGeminiRequestJson(safeSystem, safePrompt, imageBase64);
            else if (format == AiApiFormat.OpenAiCompatible)
                payloadJson = BuildOpenAiRequestJson(provider.Model, safeSystem, safePrompt, imageBase64);
            else
                payloadJson = BuildRequestJson(provider.Model, safePrompt);

            lastRedactedLog = redactor.Redact(
                "AI_MULTIMODAL provider=" + (provider.ProviderId ?? "unknown") +
                " format=" + format +
                " has_image=" + hasImage +
                " endpoint=" + endpointUri.AbsoluteUri +
                " payload_bytes=" + Encoding.UTF8.GetByteCount(payloadJson));

            try
            {
                string rawBody = await providerRouter.InvokeAsync(
                    provider.ToSpec(),
                    effectiveScope,
                    dataClasses,
                    delegate(CancellationToken dispatchToken)
                    {
                        return PostJsonAsync(endpointUri, provider, format, payloadJson, dispatchToken);
                    },
                    ct).ConfigureAwait(false);

                return ExtractAssistantText(format, rawBody);
            }
            catch (InvalidOperationException ex)
            {
                throw new InvalidOperationException(TranslatePolicyOrBudgetError(ex.Message), ex);
            }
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
                        return PostJsonAsync(endpointUri, provider, AiApiFormat.LegacyPrompt, payloadJson, dispatchToken);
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
            AiApiFormat format,
            string payloadJson,
            CancellationToken ct)
        {
            const int maxTransientRetries = 2;
            for (int attempt = 0; ; attempt++)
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
                {
                    if (format == AiApiFormat.Gemini)
                        request.Headers["x-goog-api-key"] = provider.ApiKey.Trim();
                    else
                        request.Headers["Authorization"] = "Bearer " + provider.ApiKey.Trim();
                }

                byte[] bodyBytes = Encoding.UTF8.GetBytes(payloadJson);
                request.ContentLength = bodyBytes.Length;

                bool shouldRetry = false;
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
                            int statusCode = 0;
                            string serverError = "";
                            if (ex.Response != null)
                            {
                                var httpResp = ex.Response as HttpWebResponse;
                                if (httpResp != null) statusCode = (int)httpResp.StatusCode;
                                try
                                {
                                    using (Stream errStream = ex.Response.GetResponseStream())
                                    {
                                        if (errStream != null)
                                        {
                                            using (var sr = new StreamReader(errStream, Encoding.UTF8))
                                            {
                                                string body = sr.ReadToEnd();
                                                if (body.Length > 300) body = body.Substring(0, 300);
                                                serverError = body;
                                            }
                                        }
                                    }
                                }
                                catch { }
                                try { ex.Response.Dispose(); }
                                catch { }
                            }

                            if (ct.IsCancellationRequested)
                                throw new OperationCanceledException("Yêu cầu gọi API AI đã bị hủy.", ct);

                            if (linkedCts.IsCancellationRequested)
                                throw new TimeoutException("Yêu cầu gọi API AI vượt quá thời gian chờ cho phép.");

                            if (statusCode == 503 && attempt < maxTransientRetries)
                            {
                                shouldRetry = true;
                            }
                            else
                            {
                                string combined = String.IsNullOrWhiteSpace(serverError) ? (ex.Message ?? "Lỗi kết nối HTTP.") : (ex.Message + " | " + serverError);
                                string safeDetail = redactor.Redact(combined);
                                lastRedactedLog = redactor.Redact("AI_POST_ERROR provider=" + (provider.ProviderId ?? "unknown") + " status=" + statusCode + " detail=" + safeDetail);
                                if (statusCode == 503)
                                    throw new InvalidOperationException("Máy chủ AI đang quá tải tạm thời (503) sau " + (attempt + 1) + " lần thử. Vui lòng thử lại sau vài giây hoặc đổi model khác.");
                                if (statusCode == 402)
                                    throw new InvalidOperationException("Tài khoản API AI đã hết số dư trả trước (402 Payment Required). Hãy kiểm tra hạn mức hoặc đổi API Key khác.");
                                if (statusCode == 429)
                                    throw new InvalidOperationException("Đã chạm giới hạn lượt gọi miễn phí (429 Too Many Requests). Vui lòng đợi một lát hoặc chuyển sang thao tác thủ công.");
                                throw new InvalidOperationException("Gọi API AI thất bại: " + safeDetail);
                            }
                        }
                    }
                }

                if (shouldRetry)
                {
                    await Task.Delay(1500 * (attempt + 1), ct).ConfigureAwait(false);
                    continue;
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

        private static Uri ResolveEndpointUri(AiProviderConfig provider)
        {
            string raw = (provider.EndpointUrl ?? "").Trim();
            // Nếu người dùng chỉ nhập gốc Gemini URL mà chưa nối /models/<model>:generateContent thì tự hoàn thiện.
            if ((provider.ApiFormat == AiApiFormat.Gemini ||
                 raw.IndexOf("generativelanguage.googleapis.com", StringComparison.OrdinalIgnoreCase) >= 0) &&
                raw.IndexOf(":generateContent", StringComparison.OrdinalIgnoreCase) < 0 &&
                !String.IsNullOrWhiteSpace(provider.Model))
            {
                raw = raw.TrimEnd('/') + "/models/" + provider.Model.Trim() + ":generateContent";
            }

            Uri endpointUri;
            if (!Uri.TryCreate(raw, UriKind.Absolute, out endpointUri) ||
                (endpointUri.Scheme != Uri.UriSchemeHttps &&
                 !(endpointUri.Scheme == Uri.UriSchemeHttp && endpointUri.IsLoopback)))
            {
                throw new ArgumentException("Địa chỉ EndpointUrl của nhà cung cấp AI không hợp lệ (bắt buộc HTTPS; chỉ cho phép HTTP với localhost/loopback).", "provider");
            }
            return endpointUri;
        }

        public static AiApiFormat ResolveApiFormat(AiProviderConfig provider, Uri endpointUri)
        {
            if (provider != null && provider.ApiFormat != AiApiFormat.Auto)
                return provider.ApiFormat;
            string url = endpointUri != null ? endpointUri.AbsoluteUri : "";
            if (url.IndexOf("generativelanguage.googleapis.com", StringComparison.OrdinalIgnoreCase) >= 0 ||
                url.IndexOf(":generateContent", StringComparison.OrdinalIgnoreCase) >= 0)
                return AiApiFormat.Gemini;
            return AiApiFormat.OpenAiCompatible;
        }

        public static string BuildGeminiRequestJson(string systemInstruction, string userPrompt, string imageBase64)
        {
            var sb = new StringBuilder();
            sb.Append("{");
            if (!String.IsNullOrWhiteSpace(systemInstruction))
            {
                sb.Append("\"systemInstruction\":{\"parts\":[{\"text\":\"");
                sb.Append(EscapeJson(systemInstruction));
                sb.Append("\"}]},");
            }
            sb.Append("\"contents\":[{\"role\":\"user\",\"parts\":[");
            bool first = true;
            if (!String.IsNullOrWhiteSpace(userPrompt))
            {
                sb.Append("{\"text\":\"");
                sb.Append(EscapeJson(userPrompt));
                sb.Append("\"}");
                first = false;
            }
            if (!String.IsNullOrWhiteSpace(imageBase64))
            {
                if (!first) sb.Append(",");
                sb.Append("{\"inlineData\":{\"mimeType\":\"image/png\",\"data\":\"");
                sb.Append(imageBase64);
                sb.Append("\"}}");
            }
            sb.Append("]}],\"generationConfig\":{\"temperature\":0.1}}");
            return sb.ToString();
        }

        public static string BuildOpenAiRequestJson(string model, string systemInstruction, string userPrompt, string imageBase64)
        {
            var sb = new StringBuilder();
            sb.Append("{\"model\":\"");
            sb.Append(EscapeJson(String.IsNullOrWhiteSpace(model) ? "gpt-4o-mini" : model.Trim()));
            sb.Append("\",\"temperature\":0.1,\"messages\":[");
            bool firstMsg = true;
            if (!String.IsNullOrWhiteSpace(systemInstruction))
            {
                sb.Append("{\"role\":\"system\",\"content\":\"");
                sb.Append(EscapeJson(systemInstruction));
                sb.Append("\"}");
                firstMsg = false;
            }
            if (!firstMsg) sb.Append(",");
            sb.Append("{\"role\":\"user\",\"content\":");
            if (!String.IsNullOrWhiteSpace(imageBase64))
            {
                sb.Append("[");
                bool firstPart = true;
                if (!String.IsNullOrWhiteSpace(userPrompt))
                {
                    sb.Append("{\"type\":\"text\",\"text\":\"");
                    sb.Append(EscapeJson(userPrompt));
                    sb.Append("\"}");
                    firstPart = false;
                }
                if (!firstPart) sb.Append(",");
                sb.Append("{\"type\":\"image_url\",\"image_url\":{\"url\":\"data:image/png;base64,");
                sb.Append(imageBase64);
                sb.Append("\"}}]");
            }
            else
            {
                sb.Append("\"");
                sb.Append(EscapeJson(userPrompt ?? ""));
                sb.Append("\"");
            }
            sb.Append("}]}");
            return sb.ToString();
        }

        public static string ExtractAssistantText(AiApiFormat format, string rawBody)
        {
            if (String.IsNullOrWhiteSpace(rawBody)) return "";
            try
            {
                var serializer = new System.Web.Script.Serialization.JavaScriptSerializer();
                serializer.MaxJsonLength = 16 * 1024 * 1024;
                var root = serializer.DeserializeObject(rawBody) as System.Collections.Generic.Dictionary<string, object>;
                if (root == null) return rawBody;

                if (format == AiApiFormat.Gemini)
                {
                    object candObj;
                    if (root.TryGetValue("candidates", out candObj))
                    {
                        var cands = candObj as object[];
                        if (cands != null && cands.Length > 0)
                        {
                            var first = cands[0] as System.Collections.Generic.Dictionary<string, object>;
                            object contentObj;
                            if (first != null && first.TryGetValue("content", out contentObj))
                            {
                                var content = contentObj as System.Collections.Generic.Dictionary<string, object>;
                                object partsObj;
                                if (content != null && content.TryGetValue("parts", out partsObj))
                                {
                                    var parts = partsObj as object[];
                                    if (parts != null)
                                    {
                                        var sb = new StringBuilder();
                                        for (int i = 0; i < parts.Length; i++)
                                        {
                                            var p = parts[i] as System.Collections.Generic.Dictionary<string, object>;
                                            object txt;
                                            if (p != null && p.TryGetValue("text", out txt) && txt != null)
                                                sb.Append(txt.ToString());
                                        }
                                        if (sb.Length > 0) return sb.ToString();
                                    }
                                }
                            }
                        }
                    }
                }
                else if (format == AiApiFormat.OpenAiCompatible)
                {
                    object choicesObj;
                    if (root.TryGetValue("choices", out choicesObj))
                    {
                        var choices = choicesObj as object[];
                        if (choices != null && choices.Length > 0)
                        {
                            var first = choices[0] as System.Collections.Generic.Dictionary<string, object>;
                            object msgObj;
                            if (first != null && first.TryGetValue("message", out msgObj))
                            {
                                var msg = msgObj as System.Collections.Generic.Dictionary<string, object>;
                                object contentObj;
                                if (msg != null && msg.TryGetValue("content", out contentObj) && contentObj != null)
                                    return contentObj.ToString();
                            }
                        }
                    }
                }
            }
            catch
            {
                return rawBody;
            }
            return rawBody;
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
