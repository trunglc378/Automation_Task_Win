using System;
using System.Collections.Generic;
using System.IO;
using System.Net;
using System.Text;
using System.Threading;
using System.Web.Script.Serialization;
using Automation.Domain;

namespace Automation.Infrastructure
{
    /// <summary>
    /// M04/M10 (TD-05): Máy chủ cầu nối cục bộ chỉ lắng nghe 127.0.0.1 để giao tiếp với Chrome Extension Manifest V3.
    /// Yêu cầu header X-SATW-Token cho mọi thao tác đọc/ghi dữ liệu.
    /// </summary>
    public sealed class LocalBridgeServer : IDisposable
    {
        public const int DefaultPort = 17890;

        private readonly int port;
        private readonly string authToken;
        private readonly object syncLock = new object();
        private readonly Queue<StudyFillCommand> pendingCommands = new Queue<StudyFillCommand>();
        private HttpListener listener;
        private Thread workerThread;
        private volatile bool running;
        private StudyCapturePayload lastCapture;
        private StudyFillReport lastReport;

        public event Action<StudyCapturePayload> CaptureReceived;
        public event Action<StudyFillReport> FillReportReceived;

        public LocalBridgeServer(int port = DefaultPort, string authToken = null)
        {
            if (port < 1024 || port > 65535)
                throw new ArgumentOutOfRangeException("port", "Cổng LocalBridge phải nằm trong khoảng 1024..65535.");
            this.port = port;
            this.authToken = String.IsNullOrWhiteSpace(authToken)
                ? Guid.NewGuid().ToString("N").Substring(0, 16)
                : authToken.Trim();
        }

        public int Port { get { return port; } }
        public string AuthToken { get { return authToken; } }
        public string BaseUrl { get { return "http://127.0.0.1:" + port + "/"; } }
        public bool IsRunning { get { return running; } }

        public StudyCapturePayload LastCapture
        {
            get { lock (syncLock) { return lastCapture; } }
        }

        public StudyFillReport LastReport
        {
            get { lock (syncLock) { return lastReport; } }
        }

        public void Start()
        {
            lock (syncLock)
            {
                if (running) return;
                listener = new HttpListener();
                listener.Prefixes.Add(BaseUrl);
                listener.Start();
                running = true;
                workerThread = new Thread(ListenLoop);
                workerThread.IsBackground = true;
                workerThread.Name = "SATW-LocalBridge";
                workerThread.Start();
            }
        }

        public void Stop()
        {
            lock (syncLock)
            {
                if (!running) return;
                running = false;
                try { if (listener != null) listener.Stop(); }
                catch { }
                try { if (listener != null) listener.Close(); }
                catch { }
                listener = null;
            }
        }

        public void EnqueueFillCommand(StudyFillCommand command)
        {
            if (command == null) throw new ArgumentNullException("command");
            lock (syncLock)
            {
                pendingCommands.Enqueue(command);
            }
        }

        public int PendingCommandCount
        {
            get { lock (syncLock) { return pendingCommands.Count; } }
        }

        private void ListenLoop()
        {
            while (running)
            {
                HttpListenerContext ctx = null;
                try
                {
                    HttpListener current = listener;
                    if (current == null || !current.IsListening) break;
                    ctx = current.GetContext();
                }
                catch (HttpListenerException)
                {
                    break;
                }
                catch (ObjectDisposedException)
                {
                    break;
                }
                catch
                {
                    if (!running) break;
                    continue;
                }

                if (ctx != null)
                {
                    try { HandleContext(ctx); }
                    catch
                    {
                        try { WriteJson(ctx.Response, 500, "{\"ok\":false,\"error\":\"Internal bridge error\"}"); }
                        catch { }
                    }
                }
            }
        }

        private void HandleContext(HttpListenerContext ctx)
        {
            HttpListenerRequest req = ctx.Request;
            HttpListenerResponse res = ctx.Response;
            ApplyCorsHeaders(req, res);

            if (String.Equals(req.HttpMethod, "OPTIONS", StringComparison.OrdinalIgnoreCase))
            {
                res.StatusCode = 204;
                res.Close();
                return;
            }

            string path = (req.Url != null ? req.Url.AbsolutePath : "/").TrimEnd('/').ToLowerInvariant();
            if (path == "/health" && String.Equals(req.HttpMethod, "GET", StringComparison.OrdinalIgnoreCase))
            {
                WriteJson(res, 200, "{\"ok\":true,\"app\":\"SATW\",\"version\":\"2.1\",\"pendingCommands\":" + PendingCommandCount + "}");
                return;
            }

            string providedToken = req.Headers["X-SATW-Token"] ?? "";
            if (!String.Equals(providedToken.Trim(), authToken, StringComparison.Ordinal))
            {
                WriteJson(res, 401, "{\"ok\":false,\"error\":\"Token X-SATW-Token không hợp lệ.\"}");
                return;
            }

            if (path == "/capture" && String.Equals(req.HttpMethod, "POST", StringComparison.OrdinalIgnoreCase))
            {
                string body = ReadBody(req);
                StudyCapturePayload payload = ParseCapturePayload(body);
                lock (syncLock) { lastCapture = payload; }
                Action<StudyCapturePayload> handler = CaptureReceived;
                if (handler != null) handler(payload);
                WriteJson(res, 200, "{\"ok\":true,\"questionsReceived\":" + payload.Questions.Count + "}");
                return;
            }

            if (path == "/command/next" && String.Equals(req.HttpMethod, "GET", StringComparison.OrdinalIgnoreCase))
            {
                StudyFillCommand next = null;
                lock (syncLock)
                {
                    if (pendingCommands.Count > 0)
                        next = pendingCommands.Dequeue();
                }
                if (next == null)
                {
                    WriteJson(res, 200, "{\"ok\":true,\"hasCommand\":false}");
                    return;
                }
                WriteJson(res, 200, SerializeFillCommandResponse(next));
                return;
            }

            if (path == "/report" && String.Equals(req.HttpMethod, "POST", StringComparison.OrdinalIgnoreCase))
            {
                string body = ReadBody(req);
                StudyFillReport report = ParseFillReport(body);
                lock (syncLock) { lastReport = report; }
                Action<StudyFillReport> handler = FillReportReceived;
                if (handler != null) handler(report);
                WriteJson(res, 200, "{\"ok\":true}");
                return;
            }

            WriteJson(res, 404, "{\"ok\":false,\"error\":\"Endpoint không tồn tại.\"}");
        }

        private static void ApplyCorsHeaders(HttpListenerRequest req, HttpListenerResponse res)
        {
            string origin = req.Headers["Origin"] ?? "";
            if (origin.StartsWith("chrome-extension://", StringComparison.OrdinalIgnoreCase) ||
                origin.StartsWith("http://127.0.0.1", StringComparison.OrdinalIgnoreCase) ||
                origin.StartsWith("http://localhost", StringComparison.OrdinalIgnoreCase))
            {
                res.Headers["Access-Control-Allow-Origin"] = origin;
            }
            res.Headers["Access-Control-Allow-Methods"] = "GET, POST, OPTIONS";
            res.Headers["Access-Control-Allow-Headers"] = "Content-Type, X-SATW-Token";
        }

        private static string ReadBody(HttpListenerRequest req)
        {
            if (req.InputStream == null) return "";
            using (var sr = new StreamReader(req.InputStream, Encoding.UTF8))
            {
                return sr.ReadToEnd();
            }
        }

        private static void WriteJson(HttpListenerResponse res, int statusCode, string json)
        {
            byte[] bytes = Encoding.UTF8.GetBytes(json ?? "{}");
            res.StatusCode = statusCode;
            res.ContentType = "application/json; charset=utf-8";
            res.ContentLength64 = bytes.Length;
            res.OutputStream.Write(bytes, 0, bytes.Length);
            res.OutputStream.Close();
        }

        public static StudyCapturePayload ParseCapturePayload(string json)
        {
            var payload = new StudyCapturePayload { SourceKind = "BrowserDom" };
            if (String.IsNullOrWhiteSpace(json)) return payload;

            var serializer = new JavaScriptSerializer();
            serializer.MaxJsonLength = 8 * 1024 * 1024;
            var root = serializer.DeserializeObject(json) as Dictionary<string, object>;
            if (root == null) return payload;

            payload.PageTitle = GetStr(root, "pageTitle");
            payload.PageUrl = GetStr(root, "pageUrl");
            payload.PlatformId = GetStr(root, "platformId");
            if (String.IsNullOrWhiteSpace(payload.PlatformId) && !String.IsNullOrWhiteSpace(payload.PageUrl))
            {
                Uri u;
                if (Uri.TryCreate(payload.PageUrl, UriKind.Absolute, out u))
                    payload.PlatformId = u.Host;
            }
            payload.RawText = GetStr(root, "rawText");

            object qObj;
            if (root.TryGetValue("questions", out qObj))
            {
                var qArr = qObj as object[];
                if (qArr != null)
                {
                    for (int i = 0; i < qArr.Length; i++)
                    {
                        var qDict = qArr[i] as Dictionary<string, object>;
                        if (qDict == null) continue;
                        var q = new StudyQuestionItem
                        {
                            QuestionId = GetStr(qDict, "questionId"),
                            QuestionText = GetStr(qDict, "questionText"),
                            Kind = ParseQuestionKind(GetStr(qDict, "kind")),
                            FieldSelector = GetStr(qDict, "fieldSelector")
                        };
                        if (String.IsNullOrWhiteSpace(q.QuestionId)) q.QuestionId = "q" + (i + 1);

                        object optObj;
                        if (qDict.TryGetValue("options", out optObj))
                        {
                            var optArr = optObj as object[];
                            if (optArr != null)
                            {
                                for (int j = 0; j < optArr.Length; j++)
                                {
                                    var oDict = optArr[j] as Dictionary<string, object>;
                                    if (oDict == null) continue;
                                    q.Options.Add(new StudyOption
                                    {
                                        Label = GetStr(oDict, "label"),
                                        Text = GetStr(oDict, "text"),
                                        SelectorHint = GetStr(oDict, "selectorHint")
                                    });
                                }
                            }
                        }
                        payload.Questions.Add(q);
                    }
                }
            }
            return payload;
        }

        public static StudyFillReport ParseFillReport(string json)
        {
            var report = new StudyFillReport();
            if (String.IsNullOrWhiteSpace(json)) return report;

            var serializer = new JavaScriptSerializer();
            var root = serializer.DeserializeObject(json) as Dictionary<string, object>;
            if (root == null) return report;

            report.CommandId = GetStr(root, "commandId");
            report.FilledCount = GetInt(root, "filledCount");
            report.TotalCount = GetInt(root, "totalCount");
            report.Submitted = GetBool(root, "submitted");
            report.BlockedReason = GetStr(root, "blockedReason");

            object dObj;
            if (root.TryGetValue("details", out dObj))
            {
                var dArr = dObj as object[];
                if (dArr != null)
                {
                    for (int i = 0; i < dArr.Length; i++)
                    {
                        if (dArr[i] != null) report.Details.Add(dArr[i].ToString());
                    }
                }
            }
            return report;
        }

        public static string SerializeFillCommandResponse(StudyFillCommand cmd)
        {
            var serializer = new JavaScriptSerializer();
            var items = new List<Dictionary<string, object>>();
            for (int i = 0; i < cmd.Items.Count; i++)
            {
                StudySolvedItem it = cmd.Items[i];
                items.Add(new Dictionary<string, object>
                {
                    { "questionId", it.QuestionId ?? "" },
                    { "questionText", it.QuestionText ?? "" },
                    { "selectedAnswers", it.SelectedAnswers.ToArray() },
                    { "explanation", it.Explanation ?? "" }
                });
            }

            var payload = new Dictionary<string, object>
            {
                { "ok", true },
                { "hasCommand", true },
                { "command", new Dictionary<string, object>
                    {
                        { "commandId", cmd.CommandId ?? "" },
                        { "platformId", cmd.PlatformId ?? "" },
                        { "pageUrl", cmd.PageUrl ?? "" },
                        { "mode", cmd.Mode.ToString() },
                        { "allowSubmit", cmd.AllowSubmit },
                        { "items", items.ToArray() }
                    }
                }
            };
            return serializer.Serialize(payload);
        }

        private static StudyQuestionKind ParseQuestionKind(string s)
        {
            if (String.Equals(s, "MultipleChoice", StringComparison.OrdinalIgnoreCase)) return StudyQuestionKind.MultipleChoice;
            if (String.Equals(s, "TrueFalse", StringComparison.OrdinalIgnoreCase)) return StudyQuestionKind.TrueFalse;
            if (String.Equals(s, "Essay", StringComparison.OrdinalIgnoreCase)) return StudyQuestionKind.Essay;
            if (String.Equals(s, "ShortText", StringComparison.OrdinalIgnoreCase)) return StudyQuestionKind.ShortText;
            return StudyQuestionKind.SingleChoice;
        }

        private static string GetStr(Dictionary<string, object> d, string key)
        {
            object v;
            return d.TryGetValue(key, out v) && v != null ? v.ToString() : "";
        }

        private static int GetInt(Dictionary<string, object> d, string key)
        {
            object v;
            if (!d.TryGetValue(key, out v) || v == null) return 0;
            int n;
            return Int32.TryParse(v.ToString(), out n) ? n : 0;
        }

        private static bool GetBool(Dictionary<string, object> d, string key)
        {
            object v;
            if (!d.TryGetValue(key, out v) || v == null) return false;
            bool b;
            return Boolean.TryParse(v.ToString(), out b) && b;
        }

        public void Dispose()
        {
            Stop();
        }
    }
}
